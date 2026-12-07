using System;
using System.Collections.Generic;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Core.Stats;
using DungeonMaster.Game.Cards;
using DungeonMaster.Game.Characters;
using DungeonMaster.Game.Combat;
using DungeonMaster.Game.Dungeon;
using DungeonMaster.Game.Events;
using DungeonMaster.Game.Exploration;
using DungeonMaster.Game.Parties;
using DungeonMaster.Game.Rules;
using DungeonMaster.Game.Traps;

namespace DungeonMaster.Game.Session
{
    /// <summary>
    /// Фасад игровой партии для визуализации. Принимает команды игрока в фазе построения,
    /// а <see cref="Ready"/> мгновенно симулирует проход героев и возвращает журнал событий.
    /// </summary>
    public sealed class GameSession
    {
        public const int BossStartLevel = 5;
        public const int HeroStartLevel = 1;

        private readonly CardDealer dealer;
        private readonly PartyFactory partyFactory;
        private readonly PartyNavigator navigator;
        private readonly TrapResolver trapResolver;
        private readonly Battle battle;

        public GameSession(IRandom random, CharacterClass? bossClass = null, BalanceSettings balance = null)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            Balance = (balance ?? new BalanceSettings()).Clone();
            var characters = new CharacterFactory(random);
            dealer = new CardDealer(random);
            partyFactory = new PartyFactory(characters, random, Balance);
            navigator = new PartyNavigator(random);
            trapResolver = new TrapResolver(random, Balance);
            battle = new Battle(random, Balance);

            Map = new DungeonMap();
            Hand = new Hand();
            Boss = bossClass.HasValue
                ? characters.CreateBoss(bossClass.Value, BossStartLevel)
                : characters.CreateRandomBoss(BossStartLevel);

            Round = 1;
            Phase = GamePhase.Building;
            var dealt = dealer.DealInitial(Hand);
            Party = partyFactory.CreatePartyForRound(Round, HeroLevelForRound(Round));
            InitialEvents = new IGameEvent[] { new RoundStarted(Round, dealt, Party) };
        }

        /// <summary>Параметры баланса партии (копия, изменения после создания не влияют).</summary>
        public BalanceSettings Balance { get; }

        /// <summary>Номер текущего раунда (с 1).</summary>
        public int Round { get; private set; }

        /// <summary>Сколько раундов игрок отбил.</summary>
        public int RoundsSurvived => Round - 1;

        public GamePhase Phase { get; private set; }

        public DungeonMap Map { get; }

        public Hand Hand { get; }

        public Boss Boss { get; }

        /// <summary>Отряд, который пойдёт в подземелье в текущем раунде.</summary>
        public Party Party { get; private set; }

        /// <summary>События, произошедшие при создании партии (раздача первых карт).</summary>
        public IReadOnlyList<IGameEvent> InitialEvents { get; }

        public event Action StateChanged;

        public CommandResult RotatePassage(int cardId, int steps)
        {
            var check = FindCard(cardId, CardKind.Passage, out var card);
            if (!check.Success)
            {
                return check;
            }

            ((PassageCard)card).Rotate(steps);
            RaiseStateChanged();
            return CommandResult.Ok;
        }

        public CommandResult CanPlacePassage(int cardId, HexCoord at)
        {
            var check = FindCard(cardId, CardKind.Passage, out var card);
            return check.Success
                ? CommandResult.FromPlacement(Map.CanPlacePassage(at, ((PassageCard)card).Exits))
                : check;
        }

        public CommandResult PlacePassage(int cardId, HexCoord at)
        {
            var check = FindCard(cardId, CardKind.Passage, out var card);
            if (!check.Success)
            {
                return check;
            }

            var result = CommandResult.FromPlacement(Map.PlacePassage(at, ((PassageCard)card).Exits));
            if (result.Success)
            {
                Hand.Remove(card);
                RaiseStateChanged();
            }

            return result;
        }

        public CommandResult CanPlaceTrap(int cardId, HexCoord at)
        {
            var check = FindCard(cardId, CardKind.Trap, out _);
            return check.Success ? CommandResult.FromPlacement(Map.CanPlaceTrap(at)) : check;
        }

        public CommandResult PlaceTrap(int cardId, HexCoord at)
        {
            var check = FindCard(cardId, CardKind.Trap, out var card);
            if (!check.Success)
            {
                return check;
            }

            var result = CommandResult.FromPlacement(Map.PlaceTrap(at, ((TrapCard)card).Trap));
            if (result.Success)
            {
                Hand.Remove(card);
                RaiseStateChanged();
            }

            return result;
        }

        /// <summary>
        /// Игрок нажал «Готов»: отряд проходит подземелье, при достижении логова — бой.
        /// Возвращает журнал событий раунда (и начала следующего, если игра продолжается).
        /// </summary>
        public IReadOnlyList<IGameEvent> Ready()
        {
            if (Phase != GamePhase.Building)
            {
                throw new InvalidOperationException("The game is over.");
            }

            var log = new List<IGameEvent>();
            var outcome = Explore(log);
            if (outcome == null)
            {
                outcome = Fight(log);
            }

            log.Add(new RoundEnded(Round, outcome.Value));
            if (outcome == RoundOutcome.HeroesWonBattle)
            {
                Phase = GamePhase.GameOver;
                log.Add(new GameOver(RoundsSurvived));
            }
            else
            {
                StartNextRound(log);
            }

            RaiseStateChanged();
            return log;
        }

        private RoundOutcome? Explore(List<IGameEvent> log)
        {
            var spawn = navigator.ChooseSpawn(Map);
            var route = navigator.PlanRoute(Map, spawn);
            log.Add(new PartySpawned(spawn));

            for (var i = 1; i < route.Cells.Count; i++)
            {
                var from = route.Cells[i - 1];
                var to = route.Cells[i];
                log.Add(new PartyMoved(from, to));

                if (Map.TryGetCell(to, out var cell) && cell.HasTrap)
                {
                    TriggerTrap(to, cell.Trap.Value, log);
                    if (Balance.SingleUseTraps)
                    {
                        log.Add(new TrapSpent(to, cell.Trap.Value));
                        Map.RemoveTrap(to);
                    }

                    if (Party.IsDefeated)
                    {
                        return RoundOutcome.HeroesDiedInDungeon;
                    }
                }
            }

            return route.ReachedLair ? (RoundOutcome?)null : RoundOutcome.HeroesGotLost;
        }

        private void TriggerTrap(HexCoord at, TrapType trap, List<IGameEvent> log)
        {
            foreach (var hero in Party.AliveMembers)
            {
                var save = trapResolver.RollSave(trap, hero.Abilities, hero.Level);
                if (save.Damage > 0)
                {
                    hero.TakeDamage(save.Damage);
                }

                log.Add(new TrapTriggered(at, hero, save));
                if (!hero.IsAlive)
                {
                    log.Add(new CharacterDied(hero));
                }
            }
        }

        private RoundOutcome Fight(List<IGameEvent> log)
        {
            log.Add(new BattleStarted(Party, Boss));
            var result = battle.Fight(Party, Boss);
            foreach (var attack in result.Attacks)
            {
                log.Add(new AttackResolved(attack));
                if (attack.TargetKilled)
                {
                    log.Add(new CharacterDied(attack.Target));
                }
            }

            log.Add(new BattleEnded(result.BossWon));
            if (!result.BossWon)
            {
                return RoundOutcome.HeroesWonBattle;
            }

            Boss.RestoreFullHp();
            return RoundOutcome.BossWonBattle;
        }

        private void StartNextRound(List<IGameEvent> log)
        {
            Round++;
            if (Boss.Level < AbilityMath.MaxLevel)
            {
                Boss.LevelUp();
                log.Add(new BossLeveledUp(Boss.Level, Boss.MaxHp));
            }

            var dealt = dealer.DealRound(Hand);
            Party = partyFactory.CreatePartyForRound(Round, HeroLevelForRound(Round));
            log.Add(new RoundStarted(Round, dealt, Party));
        }

        private static int HeroLevelForRound(int round)
        {
            return Math.Min(AbilityMath.MaxLevel, HeroStartLevel + round - 1);
        }

        private CommandResult FindCard(int cardId, CardKind kind, out Card card)
        {
            card = null;
            if (Phase != GamePhase.Building)
            {
                return CommandResult.Fail(CommandError.WrongPhase);
            }

            card = Hand.Find(cardId);
            if (card == null)
            {
                return CommandResult.Fail(CommandError.CardNotFound);
            }

            return card.Kind == kind ? CommandResult.Ok : CommandResult.Fail(CommandError.WrongCardKind);
        }

        private void RaiseStateChanged()
        {
            StateChanged?.Invoke();
        }
    }
}
