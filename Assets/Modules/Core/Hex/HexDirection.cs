namespace DungeonMaster.Core.Hex
{
    /// <summary>Шесть направлений гекса (pointy-top, аксиальные координаты), по часовой стрелке начиная с востока.</summary>
    public enum HexDirection
    {
        East = 0,
        SouthEast = 1,
        SouthWest = 2,
        West = 3,
        NorthWest = 4,
        NorthEast = 5,
    }

    public static class HexDirectionExtensions
    {
        public const int Count = 6;

        public static HexDirection Opposite(this HexDirection direction)
        {
            return (HexDirection)(((int)direction + 3) % Count);
        }

        /// <summary>Поворот по часовой стрелке на <paramref name="steps"/> шагов по 60° (отрицательные — против часовой).</summary>
        public static HexDirection Rotate(this HexDirection direction, int steps)
        {
            var value = ((int)direction + steps) % Count;
            if (value < 0)
            {
                value += Count;
            }

            return (HexDirection)value;
        }
    }
}
