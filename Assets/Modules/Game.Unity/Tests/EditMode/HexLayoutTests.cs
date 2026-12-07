using DungeonMaster.Core.Hex;
using DungeonMaster.Game.Unity.Map;
using NUnit.Framework;
using UnityEngine;

namespace DungeonMaster.Game.Unity.Tests
{
    public class HexLayoutTests
    {
        private static readonly HexLayout Layout = new HexLayout(40f, new Vector2(500f, 300f));

        [Test]
        public void Origin_IsCenterOfZeroHex()
        {
            Assert.That(Layout.ToPixel(HexCoord.Zero), Is.EqualTo(new Vector2(500f, 300f)));
        }

        [Test]
        public void FromPixel_RoundTripsHexCenters()
        {
            for (var q = -4; q <= 4; q++)
            {
                for (var r = -4; r <= 4; r++)
                {
                    var coord = new HexCoord(q, r);
                    Assert.That(Layout.FromPixel(Layout.ToPixel(coord)), Is.EqualTo(coord));
                }
            }
        }

        [Test]
        public void FromPixel_PointNearCornerStaysInsideHex()
        {
            var coord = new HexCoord(2, -1);
            var center = Layout.ToPixel(coord);
            for (var i = 0; i < 6; i++)
            {
                var nearCorner = Vector2.Lerp(center, Layout.Corner(coord, i), 0.8f);
                Assert.That(Layout.FromPixel(nearCorner), Is.EqualTo(coord));
            }
        }

        [Test]
        public void EdgeMidpoints_OfNeighbors_Coincide()
        {
            var coord = new HexCoord(1, 1);
            for (var i = 0; i < 6; i++)
            {
                var direction = (HexDirection)i;
                var mine = Layout.EdgeMidpoint(coord, direction);
                var theirs = Layout.EdgeMidpoint(coord.Neighbor(direction), direction.Opposite());
                Assert.That(Vector2.Distance(mine, theirs), Is.LessThan(0.01f), direction.ToString());
            }
        }
    }
}
