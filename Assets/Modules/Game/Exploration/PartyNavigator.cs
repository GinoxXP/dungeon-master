using System.Collections.Generic;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Dungeon;

namespace DungeonMaster.Game.Exploration
{
    /// <summary>Планирует путь отряда: идёт к ближайшему к логову соседу, на перекрёстках ошибается в половине случаев, в тупиках разворачивается.</summary>
    public sealed class PartyNavigator
    {
        public const double DefaultWrongTurnChance = 0.5;
        public const int DefaultMaxSteps = 500;

        private readonly IRandom random;
        private readonly double wrongTurnChance;
        private readonly int maxSteps;

        public PartyNavigator(IRandom random, double wrongTurnChance = DefaultWrongTurnChance, int maxSteps = DefaultMaxSteps)
        {
            this.random = random;
            this.wrongTurnChance = wrongTurnChance;
            this.maxSteps = maxSteps;
        }

        /// <summary>Случайная клетка среди самых удалённых от логова.</summary>
        public HexCoord ChooseSpawn(DungeonMap map) => random.Pick(map.GetFarthestCells());

        public PartyRoute PlanRoute(DungeonMap map, HexCoord start)
        {
            var distances = map.ComputeDistancesToLair();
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
                    var best = options[0];
                    for (var i = 1; i < options.Count; i++)
                    {
                        if (DistanceOf(distances, options[i]) < DistanceOf(distances, best))
                        {
                            best = options[i];
                        }
                    }

                    next = best;
                    if (options.Count >= 2 && random.Chance(wrongTurnChance))
                    {
                        var wrong = new List<HexCoord>(options);
                        wrong.Remove(best);
                        next = random.Pick(wrong);
                    }
                }

                cells.Add(next);
                previous = current;
                current = next;
                steps++;
            }

            return new PartyRoute(cells, current == map.LairCoord);
        }

        private static int DistanceOf(IReadOnlyDictionary<HexCoord, int> distances, HexCoord coord)
        {
            return distances.TryGetValue(coord, out var d) ? d : int.MaxValue;
        }
    }
}
