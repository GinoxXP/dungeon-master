using System.Linq;
using DungeonMaster.Core.Hex;
using NUnit.Framework;

namespace DungeonMaster.Core.Tests
{
    public class HexTests
    {
        [Test]
        public void Opposite_IsThreeStepsAway()
        {
            Assert.That(HexDirection.East.Opposite(), Is.EqualTo(HexDirection.West));
            Assert.That(HexDirection.NorthEast.Opposite(), Is.EqualTo(HexDirection.SouthWest));
        }

        [TestCase(HexDirection.East, 1, HexDirection.SouthEast)]
        [TestCase(HexDirection.NorthEast, 1, HexDirection.East)]
        [TestCase(HexDirection.East, -1, HexDirection.NorthEast)]
        [TestCase(HexDirection.West, 9, HexDirection.East)]
        public void Rotate_WrapsAround(HexDirection start, int steps, HexDirection expected)
        {
            Assert.That(start.Rotate(steps), Is.EqualTo(expected));
        }

        [Test]
        public void Neighbor_AndBack_ReturnsOrigin()
        {
            var origin = new HexCoord(2, -1);
            for (var i = 0; i < 6; i++)
            {
                var direction = (HexDirection)i;
                var neighbor = origin.Neighbor(direction);
                Assert.That(neighbor.Neighbor(direction.Opposite()), Is.EqualTo(origin));
                Assert.That(origin.DistanceTo(neighbor), Is.EqualTo(1));
                Assert.That(origin.DirectionTo(neighbor), Is.EqualTo(direction));
            }
        }

        [Test]
        public void DirectionTo_NonNeighbor_IsNull()
        {
            Assert.That(HexCoord.Zero.DirectionTo(new HexCoord(2, 0)), Is.Null);
        }

        [Test]
        public void Distance_IsCubeDistance()
        {
            Assert.That(HexCoord.Zero.DistanceTo(new HexCoord(3, -1)), Is.EqualTo(3));
            Assert.That(new HexCoord(-2, 2).DistanceTo(new HexCoord(1, -1)), Is.EqualTo(3));
        }

        [Test]
        public void Edges_RotateShiftsEveryEdge()
        {
            var edges = HexEdges.Of(HexDirection.East, HexDirection.West);
            var rotated = edges.Rotate(1);
            Assert.That(rotated, Is.EqualTo(HexEdges.Of(HexDirection.SouthEast, HexDirection.NorthWest)));
            Assert.That(edges.Rotate(6), Is.EqualTo(edges));
            Assert.That(edges.Rotate(-1), Is.EqualTo(HexEdges.Of(HexDirection.NorthEast, HexDirection.SouthWest)));
        }

        [Test]
        public void Edges_CountAndDirections()
        {
            var edges = HexEdges.Of(HexDirection.NorthWest, HexDirection.East, HexDirection.SouthWest);
            Assert.That(edges.Count, Is.EqualTo(3));
            Assert.That(edges.Directions().ToArray(),
                Is.EqualTo(new[] { HexDirection.East, HexDirection.SouthWest, HexDirection.NorthWest }));
            Assert.That(HexEdges.All.Count, Is.EqualTo(6));
            Assert.That(edges.Without(HexDirection.East).Has(HexDirection.East), Is.False);
        }

        [Test]
        public void Edges_InvalidMask_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new HexEdges(64));
        }
    }
}
