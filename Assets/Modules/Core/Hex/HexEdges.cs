using System;
using System.Collections.Generic;

namespace DungeonMaster.Core.Hex
{
    /// <summary>Набор открытых краёв гекса (битовая маска из 6 бит, бит i = <see cref="HexDirection"/> i).</summary>
    public readonly struct HexEdges : IEquatable<HexEdges>
    {
        private const int AllMask = (1 << HexDirectionExtensions.Count) - 1;

        public static readonly HexEdges None = new HexEdges(0);
        public static readonly HexEdges All = new HexEdges(AllMask);

        public HexEdges(int mask)
        {
            if (mask < 0 || mask > AllMask)
            {
                throw new ArgumentOutOfRangeException(nameof(mask), mask, "Mask must use only the lower 6 bits.");
            }

            Mask = mask;
        }

        public int Mask { get; }

        public int Count
        {
            get
            {
                var count = 0;
                for (var m = Mask; m != 0; m >>= 1)
                {
                    count += m & 1;
                }

                return count;
            }
        }

        public static HexEdges Of(params HexDirection[] directions)
        {
            var mask = 0;
            foreach (var direction in directions)
            {
                mask |= 1 << (int)direction;
            }

            return new HexEdges(mask);
        }

        public bool Has(HexDirection direction) => (Mask & (1 << (int)direction)) != 0;

        public HexEdges With(HexDirection direction) => new HexEdges(Mask | (1 << (int)direction));

        public HexEdges Without(HexDirection direction) => new HexEdges(Mask & ~(1 << (int)direction));

        /// <summary>Поворот всех краёв по часовой стрелке на <paramref name="steps"/> шагов по 60°.</summary>
        public HexEdges Rotate(int steps)
        {
            var result = 0;
            foreach (var direction in Directions())
            {
                result |= 1 << (int)direction.Rotate(steps);
            }

            return new HexEdges(result);
        }

        public IEnumerable<HexDirection> Directions()
        {
            for (var i = 0; i < HexDirectionExtensions.Count; i++)
            {
                if ((Mask & (1 << i)) != 0)
                {
                    yield return (HexDirection)i;
                }
            }
        }

        public static bool operator ==(HexEdges a, HexEdges b) => a.Equals(b);

        public static bool operator !=(HexEdges a, HexEdges b) => !a.Equals(b);

        public bool Equals(HexEdges other) => Mask == other.Mask;

        public override bool Equals(object obj) => obj is HexEdges other && Equals(other);

        public override int GetHashCode() => Mask;

        public override string ToString() => "[" + string.Join(", ", Directions()) + "]";
    }
}
