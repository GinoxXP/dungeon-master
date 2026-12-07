using System;
using DungeonMaster.Core.Hex;
using UnityEngine;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>Перевод гекс-координат (pointy-top) в пиксели UI (ось Y вниз) и обратно.</summary>
    public readonly struct HexLayout
    {
        private static readonly float Sqrt3 = Mathf.Sqrt(3f);

        public HexLayout(float size, Vector2 origin)
        {
            Size = size;
            Origin = origin;
        }

        /// <summary>Радиус гекса (от центра до угла).</summary>
        public float Size { get; }

        /// <summary>Пиксельная позиция центра гекса (0,0).</summary>
        public Vector2 Origin { get; }

        public Vector2 ToPixel(HexCoord coord)
        {
            var x = Size * Sqrt3 * (coord.Q + coord.R / 2f);
            var y = Size * 1.5f * coord.R;
            return Origin + new Vector2(x, y);
        }

        public HexCoord FromPixel(Vector2 pixel)
        {
            var local = pixel - Origin;
            var q = (Sqrt3 / 3f * local.x - local.y / 3f) / Size;
            var r = 2f / 3f * local.y / Size;
            return Round(q, r);
        }

        /// <summary>Угол i (0..5) гекса; угол 0 — справа сверху от направления на восток.</summary>
        public Vector2 Corner(HexCoord coord, int index)
        {
            return CornerOffset(Size, index) + ToPixel(coord);
        }

        /// <summary>Середина края гекса в сторону <paramref name="direction"/>.</summary>
        public Vector2 EdgeMidpoint(HexCoord coord, HexDirection direction)
        {
            return ToPixel(coord) + EdgeOffset(Size, direction);
        }

        public static Vector2 CornerOffset(float size, int index)
        {
            var angle = Mathf.Deg2Rad * (60f * index - 30f);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size;
        }

        public static Vector2 EdgeOffset(float size, HexDirection direction)
        {
            var angle = Mathf.Deg2Rad * (60f * (int)direction);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (size * Sqrt3 / 2f);
        }

        private static HexCoord Round(float q, float r)
        {
            var s = -q - r;
            var rq = Mathf.Round(q);
            var rr = Mathf.Round(r);
            var rs = Mathf.Round(s);
            var dq = Math.Abs(rq - q);
            var dr = Math.Abs(rr - r);
            var ds = Math.Abs(rs - s);
            if (dq > dr && dq > ds)
            {
                rq = -rr - rs;
            }
            else if (dr > ds)
            {
                rr = -rq - rs;
            }

            return new HexCoord((int)rq, (int)rr);
        }
    }
}
