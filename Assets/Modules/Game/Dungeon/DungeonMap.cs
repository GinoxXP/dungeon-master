using System.Collections.Generic;
using DungeonMaster.Core.Hex;
using DungeonMaster.Game.Traps;

namespace DungeonMaster.Game.Dungeon
{
    /// <summary>Карта подземелья: логово в (0,0) и размещённые проходы.</summary>
    public sealed class DungeonMap
    {
        private readonly Dictionary<HexCoord, DungeonCell> cells = new Dictionary<HexCoord, DungeonCell>();

        public DungeonMap()
        {
            LairCoord = HexCoord.Zero;
            Lair = new DungeonCell(LairCoord, HexEdges.All, true);
            cells[LairCoord] = Lair;
        }

        public HexCoord LairCoord { get; }

        public DungeonCell Lair { get; }

        public IReadOnlyCollection<DungeonCell> Cells => cells.Values;

        public int Count => cells.Count;

        public bool TryGetCell(HexCoord coord, out DungeonCell cell) => cells.TryGetValue(coord, out cell);

        public bool IsOccupied(HexCoord coord) => cells.ContainsKey(coord);

        /// <summary>Взаимная связь: обе клетки существуют и обращённые друг к другу края открыты.</summary>
        public bool IsConnected(HexCoord from, HexDirection direction)
        {
            return cells.TryGetValue(from, out var a)
                && cells.TryGetValue(from.Neighbor(direction), out var b)
                && a.Exits.Has(direction)
                && b.Exits.Has(direction.Opposite());
        }

        public IReadOnlyList<HexCoord> GetConnectedNeighbors(HexCoord coord)
        {
            var result = new List<HexCoord>();
            for (var i = 0; i < HexDirectionExtensions.Count; i++)
            {
                var direction = (HexDirection)i;
                if (IsConnected(coord, direction))
                {
                    result.Add(coord.Neighbor(direction));
                }
            }

            return result;
        }

        public PlacementError CanPlacePassage(HexCoord coord, HexEdges exits)
        {
            if (cells.ContainsKey(coord))
            {
                return PlacementError.Occupied;
            }

            if (exits.Count == 0)
            {
                return PlacementError.NoExits;
            }

            foreach (var direction in exits.Directions())
            {
                if (cells.TryGetValue(coord.Neighbor(direction), out var neighbor) && neighbor.Exits.Has(direction.Opposite()))
                {
                    return PlacementError.None;
                }
            }

            return PlacementError.NotConnected;
        }

        public PlacementError PlacePassage(HexCoord coord, HexEdges exits)
        {
            var error = CanPlacePassage(coord, exits);
            if (error == PlacementError.None)
            {
                cells[coord] = new DungeonCell(coord, exits, false);
            }

            return error;
        }

        public PlacementError CanPlaceTrap(HexCoord coord)
        {
            if (!cells.TryGetValue(coord, out var cell))
            {
                return PlacementError.CellNotFound;
            }

            if (cell.IsLair)
            {
                return PlacementError.IsLair;
            }

            return cell.HasTrap ? PlacementError.TrapAlreadyPresent : PlacementError.None;
        }

        public PlacementError PlaceTrap(HexCoord coord, TrapType trap)
        {
            var error = CanPlaceTrap(coord);
            if (error == PlacementError.None)
            {
                cells[coord].Trap = trap;
            }

            return error;
        }

        /// <summary>Убирает ловушку с клетки (например, разряженную). Возвращает false, если ловушки не было.</summary>
        public bool RemoveTrap(HexCoord coord)
        {
            if (!cells.TryGetValue(coord, out var cell) || !cell.HasTrap)
            {
                return false;
            }

            cell.Trap = null;
            return true;
        }

        /// <summary>Пустые клетки, соседние с открытым краем любой существующей клетки.</summary>
        public IReadOnlyList<HexCoord> GetFrontier()
        {
            var seen = new HashSet<HexCoord>();
            var result = new List<HexCoord>();
            foreach (var cell in cells.Values)
            {
                foreach (var direction in cell.Exits.Directions())
                {
                    var target = cell.Coord.Neighbor(direction);
                    if (!cells.ContainsKey(target) && seen.Add(target))
                    {
                        result.Add(target);
                    }
                }
            }

            return result;
        }

        public IReadOnlyList<HexCoord> GetValidPassagePositions(HexEdges exits)
        {
            var result = new List<HexCoord>();
            foreach (var coord in GetFrontier())
            {
                if (CanPlacePassage(coord, exits) == PlacementError.None)
                {
                    result.Add(coord);
                }
            }

            return result;
        }

        /// <summary>BFS по взаимным связям от логова (логово = 0). Недостижимые клетки не включаются.</summary>
        public IReadOnlyDictionary<HexCoord, int> ComputeDistancesToLair()
        {
            var distances = new Dictionary<HexCoord, int> { [LairCoord] = 0 };
            var queue = new Queue<HexCoord>();
            queue.Enqueue(LairCoord);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var next in GetConnectedNeighbors(current))
                {
                    if (!distances.ContainsKey(next))
                    {
                        distances[next] = distances[current] + 1;
                        queue.Enqueue(next);
                    }
                }
            }

            return distances;
        }

        public IReadOnlyList<HexCoord> GetFarthestCells()
        {
            var distances = ComputeDistancesToLair();
            var max = 0;
            foreach (var pair in distances)
            {
                if (pair.Value > max)
                {
                    max = pair.Value;
                }
            }

            var result = new List<HexCoord>();
            foreach (var cell in cells.Values)
            {
                if (distances.TryGetValue(cell.Coord, out var d) && d == max)
                {
                    result.Add(cell.Coord);
                }
            }

            return result;
        }

        public bool IsDeadEnd(HexCoord coord)
        {
            return cells.TryGetValue(coord, out var cell) && !cell.IsLair && GetConnectedNeighbors(coord).Count == 1;
        }
    }
}
