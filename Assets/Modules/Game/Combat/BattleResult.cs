using System.Collections.Generic;

namespace DungeonMaster.Game.Combat
{
    public sealed class BattleResult
    {
        public BattleResult(bool bossWon, int rounds, IReadOnlyList<AttackResult> attacks)
        {
            BossWon = bossWon;
            Rounds = rounds;
            Attacks = attacks;
        }

        public bool BossWon { get; }

        public int Rounds { get; }

        public IReadOnlyList<AttackResult> Attacks { get; }
    }
}
