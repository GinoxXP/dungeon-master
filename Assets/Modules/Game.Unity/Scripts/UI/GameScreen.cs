using System;
using System.Collections.Generic;
using System.Linq;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Stats;
using DungeonMaster.Game.Cards;
using DungeonMaster.Game.Characters;
using DungeonMaster.Game.Dungeon;
using DungeonMaster.Game.Events;
using DungeonMaster.Game.Parties;
using DungeonMaster.Game.Session;
using DungeonMaster.Game.Unity.Map;
using DungeonMaster.Game.Unity.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.UI
{
    /// <summary>
    /// Контроллер экрана игры: связывает <see cref="GameSession"/> с деревом UI Toolkit (GameScreen.uxml)
    /// и проигрывает журнал событий раунда. Не зависит от MonoBehaviour — тестируется в EditMode.
    /// </summary>
    public sealed class GameScreen : IDisposable
    {
        public const string HiddenClass = "hidden";
        public const string SelectedCardClass = "card--selected";
        public const string DeadHeroClass = "hero-card--dead";
        public const string SpeedActiveClass = "speed-button--active";
        public const string HeroHpFillClass = "hero-card__hp-fill";
        public const string HeroHpMidClass = "hero-card__hp-fill--mid";
        public const string HeroHpLowClass = "hero-card__hp-fill--low";
        public const float FastForwardMultiplier = 5f;

        private readonly VisualElement root;
        private readonly float stepDelaySeconds;
        private readonly VisualElement passageRow;
        private readonly VisualElement trapRow;
        private readonly VisualElement heroRow;
        private readonly Label roundLabel;
        private readonly Label statusLabel;
        private readonly Button readyButton;
        private readonly Button rotateLeftButton;
        private readonly Button rotateRightButton;
        private readonly Button speedButton;
        private readonly FastForwardIconElement speedIcon;
        private readonly VisualElement heroDetails;
        private readonly Label heroDetailsTitle;
        private readonly VisualElement heroDetailsStats;
        private readonly Button heroDetailsClose;
        private readonly VisualElement gameOverPanel;
        private readonly Label gameOverLabel;
        private readonly Button restartButton;
        private readonly VisualElement rulesPanel;
        private readonly Button rulesCloseButton;
        private readonly Dictionary<int, int> displayedHeroHp = new Dictionary<int, int>();

        private Party displayedParty;
        private int displayedBossHp;
        private int displayedBossMaxHp;
        private int displayedBossLevel;
        private int displayedRound;
        private Queue<IGameEvent> pendingEvents;
        private IVisualElementScheduledItem scheduledStep;

        /// <param name="showRules">Открыть панель правил (при запуске игры, но не при рестарте).</param>
        public GameScreen(VisualElement root, GameSession session, float stepDelaySeconds, bool showRules = false)
        {
            this.root = root ?? throw new ArgumentNullException(nameof(root));
            Session = session ?? throw new ArgumentNullException(nameof(session));
            this.stepDelaySeconds = stepDelaySeconds;

            passageRow = Require<VisualElement>("passage-cards");
            trapRow = Require<VisualElement>("trap-cards");
            heroRow = Require<VisualElement>("hero-cards");
            roundLabel = Require<Label>("round-label");
            statusLabel = Require<Label>("status-label");
            readyButton = Require<Button>("ready-button");
            rotateLeftButton = Require<Button>("rotate-left");
            rotateRightButton = Require<Button>("rotate-right");
            speedButton = Require<Button>("speed-button");
            heroDetails = Require<VisualElement>("hero-details");
            heroDetailsTitle = Require<Label>("hero-details-title");
            heroDetailsStats = Require<VisualElement>("hero-details-stats");
            heroDetailsClose = Require<Button>("hero-details-close");
            gameOverPanel = Require<VisualElement>("game-over");
            gameOverLabel = Require<Label>("game-over-label");
            restartButton = Require<Button>("restart-button");
            rulesPanel = Require<VisualElement>("rules");
            rulesCloseButton = Require<Button>("rules-close");

            var mapContainer = Require<VisualElement>("map-container");
            mapContainer.Clear();
            Map = new MapViewModel { Map = session.Map };
            MapInput = new MapInputElement(Map);
            mapContainer.Add(MapInput);

            var popupContainer = Require<VisualElement>("popup-layer");
            popupContainer.Clear();
            Popups = new DamagePopupLayer();
            popupContainer.Add(Popups);

            speedButton.text = string.Empty;
            speedButton.Clear();
            speedIcon = new FastForwardIconElement();
            speedButton.Add(speedIcon);

            var hpContainer = Require<VisualElement>("hp-bar-container");
            hpContainer.Clear();
            HpBar = new HexHpBarElement();
            hpContainer.Add(HpBar);
            HpBar.RegisterCallback<ClickEvent>(OnHpBarClicked);

            Map.HexClicked += OnHexClicked;
            Map.RotateRequested += RotateSelected;
            Map.BossDamaged += OnBossDamaged;
            Map.HeroDamaged += OnHeroDamaged;
            root.focusable = true;
            root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            readyButton.clicked += PressReady;
            rotateLeftButton.clicked += RotateLeft;
            rotateRightButton.clicked += RotateRight;
            speedButton.clicked += ToggleFastForward;
            // Пробел переключает ускорение: кнопки не должны забирать фокус и срабатывать от него.
            root.Query<Button>().ForEach(button => button.focusable = false);
            heroDetailsClose.clicked += HideHeroDetails;
            restartButton.clicked += OnRestartClicked;
            rulesCloseButton.clicked += HideRules;
            Session.StateChanged += Refresh;

            heroDetails.AddToClassList(HiddenClass);
            gameOverPanel.AddToClassList(HiddenClass);
            rulesPanel.EnableInClassList(HiddenClass, !showRules);
            SyncDisplayedState();
            Status = Describe(session.InitialEvents.LastOrDefault()) ?? string.Empty;
            Refresh();
            root.Focus();
        }

        /// <summary>Игрок нажал «Новая игра» на экране поражения.</summary>
        public event Action RestartRequested;

        public GameSession Session { get; }

        public MapViewModel Map { get; }

        /// <summary>Прозрачный слой ввода над 3D-доской.</summary>
        public MapInputElement MapInput { get; }

        /// <summary>Слой всплывающих чисел урона по боссу.</summary>
        public DamagePopupLayer Popups { get; }

        /// <summary>Проигрывание хода ускорено в <see cref="FastForwardMultiplier"/> раз.</summary>
        public bool IsFastForward { get; private set; }

        /// <summary>Текущая пауза между шагами проигрывания с учётом ускорения, сек.</summary>
        public float CurrentStepDelay => IsFastForward ? stepDelaySeconds / FastForwardMultiplier : stepDelaySeconds;

        /// <summary>Доля паузы между шагами, за которую пешки переходят на следующий гекс.</summary>
        public const float PawnMoveShare = 0.8f;

        /// <summary>
        /// Длительность анимации шага пешек: часть паузы между шагами; 0 при мгновенном проигрывании
        /// (нулевая пауза или «Пропустить» — тогда шаг не запланирован).
        /// </summary>
        private float PawnMoveDuration => scheduledStep == null ? 0f : CurrentStepDelay * PawnMoveShare;

        public HexHpBarElement HpBar { get; }

        public int? SelectedCardId { get; private set; }

        /// <summary>Идёт проигрывание журнала раунда — ввод игрока заблокирован.</summary>
        public bool IsReplaying => pendingEvents != null;

        public string Status
        {
            get => statusLabel.text;
            private set => statusLabel.text = value;
        }

        /// <summary>Персонаж (герой или босс), чьи характеристики открыты; null — окно закрыто.</summary>
        public Character DetailsCharacter { get; private set; }

        public Hero DetailsHero => DetailsCharacter as Hero;

        /// <summary>Открыта панель правил.</summary>
        public bool IsRulesVisible => !rulesPanel.ClassListContains(HiddenClass);

        public void HideRules() => rulesPanel.AddToClassList(HiddenClass);

        public void SelectCard(int cardId)
        {
            if (IsReplaying)
            {
                return;
            }

            SelectedCardId = SelectedCardId == cardId || Session.Hand.Find(cardId) == null ? (int?)null : cardId;
            Refresh();
        }

        public void RotateSelected(int steps)
        {
            if (IsReplaying || !SelectedCardId.HasValue)
            {
                return;
            }

            var result = Session.RotatePassage(SelectedCardId.Value, steps);
            if (!result.Success)
            {
                Status = GameTexts.Command(result);
            }
        }

        /// <summary>Повернуть конкретную карточку прохода в руке (ПКМ / колесо по карточке), выбрав её.</summary>
        public void RotateCard(int cardId, int steps)
        {
            if (IsReplaying || !(Session.Hand.Find(cardId) is PassageCard))
            {
                return;
            }

            SelectedCardId = cardId;
            RotateSelected(steps);
            Refresh();
        }

        /// <summary>Включить/выключить ускорение времени (×<see cref="FastForwardMultiplier"/>); во время проигрывания действует сразу.</summary>
        public void ToggleFastForward()
        {
            IsFastForward = !IsFastForward;
            speedButton.EnableInClassList(SpeedActiveClass, IsFastForward);
            speedIcon.IsActive = IsFastForward;
            if (scheduledStep != null)
            {
                scheduledStep.Pause();
                scheduledStep = null;
                ScheduleNextEvent();
            }
        }

        /// <summary>
        /// Горячие клавиши: Q — поворот против часовой стрелки, E — по часовой, пробел — ускорение времени.
        /// true — клавиша обработана.
        /// </summary>
        public bool HandleKey(KeyCode key)
        {
            if (IsRulesVisible)
            {
                // Пока открыты правила, Enter/Escape закрывают их, остальные горячие клавиши не действуют.
                if (key == KeyCode.Return || key == KeyCode.KeypadEnter || key == KeyCode.Escape)
                {
                    HideRules();
                }

                return true;
            }

            switch (key)
            {
                case KeyCode.Space:
                    ToggleFastForward();
                    return true;
                case KeyCode.Q:
                    RotateSelected(-1);
                    return true;
                case KeyCode.E:
                    RotateSelected(1);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Попытка положить выбранную карточку на гекс.</summary>
        public CommandResult ClickHex(HexCoord coord)
        {
            if (IsReplaying)
            {
                return CommandResult.Fail(CommandError.WrongPhase);
            }

            if (!SelectedCardId.HasValue)
            {
                var none = CommandResult.Fail(CommandError.CardNotFound);
                Status = GameTexts.Command(none);
                return none;
            }

            var card = Session.Hand.Find(SelectedCardId.Value);
            var result = card != null && card.Kind == CardKind.Trap
                ? Session.PlaceTrap(SelectedCardId.Value, coord)
                : Session.PlacePassage(SelectedCardId.Value, coord);

            if (result.Success)
            {
                SelectedCardId = null;
                Status = string.Empty;
                Refresh();
            }
            else
            {
                Status = GameTexts.Command(result);
            }

            return result;
        }

        public void PressReady()
        {
            if (IsReplaying || Session.Phase != GamePhase.Building)
            {
                return;
            }

            SelectedCardId = null;
            HideHeroDetails();
            SyncDisplayedState();
            Map.SetReplayTraps(Session.Map.Cells.Where(c => c.HasTrap).Select(c => c.Coord).ToList());
            var log = Session.Ready();
            pendingEvents = new Queue<IGameEvent>(log);
            Refresh();

            if (stepDelaySeconds <= 0f)
            {
                while (pendingEvents != null)
                {
                    PlayNextEvent();
                }
            }
            else
            {
                ScheduleNextEvent();
            }
        }

        /// <summary>Мгновенно доиграть журнал (например, по клику «Пропустить»).</summary>
        public void SkipReplay()
        {
            scheduledStep?.Pause();
            scheduledStep = null;
            Popups.ClearPopups();
            while (pendingEvents != null)
            {
                PlayNextEvent();
            }
        }

        /// <summary>Проиграть одно событие журнала сразу (без ожидания паузы). null — проигрывание не идёт.</summary>
        public IGameEvent StepReplay()
        {
            if (pendingEvents == null)
            {
                return null;
            }

            var next = pendingEvents.Peek();
            PlayNextEvent();
            return next;
        }

        public void ShowHeroDetails(Hero hero) => ShowCharacterDetails(hero);

        /// <summary>Окно характеристик игрока (босса) — по клику на ХП-гекс.</summary>
        public void ShowBossDetails() => ShowCharacterDetails(Session.Boss);

        /// <summary>Окно характеристик героя или босса.</summary>
        public void ShowCharacterDetails(Character character)
        {
            DetailsCharacter = character;
            var hp = character is Hero hero ? HeroHp(hero) : DisplayedBossHp;
            var maxHp = character is Boss && IsReplaying ? displayedBossMaxHp : character.MaxHp;
            heroDetailsTitle.text = $"{character.Name} — {GameTexts.ClassName(character.Class)}, ур. {character.Level}";
            heroDetailsStats.Clear();
            AddStat($"ХП: {hp}/{maxHp}");
            AddStat($"КД: {character.ArmorClass}   Скорость: {character.Speed}");
            AddStat($"Атака: {GameTexts.Signed(character.AttackModifier)}   Урон: {character.Damage}");
            AddStat($"Бонус мастерства: {GameTexts.Signed(character.ProficiencyBonus)}");
            foreach (Ability ability in Enum.GetValues(typeof(Ability)))
            {
                var score = character.Abilities[ability];
                AddStat($"{GameTexts.AbilityName(ability)}: {score} ({GameTexts.Signed(AbilityMath.Modifier(score))})");
            }

            heroDetails.RemoveFromClassList(HiddenClass);
        }

        public void HideHeroDetails()
        {
            DetailsCharacter = null;
            heroDetails.AddToClassList(HiddenClass);
        }

        private int DisplayedBossHp => IsReplaying ? displayedBossHp : Session.Boss.CurrentHp;

        public void Refresh()
        {
            roundLabel.text = IsReplaying
                ? GameTexts.Round(displayedRound, displayedBossLevel)
                : GameTexts.Round(Session.Round, Session.Boss.Level);
            HpBar.SetValue(DisplayedBossHp, IsReplaying ? displayedBossMaxHp : Session.Boss.MaxHp);
            if (!IsReplaying)
            {
                Map.ClearPawns();
            }

            readyButton.SetEnabled(!IsReplaying && Session.Phase == GamePhase.Building);
            RefreshHand();
            RefreshHeroes();
            RefreshHighlights();
        }

        public void Dispose()
        {
            scheduledStep?.Pause();
            scheduledStep = null;
            Map.HexClicked -= OnHexClicked;
            Map.RotateRequested -= RotateSelected;
            Map.BossDamaged -= OnBossDamaged;
            Map.HeroDamaged -= OnHeroDamaged;
            Popups.ClearPopups();
            HpBar.UnregisterCallback<ClickEvent>(OnHpBarClicked);
            root.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            readyButton.clicked -= PressReady;
            rotateLeftButton.clicked -= RotateLeft;
            rotateRightButton.clicked -= RotateRight;
            speedButton.clicked -= ToggleFastForward;
            heroDetailsClose.clicked -= HideHeroDetails;
            restartButton.clicked -= OnRestartClicked;
            rulesCloseButton.clicked -= HideRules;
            Session.StateChanged -= Refresh;
        }

        private void RefreshHand()
        {
            passageRow.Clear();
            foreach (var card in Session.Hand.Passages)
            {
                var element = CreateCardElement(card);
                var preview = new PassagePreviewElement { Exits = card.Exits };
                element.Add(preview);
                var id = card.Id;
                element.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (evt.button == 1)
                    {
                        RotateCard(id, 1);
                        evt.StopPropagation();
                    }
                });
                element.RegisterCallback<WheelEvent>(evt =>
                {
                    var steps = MapViewModel.WheelSteps(evt.delta.y);
                    if (steps != 0)
                    {
                        RotateCard(id, steps);
                    }

                    evt.StopPropagation();
                });
                passageRow.Add(element);
            }

            trapRow.Clear();
            foreach (var card in Session.Hand.Traps)
            {
                var element = CreateCardElement(card);
                element.AddToClassList("card--trap");
                var title = new Label(card.Definition.DisplayName);
                title.AddToClassList("card__title");
                var summary = new Label(GameTexts.TrapSummary(card.Definition, Session.Balance, Session.Party.Level));
                summary.AddToClassList("card__summary");
                element.Add(title);
                element.Add(summary);
                trapRow.Add(element);
            }

            var selected = SelectedCardId.HasValue ? Session.Hand.Find(SelectedCardId.Value) : null;
            var rotatable = selected != null && selected.Kind == CardKind.Passage;
            rotateLeftButton.SetEnabled(rotatable && !IsReplaying);
            rotateRightButton.SetEnabled(rotatable && !IsReplaying);
        }

        private VisualElement CreateCardElement(Card card)
        {
            var element = new VisualElement { name = "card-" + card.Id };
            element.AddToClassList("card");
            if (SelectedCardId == card.Id)
            {
                element.AddToClassList(SelectedCardClass);
            }

            var id = card.Id;
            element.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.button == 0)
                {
                    SelectCard(id);
                }
            });
            return element;
        }

        private void RefreshHeroes()
        {
            heroRow.Clear();
            var party = IsReplaying ? displayedParty : Session.Party;
            for (var slot = 0; slot < party.Members.Count; slot++)
            {
                var hero = party.Members[slot];
                var card = new VisualElement { name = "hero-" + hero.Id };
                card.AddToClassList("hero-card");
                // Цвет карточки совпадает с цветом пешки героя на доске (слот = место в отряде).
                var color = HeroColors.ForSlot(slot);
                card.style.borderTopColor = color;
                card.style.borderRightColor = color;
                card.style.borderBottomColor = color;
                card.style.borderLeftColor = color;
                var marker = new VisualElement();
                marker.AddToClassList("hero-card__marker");
                marker.style.backgroundColor = color;
                card.Add(marker);
                var hp = HeroHp(hero);
                if (hp <= 0)
                {
                    card.AddToClassList(DeadHeroClass);
                }

                var nameLabel = new Label(hero.Name);
                nameLabel.AddToClassList("hero-card__name");
                var classLabel = new Label($"{GameTexts.ClassName(hero.Class)}, ур. {hero.Level}");
                classLabel.AddToClassList("hero-card__class");
                var hpLabel = new Label($"ХП {hp}/{hero.MaxHp}");
                hpLabel.AddToClassList("hero-card__hp");
                card.Add(nameLabel);
                card.Add(classLabel);
                card.Add(hpLabel);
                card.Add(CreateHpBar(hp, hero.MaxHp));

                var target = hero;
                card.RegisterCallback<ClickEvent>(_ => ShowHeroDetails(target));
                heroRow.Add(card);
            }
        }

        private static VisualElement CreateHpBar(int hp, int maxHp)
        {
            var bar = new VisualElement();
            bar.AddToClassList("hero-card__hp-bar");
            var fill = new VisualElement();
            fill.AddToClassList(HeroHpFillClass);
            var share = maxHp > 0 ? Mathf.Clamp01((float)hp / maxHp) : 0f;
            fill.style.width = Length.Percent(share * 100f);
            fill.EnableInClassList(HeroHpMidClass, share <= 0.5f && share > 0.25f);
            fill.EnableInClassList(HeroHpLowClass, share <= 0.25f);
            bar.Add(fill);
            return bar;
        }

        private void RefreshHighlights()
        {
            Map.SetSpawnCandidates(!IsReplaying && Session.Phase == GamePhase.Building
                ? Session.Map.GetFarthestCells()
                : null);
            Map.Notify();

            var selected = !IsReplaying && SelectedCardId.HasValue ? Session.Hand.Find(SelectedCardId.Value) : null;
            if (selected is PassageCard passage)
            {
                Map.SetHighlights(Session.Map.GetValidPassagePositions(passage.Exits));
                Map.GhostExits = passage.Exits;
            }
            else if (selected is TrapCard)
            {
                Map.SetHighlights(Session.Map.Cells
                    .Where(c => Session.Map.CanPlaceTrap(c.Coord) == PlacementError.None)
                    .Select(c => c.Coord));
                Map.GhostExits = null;
            }
            else
            {
                Map.SetHighlights(null);
                Map.GhostExits = null;
            }
        }

        private void ScheduleNextEvent()
        {
            if (pendingEvents == null)
            {
                return;
            }

            var next = pendingEvents.Peek();
            var delay = next is PartyMoved ? CurrentStepDelay : CurrentStepDelay * 2.5f;
            scheduledStep = root.schedule.Execute(() =>
            {
                PlayNextEvent();
                ScheduleNextEvent();
            }).StartingIn((long)(delay * 1000f));
        }

        private void PlayNextEvent()
        {
            if (pendingEvents == null || pendingEvents.Count == 0)
            {
                FinishReplay();
                return;
            }

            var gameEvent = pendingEvents.Dequeue();
            Apply(gameEvent);
            var text = Describe(gameEvent);
            if (text != null)
            {
                Status = text;
            }

            if (pendingEvents.Count == 0)
            {
                FinishReplay();
            }
            else
            {
                Refresh();
            }
        }

        private void Apply(IGameEvent gameEvent)
        {
            switch (gameEvent)
            {
                case PartySpawned spawned:
                    Map.SetPawns(displayedParty.Members.Select(h => h.Id), spawned.At);
                    break;
                case PartyMoved moved:
                    Map.MoveDuration = PawnMoveDuration;
                    Map.MovePawns(moved.To);
                    break;
                case CharacterDied died:
                    if (died.Character is Hero deadHero)
                    {
                        Map.KillPawn(deadHero.Id);
                    }
                    else if (died.Character is Boss)
                    {
                        Map.KillBoss();
                    }

                    break;
                case TrapTriggered trap:
                    DamageHero(trap.Hero, trap.Result.Damage);
                    break;
                case TrapSpent spent:
                    Map.RemoveReplayTrap(spent.At);
                    break;
                case AttackResolved attack:
                    if (attack.Result.Target is Hero hero)
                    {
                        DamageHero(hero, attack.Result.Damage);
                    }
                    else
                    {
                        displayedBossHp = Math.Max(0, displayedBossHp - attack.Result.Damage);
                        Map.DamageBoss(attack.Result.Damage);
                    }

                    break;
                case BattleEnded ended:
                    if (ended.BossWon)
                    {
                        displayedBossHp = displayedBossMaxHp;
                    }

                    break;
                case BossLeveledUp leveled:
                    displayedBossHp = Math.Max(0, displayedBossHp + leveled.MaxHp - displayedBossMaxHp);
                    displayedBossMaxHp = leveled.MaxHp;
                    displayedBossLevel = leveled.NewLevel;
                    break;
                case RoundStarted started:
                    displayedRound = started.Round;
                    break;
                case GameOver over:
                    gameOverLabel.text = GameTexts.Describe(over);
                    gameOverPanel.RemoveFromClassList(HiddenClass);
                    break;
            }
        }

        private void FinishReplay()
        {
            pendingEvents = null;
            scheduledStep = null;
            Map.ClearPawns();
            Map.SetReplayTraps(null);
            if (Session.Phase == GamePhase.GameOver)
            {
                gameOverPanel.RemoveFromClassList(HiddenClass);
            }
            else
            {
                Map.ReviveBoss();
            }

            SyncDisplayedState();
            Refresh();
        }

        private void SyncDisplayedState()
        {
            displayedParty = Session.Party;
            displayedBossHp = Session.Boss.CurrentHp;
            displayedBossMaxHp = Session.Boss.MaxHp;
            displayedBossLevel = Session.Boss.Level;
            displayedRound = Session.Round;
            displayedHeroHp.Clear();
            foreach (var hero in displayedParty.Members)
            {
                displayedHeroHp[hero.Id] = hero.CurrentHp;
            }
        }

        private void DamageHero(Hero hero, int damage)
        {
            displayedHeroHp[hero.Id] = Math.Max(0, HeroHp(hero) - damage);
            Map.DamageHero(hero.Id, damage);
        }

        private int HeroHp(Hero hero)
        {
            return displayedHeroHp.TryGetValue(hero.Id, out var hp) ? hp : hero.CurrentHp;
        }

        private void AddStat(string text)
        {
            var label = new Label(text);
            label.AddToClassList("hero-details__stat");
            heroDetailsStats.Add(label);
        }

        private void OnHexClicked(HexCoord coord, int button)
        {
            if (button == 1)
            {
                RotateSelected(1);
                return;
            }

            ClickHex(coord);
        }

        private void OnHpBarClicked(ClickEvent evt) => ShowBossDetails();

        /// <summary>Числа урона вылетают только при пошаговом проигрывании: при «Пропустить» они бы слиплись.</summary>
        private void OnBossDamaged(int damage)
        {
            if (scheduledStep != null)
            {
                Popups.Spawn(damage);
            }
        }

        private void OnHeroDamaged(int heroId, int damage)
        {
            if (scheduledStep != null)
            {
                Popups.Spawn(damage, heroId);
            }
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (HandleKey(evt.keyCode))
            {
                evt.StopPropagation();
            }
        }

        private void RotateLeft() => RotateSelected(-1);

        private void RotateRight() => RotateSelected(1);

        private void OnRestartClicked() => RestartRequested?.Invoke();

        private static string Describe(IGameEvent gameEvent) => gameEvent == null ? null : GameTexts.Describe(gameEvent);

        private T Require<T>(string elementName) where T : VisualElement
        {
            var element = root.Q<T>(elementName);
            if (element == null)
            {
                throw new InvalidOperationException($"GameScreen.uxml: element '{elementName}' of type {typeof(T).Name} not found.");
            }

            return element;
        }
    }
}
