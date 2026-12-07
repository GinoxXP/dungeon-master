using UnityEngine;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>
    /// Различает тап (клик) и перетаскивание: пока указатель не ушёл от точки нажатия дальше порога — это тап,
    /// после — перетаскивание, и отпускание клика уже не даёт.
    /// </summary>
    public sealed class PointerGesture
    {
        public const float DefaultThreshold = 8f;

        private Vector2 start;
        private Vector2 last;

        public PointerGesture(float threshold = DefaultThreshold)
        {
            Threshold = threshold;
        }

        public float Threshold { get; }

        public bool IsPressed { get; private set; }

        public bool IsDragging { get; private set; }

        public void Press(Vector2 position)
        {
            IsPressed = true;
            IsDragging = false;
            start = position;
            last = position;
        }

        /// <summary>Перемещение указателя. true — идёт перетаскивание; <paramref name="from"/> — предыдущая точка перетаскивания.</summary>
        public bool Move(Vector2 position, out Vector2 from)
        {
            from = last;
            if (!IsPressed)
            {
                return false;
            }

            if (!IsDragging && (position - start).sqrMagnitude >= Threshold * Threshold)
            {
                IsDragging = true;
                from = start;
            }

            if (IsDragging)
            {
                last = position;
            }

            return IsDragging;
        }

        /// <summary>Отпускание. true — это был тап (клик), false — перетаскивание или нажатия не было.</summary>
        public bool Release()
        {
            var tap = IsPressed && !IsDragging;
            Cancel();
            return tap;
        }

        public void Cancel()
        {
            IsPressed = false;
            IsDragging = false;
        }
    }
}
