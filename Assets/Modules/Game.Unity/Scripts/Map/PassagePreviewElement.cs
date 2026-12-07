using DungeonMaster.Core.Hex;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>Миниатюра карточки прохода: гекс с открытыми краями.</summary>
    public sealed class PassagePreviewElement : VisualElement
    {
        private static readonly Color Fill = new Color(0.22f, 0.2f, 0.19f);
        private static readonly Color Outline = new Color(0.08f, 0.07f, 0.07f);
        private static readonly Color Passage = new Color(0.72f, 0.6f, 0.42f);

        private HexEdges exits;

        public PassagePreviewElement()
        {
            AddToClassList("passage-preview");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public HexEdges Exits
        {
            get => exits;
            set
            {
                exits = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            var size = Mathf.Min(rect.width / Mathf.Sqrt(3f), rect.height / 2f) * 0.95f;
            if (size <= 0f)
            {
                return;
            }

            var center = rect.center;
            var painter = context.painter2D;
            HexPainter.FillHex(painter, center, size, Fill);
            HexPainter.StrokeHex(painter, center, size, Outline, 2f);
            HexPainter.Passages(painter, center, size, exits, Passage, size * 0.32f);
        }
    }
}
