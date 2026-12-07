using System.Collections.Generic;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Dungeon;

namespace DungeonMaster.Game.Exploration
{
    /// <summary>
    /// Планирует путь отряда: на каждой клетке выбирает случайный выход, кроме того, откуда пришёл;
    /// в тупике разворачивается.
    /// </summary>
    public sealed class PartyNavigator
    {
        public const int DefaultMaxSteps = 500;

        private readonly IRandom random;
        private readonly int maxSteps;

        public PartyNavigator(IRandom random, int maxSteps = DefaultMaxSteps)
        {
            this.random = random;
            this.maxSteps = maxSteps;
        }

        /// <summary>Случайная клетка среди самых удалённых от логова.</summary>
        public HexCoord ChooseSpawn(DungeonMap map) => random.Pick(map.GetFarthestCells());

        public PartyRoute PlanRoute(DungeonMap map, HexCoord start)
        {
            var cells = new List<HexCoord> { start };
            var current = start;
            HexCoord? previous = null;
            var steps = 0;

            while (current != map.LairCoord && steps < maxSteps)
            {
                var options = new List<HexCoord>();
                foreach (var neighbor in map.GetConnectedNeighbors(current))
                {
                    if (!previous.HasValue || neighbor != previous.Value)
                    {
                        options.Add(neighbor);
                    }
                }

                HexCoord next;
                if (options.Count == 0)
                {
                    if (!previous.HasValue)
                    {
                        break;
                    }

                    next = previous.Value;
                }
                else
                {
                    next = options.Count == 1 ? options[0] : random.Pick(options);
                }

                cells.Add(next);
                previous = current;
                current = next;
                steps++;
            }

            return new PartyRoute(cells, current == map.LairCoord);
        }
    }
}
