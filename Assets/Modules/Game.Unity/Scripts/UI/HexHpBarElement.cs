using DungeonMaster.Game.Unity.Map;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.UI
{
    /// <summary>ХП-бар игрока в виде гекса, заполняемого снизу.</summary>
    public sealed class HexHpBarElement : VisualElement
    {
        private static readonly Color Background = new Color(0.12f, 0.05f, 0.05f);
        private static readonly Color Fill = new Color(0.75f, 0.12f, 0.15f);
        private static readonly Color Outline = new Color(0.95f, 0.78f, 0.25f);

        private readonly Label label;
        private int current;
        private int max = 1;

        public HexHpBarElement()
        {
            name = "hp-bar";
            AddToClassList("hp-bar");
            generateVisualContent += Draw;
            label = new Label { name = "hp-bar-label", pickingMode = PickingMode.Ignore };
            label.AddToClassList("hp-bar__label");
            Add(label);
        }

        public int Current => current;

        public int Max => max;

        public string Text => label.text;

        public void SetValue(int currentHp, int maxHp)
        {
            max = Mathf.Max(1, maxHp);
            current = Mathf.Clamp(currentHp, 0, max);
            label.text = $"{current}/{max}";
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            var size = Mathf.Min(rect.width / Mathf.Sqrt(3f), rect.height / 2f) * 0.95f;
            if (size <= 0f)
            {
                return;
            }

            var painter = context.painter2D;
            HexPainter.FillHex(painter, rect.center, size, Background);
            HexPainter.FillHexFromBottom(painter, rect.center, size, (float)current / max, Fill);
            HexPainter.StrokeHex(painter, rect.center, size, Outline, 3f);
        }
    }
}
