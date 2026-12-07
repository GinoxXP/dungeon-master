using System;

namespace DungeonMaster.Core.Hex
{
    /// <summary>Аксиальные координаты гекса (q, r). Третья кубическая координата s = -q - r.</summary>
    public readonly struct HexCoord : IEquatable<HexCoord>
    {
        private static readonly HexCoord[] Offsets =
        {
            new HexCoord(1, 0),  // East
            new HexCoord(0, 1),  // SouthEast
            new HexCoord(-1, 1), // SouthWest
            new HexCoord(-1, 0), // West
            new HexCoord(0, -1), // NorthWest
            new HexCoord(1, -1), // NorthEast
        };

        public static readonly HexCoord Zero = new HexCoord(0, 0);

        public HexCoord(int q, int r)
        {
            Q = q;
            R = r;
        }

        public int Q { get; }

        public int R { get; }

        public int S => -Q - R;

        public static HexCoord DirectionOffset(HexDirection direction)
        {
            return Offsets[(int)direction];
        }

        public HexCoord Neighbor(HexDirection direction)
        {
            return this + DirectionOffset(direction);
        }

        /// <summary>Направление к соседнему гексу или null, если гексы не соседние.</summary>
        public HexDirection? DirectionTo(HexCoord other)
        {
            var delta = other - this;
            for (var i = 0; i < Offsets.Length; i++)
            {
                if (Offsets[i] == delta)
                {
                    return (HexDirection)i;
                }
            }

            return null;
        }

        public int DistanceTo(HexCoord other)
        {
            var delta = other - this;
            return (Math.Abs(delta.Q) + Math.Abs(delta.R) + Math.Abs(delta.S)) / 2;
        }

        public static HexCoord operator +(HexCoord a, HexCoord b) => new HexCoord(a.Q + b.Q, a.R + b.R);

        public static HexCoord operator -(HexCoord a, HexCoord b) => new HexCoord(a.Q - b.Q, a.R - b.R);

        public static bool operator ==(HexCoord a, HexCoord b) => a.Equals(b);

        public static bool operator !=(HexCoord a, HexCoord b) => !a.Equals(b);

        public bool Equals(HexCoord other) => Q == other.Q && R == other.R;

        public override bool Equals(object obj) => obj is HexCoord other && Equals(other);

        public override int GetHashCode() => unchecked((Q * 397) ^ R);

        public override string ToString() => $"({Q}, {R})";
    }
}
