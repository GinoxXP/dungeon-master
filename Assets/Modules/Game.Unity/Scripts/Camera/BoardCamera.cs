using DungeonMaster.Core.Hex;
using DungeonMaster.Game.Dungeon;
using DungeonMaster.Game.Unity.Map;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonMaster.Game.Unity.CameraControl
{
    /// <summary>
    /// Наклонённая камера над доской («настольная игра»): WASD/стрелки двигают её по столу,
    /// перетаскивание (<see cref="DragPan"/>) держит схваченную точку стола под указателем.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCamera : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Наклон камеры от горизонта, градусы (90 — строго сверху).")]
        private float pitch = 50f;

        [SerializeField]
        [Tooltip("Расстояние от камеры до точки фокуса на столе.")]
        private float distance = 15f;

        [SerializeField]
        [Tooltip("Скорость WASD, мировых единиц в секунду.")]
        private float keyboardSpeed = 9f;

        [SerializeField]
        [Tooltip("Насколько фокус может уйти за крайние клетки карты.")]
        private float boundsMargin = 3f;

        private Camera cachedCamera;

        public CameraRig Rig { get; private set; }

        public Camera Camera => cachedCamera != null ? cachedCamera : cachedCamera = GetComponent<Camera>();

        private void Awake()
        {
            EnsureRig();
            Apply();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            var move = Vector2.zero;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                move.y += 1f;
            }

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                move.y -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                move.x += 1f;
            }

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                move.x -= 1f;
            }

            if (move != Vector2.zero)
            {
                Rig.Pan(move.normalized * (keyboardSpeed * Time.unscaledDeltaTime));
            }
        }

        private void LateUpdate() => Apply();

        /// <summary>Ограничить фокус картой; <paramref name="recenter"/> — вернуть камеру на логово.</summary>
        public void FitTo(DungeonMap map, bool recenter)
        {
            EnsureRig();
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var cell in map.Cells)
            {
                var world = HexWorld.ToWorld(cell.Coord);
                min = Vector2.Min(min, new Vector2(world.x, world.z));
                max = Vector2.Max(max, new Vector2(world.x, world.z));
            }

            min -= Vector2.one * boundsMargin;
            max += Vector2.one * boundsMargin;
            Rig.SetBounds(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
            if (recenter)
            {
                var lair = HexWorld.ToWorld(map.LairCoord);
                Rig.Focus = new Vector2(lair.x, lair.z);
            }

            Apply();
        }

        /// <summary>Перетаскивание из экранной точки в экранную (пиксели, y вверх).</summary>
        public void DragPan(Vector2 fromScreen, Vector2 toScreen)
        {
            if (TryBoardPoint(fromScreen, out var from) && TryBoardPoint(toScreen, out var to))
            {
                var delta = from - to;
                Rig.Pan(new Vector2(delta.x, delta.z));
                Apply();
            }
        }

        /// <summary>Гекс под экранной точкой; null — луч не попал в стол.</summary>
        public HexCoord? PickHex(Vector2 screen)
        {
            return TryBoardPoint(screen, out var point) ? HexWorld.FromWorld(point) : (HexCoord?)null;
        }

        private bool TryBoardPoint(Vector2 screen, out Vector3 point)
        {
            return HexWorld.RaycastBoard(Camera.ScreenPointToRay(screen), out point);
        }

        private void EnsureRig()
        {
            Rig ??= new CameraRig(pitch, distance);
        }

        private void Apply()
        {
            transform.SetPositionAndRotation(Rig.Position, Rig.Rotation);
        }
    }
}
