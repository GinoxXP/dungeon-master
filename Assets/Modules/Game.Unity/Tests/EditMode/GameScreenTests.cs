using System.Linq;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Characters;
using DungeonMaster.Game.Dungeon;
using DungeonMaster.Game.Events;
using DungeonMaster.Game.Session;
using DungeonMaster.Game.Unity.Map;
using DungeonMaster.Game.Unity.Presentation;
using DungeonMaster.Game.Unity.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.Tests
{
    public class GameScreenTests
    {
        private const string UxmlPath = "Assets/Modules/Game.Unity/UI/GameScreen.uxml";

        private VisualElement root;
        private GameSession session;
        private GameScreen screen;

        [SetUp]
        public void SetUp()
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            Assert.That(tree, Is.Not.Null, UxmlPath);
            root = new VisualElement();
            tree.CloneTree(root);
            session = new GameSession(new SeededRandom(1), CharacterClass.Fighter);
            screen = new GameScreen(root, session, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            screen.Dispose();
        }

        [Test]
        public void Hand_ShowsPassagesLeftAndTrapsRight()
        {
            var passages = root.Q("passage-cards");
            var traps = root.Q("trap-cards");
            Assert.That(passages.childCount, Is.EqualTo(7));
            Assert.That(traps.childCount, Is.EqualTo(4));
            var bottom = root.Q("bottom-bar");
            Assert.That(bottom.IndexOf(root.Q("hp-bar-container")), Is.LessThan(bottom.IndexOf(passages)));
            Assert.That(bottom.IndexOf(passages), Is.LessThan(bottom.IndexOf(traps)));
        }

        [Test]
        public void HpBar_ShowsBossHp()
        {
            Assert.That(screen.HpBar.Text, Is.EqualTo($"{session.Boss.MaxHp}/{session.Boss.MaxHp}"));
            Assert.That(screen.HpBar.Current, Is.EqualTo(session.Boss.CurrentHp));
        }

        [Test]
        public void HeroCards_ShowWholeParty()
        {
            var heroes = root.Q("hero-cards");
            Assert.That(heroes.childCount, Is.EqualTo(session.Party.Members.Count));
            var first = session.Party.Members[0];
            Assert.That(root.Q("hero-" + first.Id).Q<Label>(className: "hero-card__name").text, Is.EqualTo(first.Name));
        }

        [Test]
        public void HeroDetails_ShowAndHide()
        {
            var details = root.Q("hero-details");
            Assert.That(details.ClassListContains(GameScreen.HiddenClass), Is.True);

            var hero = session.Party.Members[0];
            screen.ShowHeroDetails(hero);
            Assert.That(details.ClassListContains(GameScreen.HiddenClass), Is.False);
            Assert.That(root.Q<Label>("hero-details-title").text, Does.Contain(hero.Name));
            Assert.That(root.Q("hero-details-stats").childCount, Is.EqualTo(4 + 6));

            screen.HideHeroDetails();
            Assert.That(details.ClassListContains(GameScreen.HiddenClass), Is.True);
        }

        [Test]
        public void BossDetails_ShowPlayerStats()
        {
            var details = root.Q("hero-details");
            var boss = session.Boss;

            screen.ShowBossDetails();

            Assert.That(details.ClassListContains(GameScreen.HiddenClass), Is.False);
            Assert.That(screen.DetailsCharacter, Is.SameAs(boss));
            Assert.That(screen.DetailsHero, Is.Null);
            Assert.That(root.Q<Label>("hero-details-title").text, Does.Contain(boss.Name).And.Contain($"ур. {boss.Level}"));
            var stats = root.Q("hero-details-stats").Query<Label>().ToList().Select(l => l.text).ToList();
            Assert.That(stats.Count, Is.EqualTo(4 + 6));
            Assert.That(stats[0], Is.EqualTo($"ХП: {boss.CurrentHp}/{boss.MaxHp}"));
            Assert.That(stats, Has.Some.Contains($"Атака: +{boss.AttackModifier} "));

            screen.HideHeroDetails();
            Assert.That(details.ClassListContains(GameScreen.HiddenClass), Is.True);
            Assert.That(screen.DetailsCharacter, Is.Null);
        }

        [Test]
        public void SelectingPassage_HighlightsValidPositions()
        {
            var card = session.Hand.Passages[0];
            screen.SelectCard(card.Id);

            Assert.That(screen.SelectedCardId, Is.EqualTo(card.Id));
            Assert.That(root.Q("card-" + card.Id).ClassListContains(GameScreen.SelectedCardClass), Is.True);
            Assert.That(screen.Map.Highlights, Is.EquivalentTo(session.Map.GetValidPassagePositions(card.Exits)));
            Assert.That(screen.Map.GhostExits, Is.EqualTo(card.Exits));

            screen.SelectCard(card.Id);
            Assert.That(screen.SelectedCardId, Is.Null);
            Assert.That(screen.Map.Highlights, Is.Empty);
        }

        [Test]
        public void RotateButtons_RotateSelectedPassage()
        {
            var card = session.Hand.Passages[0];
            var original = card.Exits;
            screen.SelectCard(card.Id);

            UiTestUtils.Click(root.Q<Button>("rotate-right"));
            Assert.That(card.Exits, Is.EqualTo(original.Rotate(1)));
            Assert.That(screen.Map.GhostExits, Is.EqualTo(card.Exits));

            UiTestUtils.Click(root.Q<Button>("rotate-left"));
            Assert.That(card.Exits, Is.EqualTo(original));
        }

        [Test]
        public void HotkeysQE_RotateSelectedPassage()
        {
            var card = session.Hand.Passages[0];
            var original = card.Exits;
            screen.SelectCard(card.Id);

            Assert.That(screen.HandleKey(UnityEngine.KeyCode.E), Is.True);
            Assert.That(card.Exits, Is.EqualTo(original.Rotate(1)));
            Assert.That(screen.HandleKey(UnityEngine.KeyCode.Q), Is.True);
            Assert.That(card.Exits, Is.EqualTo(original));
            Assert.That(screen.HandleKey(UnityEngine.KeyCode.W), Is.False);
        }

        [Test]
        public void WheelOverMap_RotatesSelectedPassage()
        {
            var card = session.Hand.Passages[0];
            var original = card.Exits;
            screen.SelectCard(card.Id);

            screen.Map.SimulateWheel(3f);
            Assert.That(card.Exits, Is.EqualTo(original.Rotate(1)));
            Assert.That(screen.Map.GhostExits, Is.EqualTo(card.Exits));

            screen.Map.SimulateWheel(-3f);
            Assert.That(card.Exits, Is.EqualTo(original));
        }

        [Test]
        public void RotateCard_SelectsAndRotatesCardInHand()
        {
            var card = session.Hand.Passages[1];
            var expected = card.Exits.Rotate(-1);

            screen.RotateCard(card.Id, -1);

            Assert.That(screen.SelectedCardId, Is.EqualTo(card.Id));
            Assert.That(card.Exits, Is.EqualTo(expected));
            Assert.That(root.Q("card-" + card.Id).ClassListContains(GameScreen.SelectedCardClass), Is.True);
        }

        [Test]
        public void RotateCard_IgnoresTrapCards()
        {
            var trap = session.Hand.Traps[0];
            screen.RotateCard(trap.Id, 1);
            Assert.That(screen.SelectedCardId, Is.Null);
        }

        [Test]
        public void Hotkeys_IgnoredDuringReplay()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 10f);
            var card = session.Hand.Passages[0];
            screen.SelectCard(card.Id);
            screen.PressReady();
            Assert.That(screen.IsReplaying, Is.True);
            var before = session.Hand.Passages.Select(p => p.Exits).ToList();

            screen.HandleKey(UnityEngine.KeyCode.E);
            screen.RotateCard(card.Id, 1);

            Assert.That(session.Hand.Passages.Select(p => p.Exits), Is.EqualTo(before));
            screen.SkipReplay();
        }

        [Test]
        public void ClickOnMap_PlacesSelectedPassage()
        {
            var card = session.Hand.Passages[0];
            var position = session.Map.GetValidPassagePositions(card.Exits).First();
            screen.SelectCard(card.Id);

            screen.Map.SimulateClick(position);

            Assert.That(session.Map.IsOccupied(position), Is.True);
            Assert.That(root.Q("passage-cards").childCount, Is.EqualTo(6));
            Assert.That(screen.SelectedCardId, Is.Null);
        }

        [Test]
        public void RightClickOnMap_RotatesInsteadOfPlacing()
        {
            var card = session.Hand.Passages[0];
            var expected = card.Exits.Rotate(1);
            screen.SelectCard(card.Id);

            screen.Map.SimulateClick(new HexCoord(1, 0), 1);

            Assert.That(card.Exits, Is.EqualTo(expected));
            Assert.That(session.Map.Count, Is.EqualTo(1));
        }

        [Test]
        public void ClickWithoutSelection_ShowsHint()
        {
            var result = screen.ClickHex(new HexCoord(1, 0));
            Assert.That(result.Error, Is.EqualTo(CommandError.CardNotFound));
            Assert.That(screen.Status, Is.Not.Empty);
        }

        [Test]
        public void InvalidPlacement_ShowsReason()
        {
            var card = session.Hand.Passages[0];
            screen.SelectCard(card.Id);
            var result = screen.ClickHex(new HexCoord(6, 0));
            Assert.That(result.Success, Is.False);
            Assert.That(screen.Status, Is.Not.Empty);
            Assert.That(screen.SelectedCardId, Is.EqualTo(card.Id));
        }

        [Test]
        public void TrapCard_HighlightsPlacedPassagesOnly()
        {
            var passage = session.Hand.Passages[0];
            var position = session.Map.GetValidPassagePositions(passage.Exits).First();
            screen.SelectCard(passage.Id);
            screen.ClickHex(position);

            var trap = session.Hand.Traps[0];
            screen.SelectCard(trap.Id);
            Assert.That(screen.Map.Highlights, Is.EquivalentTo(new[] { position }));

            Assert.That(screen.ClickHex(position).Success, Is.True);
            Assert.That(root.Q("trap-cards").childCount, Is.EqualTo(3));
        }

        [Test]
        public void ReadyButton_PlaysWholeRound()
        {
            UiTestUtils.Click(root.Q<Button>("ready-button"));

            Assert.That(screen.IsReplaying, Is.False);
            Assert.That(screen.Map.PartyPosition, Is.Null);
            Assert.That(screen.Map.ReplayTraps, Is.Null);
            var gameOver = root.Q("game-over");
            if (session.Phase == GamePhase.GameOver)
            {
                Assert.That(gameOver.ClassListContains(GameScreen.HiddenClass), Is.False);
                Assert.That(root.Q<Button>("ready-button").enabledSelf, Is.False);
            }
            else
            {
                Assert.That(gameOver.ClassListContains(GameScreen.HiddenClass), Is.True);
                Assert.That(root.Q<Label>("round-label").text, Does.Contain("Раунд 2"));
                Assert.That(root.Q("hero-cards").childCount, Is.EqualTo(session.Party.Members.Count));
                Assert.That(root.Q("trap-cards").childCount, Is.EqualTo(session.Hand.Traps.Count));
                Assert.That(screen.HpBar.Current, Is.EqualTo(session.Boss.MaxHp));
            }
        }

        [Test]
        public void ReusableTraps_StayOnMapAfterRound()
        {
            var passage = session.Hand.Passages[0];
            var position = session.Map.GetValidPassagePositions(passage.Exits).First();
            screen.SelectCard(passage.Id);
            screen.ClickHex(position);
            screen.SelectCard(session.Hand.Traps[0].Id);
            screen.ClickHex(position);

            screen.PressReady();

            Assert.That(session.Map.TryGetCell(position, out var cell) && cell.HasTrap, Is.True);
        }

        [Test]
        public void StepByStepReplay_RemovesSpentTrapsWhenTheyFire()
        {
            screen.Dispose();
            session = new GameSession(new SeededRandom(1), CharacterClass.Fighter,
                new DungeonMaster.Game.Rules.BalanceSettings { SingleUseTraps = true });
            screen = new GameScreen(root, session, 10f);
            var passage = session.Hand.Passages[0];
            var position = session.Map.GetValidPassagePositions(passage.Exits).First();
            screen.SelectCard(passage.Id);
            screen.ClickHex(position);
            var trap = session.Hand.Traps[0];
            screen.SelectCard(trap.Id);
            screen.ClickHex(position);

            screen.PressReady();

            // Логика уже отработала ход, но визуализация ещё не проиграла срабатывание.
            Assert.That(screen.IsReplaying, Is.True);
            Assert.That(screen.Map.ReplayTraps, Is.EquivalentTo(new[] { position }));

            screen.SkipReplay();
            Assert.That(screen.IsReplaying, Is.False);
            Assert.That(screen.Map.ReplayTraps, Is.Null);
        }

        [Test]
        public void HpBar_DuringReplay_KeepsPreRoundMaxUntilBossLevelsUp()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 10f);
            var startMax = session.Boss.MaxHp;

            screen.PressReady();
            Assume.That(session.Phase, Is.EqualTo(GamePhase.Building), "seed 1: boss must survive round 1");
            Assume.That(session.Boss.MaxHp, Is.GreaterThan(startMax));

            // Логика уже подняла уровень босса, но визуализация ещё не проиграла BossLeveledUp.
            Assert.That(screen.IsReplaying, Is.True);
            Assert.That(screen.HpBar.Max, Is.EqualTo(startMax));
            Assert.That(screen.HpBar.Current, Is.EqualTo(startMax));
            Assert.That(root.Q<Label>("round-label").text, Does.Contain("Раунд 1").And.Contain("ур. 5"));

            screen.SkipReplay();
            Assert.That(root.Q<Label>("round-label").text, Does.Contain("Раунд 2").And.Contain("ур. 6"));
            Assert.That(screen.HpBar.Max, Is.EqualTo(session.Boss.MaxHp));
            Assert.That(screen.HpBar.Current, Is.EqualTo(session.Boss.CurrentHp));
        }

        [Test]
        public void RestartButton_RaisesRestartRequested()
        {
            var raised = false;
            screen.RestartRequested += () => raised = true;
            UiTestUtils.Click(root.Q<Button>("restart-button"));
            Assert.That(raised, Is.True);
        }

        [Test]
        public void Rules_HiddenByDefault()
        {
            Assert.That(screen.IsRulesVisible, Is.False);
            Assert.That(root.Q("rules").ClassListContains(GameScreen.HiddenClass), Is.True);
        }

        [Test]
        public void Rules_ShownOnStart_ClosedByButton()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 0f, showRules: true);
            Assert.That(screen.IsRulesVisible, Is.True);

            UiTestUtils.Click(root.Q<Button>("rules-close"));
            Assert.That(screen.IsRulesVisible, Is.False);
        }

        [Test]
        public void Rules_BlockHotkeys_EscapeCloses()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 0f, showRules: true);

            Assert.That(screen.HandleKey(UnityEngine.KeyCode.Space), Is.True);
            Assert.That(screen.IsFastForward, Is.False);
            Assert.That(screen.IsRulesVisible, Is.True);

            screen.HandleKey(UnityEngine.KeyCode.Escape);
            Assert.That(screen.IsRulesVisible, Is.False);
        }

        [Test]
        public void Rules_HiddenAgainOnRestartScreen()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 0f, showRules: true);
            screen.Dispose();
            screen = new GameScreen(root, session, 0f);
            Assert.That(screen.IsRulesVisible, Is.False);
        }

        [Test]
        public void SpawnCandidates_AreFarthestCellsWhileBuilding()
        {
            Assert.That(screen.Map.SpawnCandidates, Is.EquivalentTo(session.Map.GetFarthestCells()));

            var card = session.Hand.Passages[0];
            var position = session.Map.GetValidPassagePositions(card.Exits).First();
            screen.SelectCard(card.Id);
            screen.ClickHex(position);

            Assert.That(screen.Map.SpawnCandidates, Is.EquivalentTo(session.Map.GetFarthestCells()));
            Assert.That(screen.Map.SpawnCandidates, Does.Contain(position));
        }

        [Test]
        public void SpawnCandidates_HiddenDuringReplay()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 10f);

            screen.PressReady();

            Assert.That(screen.IsReplaying, Is.True);
            Assert.That(screen.Map.SpawnCandidates, Is.Empty);
            screen.SkipReplay();
            if (session.Phase == GamePhase.Building)
            {
                Assert.That(screen.Map.SpawnCandidates, Is.EquivalentTo(session.Map.GetFarthestCells()));
            }
        }

        [Test]
        public void HeroCards_ColoredLikePawns()
        {
            for (var slot = 0; slot < session.Party.Members.Count; slot++)
            {
                var card = root.Q("hero-" + session.Party.Members[slot].Id);
                var expected = HeroColors.ForSlot(slot);
                Assert.That(card.style.borderLeftColor.value, Is.EqualTo(expected));
                Assert.That(card.Q(className: "hero-card__marker").style.backgroundColor.value, Is.EqualTo(expected));
            }
        }

        [Test]
        public void Pawns_OnePerHeroAtSpawn_ThenMoveTogether()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 10f);
            var heroIds = session.Party.Members.Select(h => h.Id).ToList();
            screen.PressReady();
            Assert.That(screen.Map.Pawns, Is.Empty);

            IGameEvent played;
            do
            {
                played = screen.StepReplay();
            }
            while (!(played is PartySpawned));

            var spawned = (PartySpawned)played;
            Assert.That(screen.Map.Pawns.Select(p => p.HeroId), Is.EqualTo(heroIds));
            Assert.That(screen.Map.Pawns.Select(p => p.Slot), Is.EqualTo(Enumerable.Range(0, heroIds.Count)));
            Assert.That(screen.Map.Pawns.All(p => p.Coord == spawned.At && !p.IsDead), Is.True);

            while (screen.IsReplaying && !(played is PartyMoved))
            {
                played = screen.StepReplay();
            }

            if (played is PartyMoved moved)
            {
                Assert.That(screen.Map.Pawns.Where(p => !p.IsDead).All(p => p.Coord == moved.To), Is.True);
                Assert.That(screen.Map.PartyPosition, Is.EqualTo(moved.To));
            }

            screen.SkipReplay();
            Assert.That(screen.Map.Pawns, Is.Empty);
        }

        [Test]
        public void Pawns_DeadHeroStaysWhereHeDied()
        {
            // Отряд из 4 героев и ловушки на всех проходах; ищем сид, где кто-то погибает (в пути или в бою).
            var settings = new DungeonMaster.Game.Rules.BalanceSettings
            {
                PartySizeGrowsWithRound = false,
                PartySizeWeights = new[] { 0, 0, 0, 1 },
            };
            for (var seed = 1; seed <= 50; seed++)
            {
                screen.Dispose();
                session = new GameSession(new SeededRandom(seed), CharacterClass.Fighter, settings);
                screen = new GameScreen(root, session, 10f);
                BuildDungeonWithTraps();
                screen.PressReady();

                HeroPawn dead = null;
                HexCoord deathCoord = default;
                while (screen.IsReplaying)
                {
                    var played = screen.StepReplay();
                    if (played is CharacterDied died && died.Character is Hero hero && screen.Map.Pawns.Count > 0)
                    {
                        dead = screen.Map.Pawns.Single(p => p.HeroId == hero.Id);
                        Assert.That(dead.IsDead, Is.True);
                        deathCoord = dead.Coord;
                    }
                    else if (played is PartyMoved && dead != null)
                    {
                        Assert.That(dead.Coord, Is.EqualTo(deathCoord), "пешка погибшего осталась на гексе гибели");
                    }
                }

                if (dead != null)
                {
                    return;
                }
            }

            Assert.Inconclusive("Ни в одном сиде герой не погиб.");
        }

        [Test]
        public void MapModel_DeadPawnStays_AlivePawnsMove()
        {
            var model = new MapViewModel();
            var start = new HexCoord(2, 0);
            var next = new HexCoord(1, 0);
            model.SetPawns(new[] { 10, 11, 12 }, start);

            model.KillPawn(11);
            model.MovePawns(next);

            Assert.That(model.Pawns.Select(p => p.Coord), Is.EqualTo(new[] { next, start, next }));
            Assert.That(model.Pawns.Select(p => p.IsDead), Is.EqualTo(new[] { false, true, false }));
            Assert.That(model.PartyPosition, Is.EqualTo(next));

            model.KillPawn(10);
            model.KillPawn(12);
            Assert.That(model.PartyPosition, Is.Null);

            model.ClearPawns();
            Assert.That(model.Pawns, Is.Empty);
        }

        [Test]
        public void BossPawn_StandsOnLair()
        {
            Assert.That(screen.Map.BossCoord, Is.EqualTo(session.Map.LairCoord));
            Assert.That(screen.Map.IsBossDead, Is.False);
        }

        [Test]
        public void BossHit_RaisesBossDamagedAndSpawnsPopup()
        {
            // Без ловушек отряд почти всегда доходит до логова; ищем сид, где по боссу попали.
            for (var seed = 1; seed <= 50; seed++)
            {
                screen.Dispose();
                session = new GameSession(new SeededRandom(seed), CharacterClass.Fighter);
                screen = new GameScreen(root, session, 10f);
                var damaged = new System.Collections.Generic.List<int>();
                screen.Map.BossDamaged += damaged.Add;
                screen.PressReady();

                while (screen.IsReplaying)
                {
                    var played = screen.StepReplay();
                    if (played is AttackResolved attack && attack.Result.Target is Boss && attack.Result.Damage > 0)
                    {
                        Assert.That(damaged.Last(), Is.EqualTo(attack.Result.Damage));
                        var popups = root.Q("popup-layer").Query<Label>(className: DamagePopupLayer.PopupClass).ToList();
                        Assert.That(popups, Is.Not.Empty);
                        Assert.That(popups.Last().text, Is.EqualTo(attack.Result.Damage.ToString()));
                        screen.SkipReplay();
                        Assert.That(screen.Popups.ActiveCount, Is.EqualTo(0));
                        return;
                    }
                }
            }

            Assert.Inconclusive("Ни в одном сиде герои не ранили босса.");
        }

        [Test]
        public void HeroHit_SpawnsHeroPopup()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 10f);
            var damaged = new System.Collections.Generic.List<(int hero, int damage)>();
            screen.Map.HeroDamaged += (hero, damage) => damaged.Add((hero, damage));
            BuildDungeonWithTraps();
            screen.PressReady();
            while (screen.IsReplaying)
            {
                var played = screen.StepReplay();
                if (played is TrapTriggered trap && trap.Result.Damage > 0)
                {
                    Assert.That(damaged.Last(), Is.EqualTo((trap.Hero.Id, trap.Result.Damage)));
                    var popup = root.Q("popup-layer").Query<Label>(className: DamagePopupLayer.HeroPopupClass).ToList().Last();
                    Assert.That(popup.text, Is.EqualTo(trap.Result.Damage.ToString()));
                    Assert.That(popup.ClassListContains(DamagePopupLayer.PopupClass), Is.True);
                    return;
                }
            }

            Assert.Inconclusive("Ловушки никого не ранили.");
        }

        [Test]
        public void DamagePopup_WaitsHiddenUntilPawnAppears()
        {
            var layer = screen.Popups;
            layer.Anchor = heroId => heroId.HasValue ? (UnityEngine.Vector2?)null : new UnityEngine.Vector2(10f, 20f);
            var hero = layer.Spawn(3, 42);
            var boss = layer.Spawn(5);
            Assert.That(hero.style.opacity.value, Is.EqualTo(0f));
            Assert.That(hero.ClassListContains(DamagePopupLayer.HeroPopupClass), Is.True);
            Assert.That(boss.style.opacity.value, Is.EqualTo(1f));
            Assert.That(boss.ClassListContains(DamagePopupLayer.HeroPopupClass), Is.False);
        }

        [Test]
        public void BossHit_NoPopupsWhenReplayIsInstant()
        {
            var damaged = 0;
            screen.Map.BossDamaged += _ => damaged++;
            screen.PressReady();
            Assert.That(screen.Popups.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void MapModel_BossDiesAndRevives()
        {
            var model = new MapViewModel { Map = session.Map };
            var hits = 0;
            model.BossDamaged += _ => hits++;
            model.DamageBoss(0);
            model.DamageBoss(5);
            Assert.That(hits, Is.EqualTo(1));

            model.KillBoss();
            Assert.That(model.IsBossDead, Is.True);
            model.ReviveBoss();
            Assert.That(model.IsBossDead, Is.False);
        }

        [Test]
        public void DamagePopup_PopsThenFades()
        {
            var start = DamagePopupLayer.Evaluate(0f);
            var peak = DamagePopupLayer.Evaluate(0.15f);
            var end = DamagePopupLayer.Evaluate(1f);
            Assert.That(start.opacity, Is.EqualTo(1f));
            Assert.That(peak.scale, Is.GreaterThan(1.4f));
            Assert.That(end.scale, Is.EqualTo(1f));
            Assert.That(end.rise, Is.GreaterThan(peak.rise));
            Assert.That(end.opacity, Is.EqualTo(0f).Within(1e-4));
        }

        [Test]
        public void HeroCards_ShowHpBar()
        {
            foreach (var hero in session.Party.Members)
            {
                var fill = root.Q("hero-" + hero.Id).Q(className: GameScreen.HeroHpFillClass);
                Assert.That(fill, Is.Not.Null);
                Assert.That(fill.style.width.value.value, Is.EqualTo(100f));
                Assert.That(fill.style.width.value.unit, Is.EqualTo(LengthUnit.Percent));
            }
        }

        [Test]
        public void HeroCards_HpBarShrinksWithDamage()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 10f);
            BuildDungeonWithTraps();
            screen.PressReady();
            while (screen.IsReplaying)
            {
                var played = screen.StepReplay();
                if (played is TrapTriggered trap && trap.Result.Damage > 0 && screen.IsReplaying)
                {
                    var hero = trap.Hero;
                    var fill = root.Q("hero-" + hero.Id).Q(className: GameScreen.HeroHpFillClass);
                    Assert.That(fill.style.width.value.value, Is.LessThan(100f));
                    return;
                }
            }

            Assert.Inconclusive("Ловушки никого не ранили.");
        }

        [Test]
        public void SpeedButton_ShowsIconAndClearHint()
        {
            var button = root.Q<Button>("speed-button");
            Assert.That(button.text, Is.Empty);
            Assert.That(button.Q<FastForwardIconElement>(), Is.Not.Null);
            Assert.That(button.tooltip, Does.Contain("Ускорить время"));
            Assert.That(root.Q<Label>("camera-hint").text, Does.Contain("Пробел — ускорить время"));

            UiTestUtils.Click(button);
            Assert.That(button.Q<FastForwardIconElement>().IsActive, Is.True);
        }

        private void BuildDungeonWithTraps()
        {
            foreach (var passage in session.Hand.Passages.ToList())
            {
                var positions = session.Map.GetValidPassagePositions(passage.Exits);
                if (positions.Count == 0)
                {
                    continue;
                }

                screen.SelectCard(passage.Id);
                screen.ClickHex(positions.First());
            }

            foreach (var trap in session.Hand.Traps.ToList())
            {
                var cell = session.Map.Cells.FirstOrDefault(c => session.Map.CanPlaceTrap(c.Coord) == PlacementError.None);
                if (cell == null)
                {
                    break;
                }

                screen.SelectCard(trap.Id);
                screen.ClickHex(cell.Coord);
            }
        }

        [Test]
        public void SpeedButton_TogglesFastForward()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 1f);
            var button = root.Q<Button>("speed-button");
            Assert.That(screen.IsFastForward, Is.False);
            Assert.That(screen.CurrentStepDelay, Is.EqualTo(1f));

            UiTestUtils.Click(button);

            Assert.That(screen.IsFastForward, Is.True);
            Assert.That(button.ClassListContains(GameScreen.SpeedActiveClass), Is.True);
            Assert.That(screen.CurrentStepDelay, Is.EqualTo(1f / GameScreen.FastForwardMultiplier));

            UiTestUtils.Click(button);

            Assert.That(screen.IsFastForward, Is.False);
            Assert.That(button.ClassListContains(GameScreen.SpeedActiveClass), Is.False);
        }

        [Test]
        public void Space_TogglesFastForwardAndDoesNotPressReady()
        {
            Assert.That(screen.HandleKey(UnityEngine.KeyCode.Space), Is.True);
            Assert.That(screen.IsFastForward, Is.True);
            Assert.That(session.Round, Is.EqualTo(1));
            Assert.That(root.Query<Button>().ToList().All(b => !b.focusable), Is.True);

            screen.HandleKey(UnityEngine.KeyCode.Space);
            Assert.That(screen.IsFastForward, Is.False);
        }

        [Test]
        public void FastForward_TogglesDuringReplay()
        {
            screen.Dispose();
            screen = new GameScreen(root, session, 10f);
            screen.PressReady();
            Assert.That(screen.IsReplaying, Is.True);

            screen.ToggleFastForward();

            Assert.That(screen.IsReplaying, Is.True);
            Assert.That(screen.CurrentStepDelay, Is.EqualTo(2f));
            screen.SkipReplay();
            Assert.That(screen.IsReplaying, Is.False);
        }
    }
}
