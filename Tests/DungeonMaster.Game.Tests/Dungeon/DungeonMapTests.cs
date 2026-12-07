using System.Linq;
using DungeonMaster.Core.Hex;
using DungeonMaster.Game.Dungeon;
using DungeonMaster.Game.Traps;
using NUnit.Framework;

namespace DungeonMaster.Game.Tests.Dungeon
{
    public class DungeonMapTests
    {
        private static readonly HexCoord P1 = new HexCoord(1, 0);
        private static readonly HexCoord P2 = new HexCoord(2, 0);
        private static readonly HexCoord Branch = new HexCoord(2, -1);
        private static readonly HexCoord P3 = new HexCoord(3, 0);
        private static readonly HexCoord P4 = new HexCoord(4, 0);

        /// <summary>Логово - (1,0) - (2,0) с ответвлением (2,-1) и продолжением (3,0) - (4,0).</summary>
        private static DungeonMap BuildBranching()
        {
            var map = new DungeonMap();
            Assert.That(map.PlacePassage(P1, HexEdges.Of(HexDirection.West, HexDirection.East)), Is.EqualTo(PlacementError.None));
            Assert.That(map.PlacePassage(P2, HexEdges.Of(HexDirection.West, HexDirection.East, HexDirection.NorthWest)), Is.EqualTo(PlacementError.None));
            Assert.That(map.PlacePassage(Branch, HexEdges.Of(HexDirection.SouthEast)), Is.EqualTo(PlacementError.None));
            Assert.That(map.PlacePassage(P3, HexEdges.Of(HexDirection.West, HexDirection.East)), Is.EqualTo(PlacementError.None));
            Assert.That(map.PlacePassage(P4, HexEdges.Of(HexDirection.West)), Is.EqualTo(PlacementError.None));
            return map;
        }

        [Test]
        public void NewMap_ContainsOnlyOpenLairAtOrigin()
        {
            var map = new DungeonMap();

            Assert.That(map.Count, Is.EqualTo(1));
            Assert.That(map.LairCoord, Is.EqualTo(HexCoord.Zero));
            Assert.That(map.Lair.IsLair, Is.True);
            Assert.That(map.Lair.Exits, Is.EqualTo(HexEdges.All));
            Assert.That(map.TryGetCell(HexCoord.Zero, out var cell), Is.True);
            Assert.That(cell, Is.SameAs(map.Lair));
            Assert.That(map.IsOccupied(HexCoord.Zero), Is.True);
        }

        [Test]
        public void CanPlacePassage_OnOccupiedCell_ReturnsOccupied()
        {
            var map = new DungeonMap();

            Assert.That(map.CanPlacePassage(HexCoord.Zero, HexEdges.All), Is.EqualTo(PlacementError.Occupied));
        }

        [Test]
        public void CanPlacePassage_WithoutExits_ReturnsNoExits()
        {
            var map = new DungeonMap();

            Assert.That(map.CanPlacePassage(P1, HexEdges.None), Is.EqualTo(PlacementError.NoExits));
        }

        [Test]
        public void CanPlacePassage_EdgeFacingAwayFromNeighbor_ReturnsNotConnected()
        {
            var map = new DungeonMap();

            Assert.That(map.CanPlacePassage(P1, HexEdges.Of(HexDirection.East)), Is.EqualTo(PlacementError.NotConnected));
        }

        [Test]
        public void CanPlacePassage_NeighborEdgeClosed_ReturnsNotConnected()
        {
            var map = new DungeonMap();
            map.PlacePassage(P1, HexEdges.Of(HexDirection.West));

            // (2,0) смотрит на запад в (1,0), но у (1,0) восточный край закрыт.
            Assert.That(map.CanPlacePassage(P2, HexEdges.Of(HexDirection.West)), Is.EqualTo(PlacementError.NotConnected));
        }

        [Test]
        public void CanPlacePassage_MatchingEdge_ReturnsNone()
        {
            var map = new DungeonMap();

            Assert.That(map.CanPlacePassage(P1, HexEdges.Of(HexDirection.West)), Is.EqualTo(PlacementError.None));
        }

        [Test]
        public void PlacePassage_Valid_AddsCell_AndInvalidDoesNot()
        {
            var map = new DungeonMap();

            Assert.That(map.PlacePassage(P1, HexEdges.Of(HexDirection.East)), Is.EqualTo(PlacementError.NotConnected));
            Assert.That(map.Count, Is.EqualTo(1));

            Assert.That(map.PlacePassage(P1, HexEdges.Of(HexDirection.West)), Is.EqualTo(PlacementError.None));
            Assert.That(map.Count, Is.EqualTo(2));
            Assert.That(map.TryGetCell(P1, out var cell), Is.True);
            Assert.That(cell.IsLair, Is.False);
            Assert.That(cell.Exits, Is.EqualTo(HexEdges.Of(HexDirection.West)));
            Assert.That(map.PlacePassage(P1, HexEdges.Of(HexDirection.West)), Is.EqualTo(PlacementError.Occupied));
        }

        [Test]
        public void IsConnected_RequiresBothEdges()
        {
            var map = new DungeonMap();
            map.PlacePassage(P1, HexEdges.Of(HexDirection.West));
            map.PlacePassage(new HexCoord(0, 1), HexEdges.Of(HexDirection.NorthEast));

            Assert.That(map.IsConnected(HexCoord.Zero, HexDirection.East), Is.True);
            Assert.That(map.IsConnected(P1, HexDirection.West), Is.True);
            // Лишь одна сторона открыта: у (1,0) восточный край открыт не был, сосед отсутствует.
            Assert.That(map.IsConnected(P1, HexDirection.East), Is.False);
            // Пустая клетка рядом с логовом.
            Assert.That(map.IsConnected(HexCoord.Zero, HexDirection.West), Is.False);
            // (0,1) открыт на NE (в (1,0)), но у (1,0) край SW закрыт.
            Assert.That(map.IsConnected(new HexCoord(0, 1), HexDirection.NorthEast), Is.False);
            // (0,1) <-> логово: SouthEast лежит от логова к (0,1), у (0,1) открыт NE, а не NW.
            Assert.That(map.IsConnected(HexCoord.Zero, HexDirection.SouthEast), Is.False);
        }

        [Test]
        public void GetConnectedNeighbors_AreOrderedByDirection()
        {
            var map = new DungeonMap();
            map.PlacePassage(new HexCoord(-1, 0), HexEdges.Of(HexDirection.East));
            map.PlacePassage(P1, HexEdges.Of(HexDirection.West));

            var neighbors = map.GetConnectedNeighbors(HexCoord.Zero);

            Assert.That(neighbors, Is.EqualTo(new[] { P1, new HexCoord(-1, 0) }));
        }

        [Test]
        public void Frontier_OfNewMap_IsSixLairNeighbors()
        {
            var map = new DungeonMap();

            var frontier = map.GetFrontier();

            Assert.That(frontier, Has.Count.EqualTo(6));
            Assert.That(frontier.Distinct().Count(), Is.EqualTo(6));
            Assert.That(frontier, Does.Not.Contain(HexCoord.Zero));
        }

        [Test]
        public void Frontier_FollowsOpenEdges_WithoutDuplicates()
        {
            var map = new DungeonMap();
            map.PlacePassage(P1, HexEdges.Of(HexDirection.West, HexDirection.East));

            var frontier = map.GetFrontier();

            Assert.That(frontier, Has.Count.EqualTo(6));
            Assert.That(frontier, Does.Contain(P2));
            Assert.That(frontier, Does.Not.Contain(P1));
        }

        [Test]
        public void GetValidPassagePositions_ReturnsOnlyPlaceableFrontier()
        {
            var map = new DungeonMap();

            var positions = map.GetValidPassagePositions(HexEdges.Of(HexDirection.East));

            Assert.That(positions, Is.EqualTo(new[] { new HexCoord(-1, 0) }));
        }

        [Test]
        public void PlaceTrap_UnknownCell_ReturnsCellNotFound()
        {
            var map = new DungeonMap();

            Assert.That(map.CanPlaceTrap(P1), Is.EqualTo(PlacementError.CellNotFound));
            Assert.That(map.PlaceTrap(P1, TrapType.CeilingNet), Is.EqualTo(PlacementError.CellNotFound));
        }

        [Test]
        public void PlaceTrap_OnLair_ReturnsIsLair()
        {
            var map = new DungeonMap();

            Assert.That(map.PlaceTrap(HexCoord.Zero, TrapType.CeilingNet), Is.EqualTo(PlacementError.IsLair));
            Assert.That(map.Lair.HasTrap, Is.False);
        }

        [Test]
        public void PlaceTrap_Twice_ReturnsTrapAlreadyPresent()
        {
            var map = new DungeonMap();
            map.PlacePassage(P1, HexEdges.Of(HexDirection.West));
            map.PlaceTrap(P1, TrapType.PitTrapdoor);

            Assert.That(map.CanPlaceTrap(P1), Is.EqualTo(PlacementError.TrapAlreadyPresent));
            Assert.That(map.PlaceTrap(P1, TrapType.GasCylinder), Is.EqualTo(PlacementError.TrapAlreadyPresent));
            map.TryGetCell(P1, out var cell);
            Assert.That(cell.Trap, Is.EqualTo(TrapType.PitTrapdoor));
        }

        [Test]
        public void PlaceTrap_OnPassage_Succeeds()
        {
            var map = new DungeonMap();
            map.PlacePassage(P1, HexEdges.Of(HexDirection.West));

            Assert.That(map.PlaceTrap(P1, TrapType.FloorRune), Is.EqualTo(PlacementError.None));

            map.TryGetCell(P1, out var cell);
            Assert.That(cell.HasTrap, Is.True);
            Assert.That(cell.Trap, Is.EqualTo(TrapType.FloorRune));
        }

        [Test]
        public void Distances_OnBranchingMap()
        {
            var distances = BuildBranching().ComputeDistancesToLair();

            Assert.That(distances[HexCoord.Zero], Is.EqualTo(0));
            Assert.That(distances[P1], Is.EqualTo(1));
            Assert.That(distances[P2], Is.EqualTo(2));
            Assert.That(distances[Branch], Is.EqualTo(3));
            Assert.That(distances[P3], Is.EqualTo(3));
            Assert.That(distances[P4], Is.EqualTo(4));
        }

        [Test]
        public void Distances_SkipUnreachableCells()
        {
            var map = new DungeonMap();
            map.PlacePassage(P1, HexEdges.Of(HexDirection.West));
            // Ответвление из логова не соединено взаимно: (2,0) открыт на W, а у (1,0) восток закрыт - разместить нельзя.
            Assert.That(map.PlacePassage(P2, HexEdges.Of(HexDirection.West)), Is.EqualTo(PlacementError.NotConnected));

            Assert.That(map.ComputeDistancesToLair().Count, Is.EqualTo(2));
        }

        [Test]
        public void FarthestCells_OnBranchingMap_IsSingleEnd()
        {
            Assert.That(BuildBranching().GetFarthestCells(), Is.EqualTo(new[] { P4 }));
        }

        [Test]
        public void FarthestCells_WithTie_ReturnsAllOfThem()
        {
            var map = new DungeonMap();
            map.PlacePassage(P1, HexEdges.Of(HexDirection.West));
            map.PlacePassage(new HexCoord(-1, 0), HexEdges.Of(HexDirection.East));

            Assert.That(map.GetFarthestCells(), Is.EquivalentTo(new[] { P1, new HexCoord(-1, 0) }));
        }

        [Test]
        public void FarthestCells_OfNewMap_IsLair()
        {
            Assert.That(new DungeonMap().GetFarthestCells(), Is.EqualTo(new[] { HexCoord.Zero }));
        }

        [Test]
        public void IsDeadEnd_DetectsOnlyNonLairCellsWithSingleConnection()
        {
            var map = BuildBranching();

            Assert.That(map.IsDeadEnd(Branch), Is.True);
            Assert.That(map.IsDeadEnd(P4), Is.True);
            Assert.That(map.IsDeadEnd(P1), Is.False);
            Assert.That(map.IsDeadEnd(P2), Is.False);
            Assert.That(map.IsDeadEnd(HexCoord.Zero), Is.False);
            Assert.That(map.IsDeadEnd(new HexCoord(9, 9)), Is.False);
        }
    }
}
