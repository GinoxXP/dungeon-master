using System;

namespace DungeonMaster.Core.Stats
{
    public static class AbilityMath
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 20;

        /// <summary>Модификатор характеристики как в ДнД: floor((score - 10) / 2).</summary>
        public static int Modifier(int score)
        {
            return (int)Math.Floor((score - 10) / 2.0);
        }

        /// <summary>Бонус мастерства: 1–4 → +2, 5–8 → +3, 9–12 → +4, 13–16 → +5, 17–20 → +6.</summary>
        public static int ProficiencyBonus(int level)
        {
            if (level < MinLevel || level > MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Level must be between 1 and 20.");
            }

            return 2 + (level - 1) / 4;
        }
    }
}
