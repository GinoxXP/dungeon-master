using DungeonMaster.Core.Hex;
using DungeonMaster.Game.Unity.CameraControl;
using DungeonMaster.Game.Unity.Map;
using NUnit.Framework;
using UnityEngine;

namespace DungeonMaster.Game.Unity.Tests
{
    public class HexWorldTests
    {
        [Test]
        public void ToWorld_FromWorld_RoundTrip()
        {
            for (var q = -4; q <= 4; q++)
            {
                for (var r = -4; r <= 4; r++)
                {
                    var coord = new HexCoord(q, r);
                    Assert.That(HexWorld.FromWorld(HexWorld.ToWorld(coord)), Is.EqualTo(coord));
                    Assert.That(HexWorld.FromWorld(HexWorld.ToWorld(coord) + new Vector3(0.3f, 0f, -0.3f)), Is.EqualTo(coord));
                }
            }
        }

        [Test]
        public void ToWorld_LiesOnBoardPlane()
        {
            Assert.That(HexWorld.ToWorld(new HexCoord(2, -1)).y, Is.EqualTo(0f));
            Assert.That(HexWorld.ToWorld(HexCoord.Zero), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void RaycastBoard_HitsPlaneBelowCamera()
        {
            var hit = HexWorld.RaycastBoard(new Ray(new Vector3(1f, 5f, 2f), Vector3.down), out var point);
            Assert.That(hit, Is.True);
            Assert.That(Vector3.Distance(point, new Vector3(1f, 0f, 2f)), Is.LessThan(1e-4f));

            Assert.That(HexWorld.RaycastBoard(new Ray(new Vector3(0f, 5f, 0f), Vector3.up), out _), Is.False);
            Assert.That(HexWorld.RaycastBoard(new Ray(new Vector3(0f, 5f, 0f), Vector3.forward), out _), Is.False);
        }
    }

    public class PointerGestureTests
    {
        [Test]
        public void SmallMovement_IsTap()
        {
            var gesture = new PointerGesture(8f);
            gesture.Press(new Vector2(10f, 10f));
            Assert.That(gesture.Move(new Vector2(14f, 13f), out _), Is.False);
            Assert.That(gesture.Release(), Is.True);
        }

        [Test]
        public void LargeMovement_IsDragAndNotTap()
        {
            var gesture = new PointerGesture(8f);
            gesture.Press(new Vector2(10f, 10f));

            Assert.That(gesture.Move(new Vector2(30f, 10f), out var from), Is.True);
            Assert.That(from, Is.EqualTo(new Vector2(10f, 10f)));
            Assert.That(gesture.Move(new Vector2(35f, 12f), out from), Is.True);
            Assert.That(from, Is.EqualTo(new Vector2(30f, 10f)));
            // Возврат к точке нажатия не превращает перетаскивание обратно в тап.
            Assert.That(gesture.Move(new Vector2(10f, 10f), out _), Is.True);
            Assert.That(gesture.Release(), Is.False);
        }

        [Test]
        public void MoveWithoutPress_DoesNothing()
        {
            var gesture = new PointerGesture();
            Assert.That(gesture.Move(new Vector2(100f, 100f), out _), Is.False);
            Assert.That(gesture.Release(), Is.False);
        }
    }

    public class CameraRigTests
    {
        [Test]
        public void Pose_LooksAtFocusFromAbove()
        {
            var rig = new CameraRig(55f, 10f);
            rig.SetBounds(Rect.MinMaxRect(-10f, -10f, 10f, 10f));
            rig.Focus = new Vector2(2f, 3f);

            var forward = rig.Rotation * Vector3.forward;
            Assert.That(rig.Position.y, Is.GreaterThan(0f));
            Assert.That(Vector3.Distance(rig.Position, rig.FocusWorld), Is.EqualTo(10f).Within(1e-4f));
            Assert.That(Vector3.Distance(rig.Position + forward * 10f, new Vector3(2f, 0f, 3f)), Is.LessThan(1e-4f));
            // Камера наклонена: смотрит вперёд-вниз, а не строго вниз.
            Assert.That(Vector3.Angle(forward, Vector3.down), Is.EqualTo(35f).Within(1e-3f));
        }

        [Test]
        public void Pan_MovesFocusWithinBounds()
        {
            var rig = new CameraRig();
            rig.SetBounds(Rect.MinMaxRect(-5f, -5f, 5f, 5f));

            rig.Pan(new Vector2(2f, -1f));
            Assert.That(rig.Focus, Is.EqualTo(new Vector2(2f, -1f)));

            rig.Pan(new Vector2(100f, -100f));
            Assert.That(rig.Focus, Is.EqualTo(new Vector2(5f, -5f)));
        }

        [Test]
        public void SetBounds_ClampsCurrentFocus()
        {
            var rig = new CameraRig();
            rig.SetBounds(Rect.MinMaxRect(-20f, -20f, 20f, 20f));
            rig.Focus = new Vector2(15f, 15f);

            rig.SetBounds(Rect.MinMaxRect(-3f, -3f, 3f, 3f));

            Assert.That(rig.Focus, Is.EqualTo(new Vector2(3f, 3f)));
        }
    }
}
