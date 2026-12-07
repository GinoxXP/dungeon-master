using System.Collections.Generic;
using System.Linq;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Dungeon;
using DungeonMaster.Game.Exploration;
using NUnit.Framework;

namespace DungeonMaster.Game.Tests.Exploration
{
    public class PartyNavigatorTests
    {
        private static readonly HexCoord P1 = new HexCoord(1, 0);
        private static readonly HexCoord P2 = new HexCoord(2, 0);
        private static readonly HexCoord Branch = new HexCoord(2, -1);
        private static readonly HexCoord P3 = new HexCoord(3, 0);
        private static readonly HexCoord P4 = new HexCoord(4, 0);

        private static readonly HexEdges WestEast = HexEdges.Of(HexDirection.West, HexDirection.East);

        private static DungeonMap BuildCorridor(int length)
        {
            var map = new DungeonMap();
            for (var i = 1; i <= length; i++)
            {
                var exits = i == length ? HexEdges.Of(HexDirection.West) : WestEast;
                Assert.That(map.PlacePassage(new HexCoord(i, 0), exits), Is.EqualTo(PlacementError.None));
            }

            return map;
        }

        /// <summary>Коридор до (4,0), на (2,0) ответвление в тупик (2,-1). Спавн - (4,0).</summary>
        private static DungeonMap BuildJunction()
        {
            var map = new DungeonMap();
            map.PlacePassage(P1, WestEast);
            map.PlacePassage(P2, HexEdges.Of(HexDirection.West, HexDirection.East, HexDirection.NorthWest));
            map.PlacePassage(Branch, HexEdges.Of(HexDirection.SouthEast));
            map.PlacePassage(P3, WestEast);
            map.PlacePassage(P4, HexEdges.Of(HexDirection.West));
            return map;
        }

        [Test]
        public void StraightCorridor_ReachesLair()
        {
            var map = BuildCorridor(3);

            var route = new PartyNavigator(new ScriptedRandom()).PlanRoute(map, new HexCoord(3, 0));

            Assert.That(route.Cells, Is.EqualTo(new[] { new HexCoord(3, 0), P2, P1, HexCoord.Zero }));
            Assert.That(route.ReachedLair, Is.True);
            Assert.That(route.StepCount, Is.EqualTo(3));
        }

        [Test]
        public void StartingAtLair_GivesTrivialRoute()
        {
            var route = new PartyNavigator(new ScriptedRandom()).PlanRoute(new DungeonMap(), HexCoord.Zero);

            Assert.That(route.Cells, Is.EqualTo(new[] { HexCoord.Zero }));
            Assert.That(route.ReachedLair, Is.True);
            Assert.That(route.StepCount, Is.EqualTo(0));
        }

        [Test]
        public void Junction_PicksRandomExitRoughlyEvenly()
        {
            var navigator = new PartyNavigator(new SeededRandom(42));
            var map = BuildJunction();
            const int runs = 2000;
            var branch = 0;
            for (var i = 0; i < runs; i++)
            {
                var route = navigator.PlanRoute(map, P4);
                Assert.That(route.Cells[3], Is.EqualTo(Branch).Or.EqualTo(P1));
                if (route.Cells[3] == Branch)
                {
                    branch++;
                }
            }

            // На перекрёстке (2,0) два выхода кроме входа (3,0): к логову и в тупик — по 50%.
            Assert.That((double)branch / runs, Is.InRange(0.45, 0.55));
        }

        [Test]
        public void Junction_EitherChoice_NeverReturnsTheWayItCame_UnlessDeadEnd()
        {
            var map = BuildJunction();
            var visitedBranch = false;
            foreach (var choice in new[] { 0, 1 })
            {
                var route = new PartyNavigator(new ScriptedRandom(new[] { choice })).PlanRoute(map, P4);

                Assert.That(route.ReachedLair, Is.True, $"choice {choice}");
                Assert.That(route.Cells[1], Is.EqualTo(P3));
                Assert.That(route.Cells[2], Is.EqualTo(P2));
                AssertNoBacktrackExceptDeadEnds(map, route);
                visitedBranch |= route.Cells.Contains(Branch);
            }

            Assert.That(visitedBranch, Is.True, "one of the choices must lead into the dead end");
        }

        [Test]
        public void DeadEnd_TurnsBackAndStillReachesLair()
        {
            var map = BuildJunction();
            var navigator = new PartyNavigator(new SeededRandom(1));
            for (var i = 0; i < 200; i++)
            {
                var route = navigator.PlanRoute(map, P4);
                Assert.That(route.ReachedLair, Is.True);
                var index = route.Cells.ToList().IndexOf(Branch);
                if (index >= 0)
                {
                    Assert.That(route.Cells[index + 1], Is.EqualTo(P2));
                }
            }
        }

        private static void AssertNoBacktrackExceptDeadEnds(DungeonMap map, PartyRoute route)
        {
            for (var i = 1; i < route.Cells.Count - 1; i++)
            {
                if (route.Cells[i + 1] == route.Cells[i - 1])
                {
                    Assert.That(map.GetConnectedNeighbors(route.Cells[i]).Count(), Is.EqualTo(1),
                        $"turned back at {route.Cells[i]} which is not a dead end");
                }
            }
        }

        [Test]
        public void MaxSteps_TruncatesRoute()
        {
            var map = BuildCorridor(5);

            var route = new PartyNavigator(new ScriptedRandom(), maxSteps: 2).PlanRoute(map, new HexCoord(5, 0));

            Assert.That(route.Cells, Has.Count.EqualTo(3));
            Assert.That(route.StepCount, Is.EqualTo(2));
            Assert.That(route.ReachedLair, Is.False);
        }

        [Test]
        public void DeadEndWithoutPrevious_StopsWithoutReachingLair()
        {
            var map = new DungeonMap();
            map.PlacePassage(P1, HexEdges.Of(HexDirection.West));
            // Клетка (3,0) не связана с логовом - нет соседей, шагать некуда.
            var route = new PartyNavigator(new ScriptedRandom()).PlanRoute(map, new HexCoord(3, 0));

            Assert.That(route.Cells, Is.EqualTo(new[] { new HexCoord(3, 0) }));
            Assert.That(route.ReachedLair, Is.False);
        }

        [Test]
        public void ChooseSpawn_ReturnsFarthestCell()
        {
            var map = BuildJunction();

            Assert.That(new PartyNavigator(new SeededRandom(1)).ChooseSpawn(map), Is.EqualTo(P4));
        }

        [Test]
        public void ChooseSpawn_PicksAmongTiedFarthestCells()
        {
            var map = new DungeonMap();
            map.PlacePassage(P1, HexEdges.Of(HexDirection.West));
            map.PlacePassage(new HexCoord(-1, 0), HexEdges.Of(HexDirection.East));

            var first = new PartyNavigator(new ScriptedRandom(new[] { 0 })).ChooseSpawn(map);
            var second = new PartyNavigator(new ScriptedRandom(new[] { 1 })).ChooseSpawn(map);

            Assert.That(new[] { first, second }, Is.EquivalentTo(new[] { P1, new HexCoord(-1, 0) }));
        }

        [Test]
        public void Routes_OnRandomMaps_AreAlwaysConnectedSteps()
        {
            for (var seed = 0; seed < 25; seed++)
            {
                var random = new SeededRandom(seed);
                var map = BuildRandomMap(random, 25);
                var navigator = new PartyNavigator(random);

                var start = navigator.ChooseSpawn(map);
                var route = navigator.PlanRoute(map, start);

                Assert.That(route.Cells[0], Is.EqualTo(start), $"seed {seed}");
                Assert.That(route.StepCount, Is.EqualTo(route.Cells.Count - 1), $"seed {seed}");
                for (var i = 1; i < route.Cells.Count; i++)
                {
                    var direction = route.Cells[i - 1].DirectionTo(route.Cells[i]);
                    Assert.That(direction.HasValue, Is.True, $"seed {seed}, step {i}: not adjacent");
                    Assert.That(map.IsConnected(route.Cells[i - 1], direction.Value), Is.True, $"seed {seed}, step {i}: not connected");
                }

                AssertNoBacktrackExceptDeadEnds(map, route);

                // Все клетки достижимы из логова, а лимит шагов велик - маршрут обязан дойти.
                Assert.That(route.ReachedLair, Is.True, $"seed {seed}");
                Assert.That(route.Cells[route.Cells.Count - 1], Is.EqualTo(map.LairCoord), $"seed {seed}");
            }
        }

        private static DungeonMap BuildRandomMap(IRandom random, int attempts)
        {
            var map = new DungeonMap();
            for (var i = 0; i < attempts; i++)
            {
                var exits = new HexEdges(random.Range(1, 63));
                var positions = new List<HexCoord>(map.GetValidPassagePositions(exits));
                if (positions.Count == 0)
                {
                    continue;
                }

                Assert.That(map.PlacePassage(random.Pick(positions), exits), Is.EqualTo(PlacementError.None));
            }

            return map;
        }
    }
}
