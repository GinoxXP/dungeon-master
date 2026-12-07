using DungeonMaster.Core.Hex;
using DungeonMaster.Game.Traps;

namespace DungeonMaster.Game.Dungeon
{
    /// <summary>Клетка подземелья: логово или проход с набором открытых краёв и опциональной ловушкой.</summary>
    public sealed class DungeonCell
    {
        internal DungeonCell(HexCoord coord, HexEdges exits, bool isLair)
        {
            Coord = coord;
            Exits = exits;
            IsLair = isLair;
        }

        public HexCoord Coord { get; }

        public HexEdges Exits { get; }

        public bool IsLair { get; }

        /// <summary>Ловушка в клетке; задаётся только через <see cref="DungeonMap"/>.</summary>
        public TrapType? Trap { get; internal set; }

        public bool HasTrap => Trap.HasValue;
    }
}
