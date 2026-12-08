using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.UI
{
    /// <summary>Значок ускорения времени (⏩): два треугольника; у включённого ускорения — тёмный на золотой кнопке.</summary>
    public sealed class FastForwardIconElement : VisualElement
    {
        private static readonly Color IdleColor = new Color32(230, 222, 205, 255);
        private static readonly Color ActiveColor = new Color32(30, 20, 10, 255);

        private bool isActive;

        public FastForwardIconElement()
        {
            AddToClassList("fast-forward-icon");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>Ускорение включено — значок перекрашивается под активную кнопку.</summary>
        public bool IsActive
        {
            get => isActive;
            set
            {
                isActive = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            var height = Mathf.Min(rect.height, rect.width / 1.6f);
            if (height <= 0f)
            {
                return;
            }

            var width = height * 0.8f;
            var left = rect.center.x - width;
            var top = rect.center.y - height / 2f;
            var painter = context.painter2D;
            painter.fillColor = isActive ? ActiveColor : IdleColor;
            for (var i = 0; i < 2; i++)
            {
                var x = left + i * width;
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, top));
                painter.LineTo(new Vector2(x + width, top + height / 2f));
                painter.LineTo(new Vector2(x, top + height));
                painter.ClosePath();
                painter.Fill();
            }
        }
    }
}
