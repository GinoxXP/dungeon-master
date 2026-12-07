using System.Collections.Generic;
using DungeonMaster.Core.Hex;

namespace DungeonMaster.Game.Exploration
{
    /// <summary>Спланированный маршрут отряда: от точки появления до логова (или до обрыва по лимиту шагов).</summary>
    public sealed class PartyRoute
    {
        public PartyRoute(IReadOnlyList<HexCoord> cells, bool reachedLair)
        {
            Cells = cells;
            ReachedLair = reachedLair;
        }

        public IReadOnlyList<HexCoord> Cells { get; }

        public bool ReachedLair { get; }

        public int StepCount => Cells.Count - 1;
    }
}
