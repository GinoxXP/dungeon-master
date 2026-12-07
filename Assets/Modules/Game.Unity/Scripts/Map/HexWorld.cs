using DungeonMaster.Core.Hex;
using UnityEngine;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>
    /// Гекс-координаты ↔ мировые координаты 3D-доски. Доска лежит в плоскости XZ (y = 0),
    /// «верх» экранной раскладки <see cref="HexLayout"/> (−y) смотрит в +Z.
    /// </summary>
    public static class HexWorld
    {
        /// <summary>Радиус гекса в мировых единицах.</summary>
        public const float Size = 1f;

        private static readonly HexLayout Layout = new HexLayout(Size, Vector2.zero);

        public static Vector3 ToWorld(HexCoord coord, float height = 0f)
        {
            return ToWorld(Layout.ToPixel(coord), height);
        }

        /// <summary>Точка раскладки (пиксели при Size = 1) → мир.</summary>
        public static Vector3 ToWorld(Vector2 layoutPoint, float height = 0f)
        {
            return new Vector3(layoutPoint.x, height, -layoutPoint.y);
        }

        public static Vector2 ToLayout(Vector3 world) => new Vector2(world.x, -world.z);

        public static HexCoord FromWorld(Vector3 world) => Layout.FromPixel(ToLayout(world));

        /// <summary>Смещение от центра гекса к середине края в мире.</summary>
        public static Vector3 EdgeOffset(HexDirection direction, float size = Size)
        {
            return ToWorld(HexLayout.EdgeOffset(size, direction));
        }

        /// <summary>Смещение от центра гекса к углу i в мире.</summary>
        public static Vector3 CornerOffset(int index, float size = Size)
        {
            return ToWorld(HexLayout.CornerOffset(size, index));
        }

        /// <summary>Пересечение луча с плоскостью доски (y = 0); false — луч параллелен доске или направлен от неё.</summary>
        public static bool RaycastBoard(Ray ray, out Vector3 point)
        {
            point = default;
            if (Mathf.Abs(ray.direction.y) < 1e-5f)
            {
                return false;
            }

            var t = -ray.origin.y / ray.direction.y;
            if (t < 0f)
            {
                return false;
            }

            point = ray.origin + ray.direction * t;
            return true;
        }
    }
}
