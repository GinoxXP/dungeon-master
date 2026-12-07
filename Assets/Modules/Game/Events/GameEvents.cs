using System.Collections.Generic;
using DungeonMaster.Core.Hex;
using DungeonMaster.Game.Parties;
using DungeonMaster.Game.Cards;
using DungeonMaster.Game.Characters;
using DungeonMaster.Game.Combat;
using DungeonMaster.Game.Traps;

namespace DungeonMaster.Game.Events
{
    /// <summary>Событие журнала хода. Визуализация проигрывает журнал по порядку.</summary>
    public interface IGameEvent
    {
    }

    /// <summary>Начался раунд построения: выданы карты, сгенерирован отряд героев.</summary>
    public sealed class RoundStarted : IGameEvent
    {
        public RoundStarted(int round, IReadOnlyList<Card> dealtCards, Party party)
        {
            Round = round;
            DealtCards = dealtCards;
            Party = party;
        }

        public int Round { get; }

        public IReadOnlyList<Card> DealtCards { get; }

        public Party Party { get; }
    }

    public sealed class PartySpawned : IGameEvent
    {
        public PartySpawned(HexCoord at)
        {
            At = at;
        }

        public HexCoord At { get; }
    }

    public sealed class PartyMoved : IGameEvent
    {
        public PartyMoved(HexCoord from, HexCoord to)
        {
            From = from;
            To = to;
        }

        public HexCoord From { get; }

        public HexCoord To { get; }
    }

    public sealed class TrapTriggered : IGameEvent
    {
        public TrapTriggered(HexCoord at, Hero hero, TrapSaveResult result)
        {
            At = at;
            Hero = hero;
            Result = result;
        }

        public HexCoord At { get; }

        public Hero Hero { get; }

        public TrapSaveResult Result { get; }

        public TrapType Trap => Result.Trap;
    }

    /// <summary>Ловушка разрядилась и убрана с карты.</summary>
    public sealed class TrapSpent : IGameEvent
    {
        public TrapSpent(HexCoord at, TrapType trap)
        {
            At = at;
            Trap = trap;
        }

        public HexCoord At { get; }

        public TrapType Trap { get; }
    }

    public sealed class CharacterDied : IGameEvent
    {
        public CharacterDied(Character character)
        {
            Character = character;
        }

        public Character Character { get; }
    }

    public sealed class BattleStarted : IGameEvent
    {
        public BattleStarted(Party party, Boss boss)
        {
            Party = party;
            Boss = boss;
        }

        public Party Party { get; }

        public Boss Boss { get; }
    }

    public sealed class AttackResolved : IGameEvent
    {
        public AttackResolved(AttackResult result)
        {
            Result = result;
        }

        public AttackResult Result { get; }
    }

    public sealed class BattleEnded : IGameEvent
    {
        public BattleEnded(bool bossWon)
        {
            BossWon = bossWon;
        }

        public bool BossWon { get; }
    }

    public enum RoundOutcome
    {
        /// <summary>Все герои погибли в подземелье.</summary>
        HeroesDiedInDungeon,

        /// <summary>Герои заблудились (превышен лимит шагов) и ушли.</summary>
        HeroesGotLost,

        /// <summary>Босс победил в бою.</summary>
        BossWonBattle,

        /// <summary>Герои победили босса и забрали золото.</summary>
        HeroesWonBattle,
    }

    public sealed class RoundEnded : IGameEvent
    {
        public RoundEnded(int round, RoundOutcome outcome)
        {
            Round = round;
            Outcome = outcome;
        }

        public int Round { get; }

        public RoundOutcome Outcome { get; }
    }

    public sealed class BossLeveledUp : IGameEvent
    {
        public BossLeveledUp(int newLevel, int maxHp)
        {
            NewLevel = newLevel;
            MaxHp = maxHp;
        }

        public int NewLevel { get; }

        /// <summary>Максимум ХП босса на новом уровне.</summary>
        public int MaxHp { get; }
    }

    public sealed class GameOver : IGameEvent
    {
        public GameOver(int roundsSurvived)
        {
            RoundsSurvived = roundsSurvived;
        }

        /// <summary>Сколько раундов игрок успешно отбил.</summary>
        public int RoundsSurvived { get; }
    }
}
