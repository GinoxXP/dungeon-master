using System;
using DungeonMaster.Core.Dice;

namespace DungeonMaster.Game.Characters
{
    public static class HitPoints
    {
        /// <summary>ХП = кость + (уровень-1) * среднее кости (вверх) + уровень * мод. Телосложения, минимум 1.</summary>
        public static int Compute(Die hitDie, int level, int constitutionModifier)
        {
            if (level < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Level must be at least 1.");
            }

            var hp = hitDie.Sides + (level - 1) * hitDie.AverageRoundedUp + level * constitutionModifier;
            return Math.Max(1, hp);
        }
    }
}
