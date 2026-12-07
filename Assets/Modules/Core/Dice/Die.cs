using System;
using DungeonMaster.Core.Random;

namespace DungeonMaster.Core.Dice
{
    /// <summary>Группа одинаковых костей NdS, например 3d4.</summary>
    public readonly struct Die : IEquatable<Die>
    {
        public Die(int count, int sides)
        {
            if (count <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "Dice count must be positive.");
            }

            if (sides <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sides), sides, "Dice sides must be positive.");
            }

            Count = count;
            Sides = sides;
        }

        public int Count { get; }

        public int Sides { get; }

        public int Min => Count;

        public int Max => Count * Sides;

        /// <summary>Среднее значение одной кости, округлённое вверх (d6 → 4, d10 → 6).</summary>
        public int AverageRoundedUp => Sides / 2 + 1;

        public int Roll(IRandom random)
        {
            var total = 0;
            for (var i = 0; i < Count; i++)
            {
                total += random.Range(1, Sides);
            }

            return total;
        }

        public static Die D(int sides) => new Die(1, sides);

        public bool Equals(Die other) => Count == other.Count && Sides == other.Sides;

        public override bool Equals(object obj) => obj is Die other && Equals(other);

        public override int GetHashCode() => unchecked((Count * 397) ^ Sides);

        public override string ToString() => $"{Count}d{Sides}";
    }
}
