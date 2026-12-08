using UnityEngine;

namespace DungeonMaster.Game.Unity.Presentation
{
    /// <summary>Цвета героев: пешка на доске и карточка героя в HUD окрашены одинаково (по месту героя в отряде).</summary>
    public static class HeroColors
    {
        // Без жёлтого и красного: они заняты логовом и ловушками.
        private static readonly Color[] Palette =
        {
            new Color(0.22f, 0.5f, 0.95f),
            new Color(0.2f, 0.78f, 0.35f),
            new Color(0.92f, 0.32f, 0.68f),
            new Color(0.98f, 0.55f, 0.12f),
            new Color(0.2f, 0.85f, 0.9f),
            new Color(0.92f, 0.9f, 0.85f),
        };

        public static int Count => Palette.Length;

        public static Color ForSlot(int slot)
        {
            var index = slot % Palette.Length;
            return Palette[index < 0 ? index + Palette.Length : index];
        }
    }
}
