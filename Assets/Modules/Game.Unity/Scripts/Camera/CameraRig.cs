using UnityEngine;

namespace DungeonMaster.Game.Unity.CameraControl
{
    /// <summary>
    /// Наклонённая камера над доской: смотрит на точку стола <see cref="Focus"/> под углом <see cref="Pitch"/>
    /// с расстояния <see cref="Distance"/>. Фокус двигается панорамированием и не выходит за границы карты.
    /// </summary>
    public sealed class CameraRig
    {
        private Vector2 focus;
        private Rect bounds = new Rect(0f, 0f, 0f, 0f);

        public CameraRig(float pitch = 55f, float distance = 14f)
        {
            Pitch = pitch;
            Distance = distance;
        }

        /// <summary>Наклон камеры от горизонта, градусы (90 — строго сверху).</summary>
        public float Pitch { get; set; }

        public float Distance { get; set; }

        /// <summary>Точка стола (x, z), на которую смотрит камера.</summary>
        public Vector2 Focus
        {
            get => focus;
            set => focus = Clamp(value);
        }

        /// <summary>Область (x, z), в которой может находиться фокус.</summary>
        public Rect Bounds => bounds;

        public Vector3 FocusWorld => new Vector3(focus.x, 0f, focus.y);

        public Quaternion Rotation => Quaternion.Euler(Pitch, 0f, 0f);

        public Vector3 Position => FocusWorld - Rotation * Vector3.forward * Distance;

        public void SetBounds(Rect value)
        {
            bounds = value;
            focus = Clamp(focus);
        }

        /// <summary>Сдвинуть фокус на (dx, dz) в мировых единицах.</summary>
        public void Pan(Vector2 delta)
        {
            Focus = focus + delta;
        }

        private Vector2 Clamp(Vector2 value)
        {
            return new Vector2(
                Mathf.Clamp(value.x, bounds.xMin, bounds.xMax),
                Mathf.Clamp(value.y, bounds.yMin, bounds.yMax));
        }
    }
}
