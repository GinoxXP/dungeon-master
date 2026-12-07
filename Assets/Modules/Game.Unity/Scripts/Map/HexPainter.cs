using System.Collections.Generic;
using DungeonMaster.Core.Hex;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>Общие процедуры отрисовки гексов через Painter2D.</summary>
    public static class HexPainter
    {
        public static void HexPath(Painter2D painter, Vector2 center, float size)
        {
            painter.BeginPath();
            painter.MoveTo(center + HexLayout.CornerOffset(size, 0));
            for (var i = 1; i < 6; i++)
            {
                painter.LineTo(center + HexLayout.CornerOffset(size, i));
            }

            painter.ClosePath();
        }

        public static void FillHex(Painter2D painter, Vector2 center, float size, Color color)
        {
            painter.fillColor = color;
            HexPath(painter, center, size);
            painter.Fill();
        }

        public static void StrokeHex(Painter2D painter, Vector2 center, float size, Color color, float width)
        {
            painter.strokeColor = color;
            painter.lineWidth = width;
            HexPath(painter, center, size);
            painter.Stroke();
        }

        /// <summary>Линии прохода от центра к серединам открытых краёв.</summary>
        public static void Passages(Painter2D painter, Vector2 center, float size, HexEdges exits, Color color, float width)
        {
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Round;
            foreach (var direction in exits.Directions())
            {
                painter.BeginPath();
                painter.MoveTo(center);
                painter.LineTo(center + HexLayout.EdgeOffset(size, direction));
                painter.Stroke();
            }

            Circle(painter, center, width / 2f, color);
        }

        public static void Circle(Painter2D painter, Vector2 center, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.ClosePath();
            painter.Fill();
        }

        /// <summary>Нижняя часть гекса, заполненная на долю <paramref name="fraction"/> (0..1) — для ХП-бара.</summary>
        public static void FillHexFromBottom(Painter2D painter, Vector2 center, float size, float fraction, Color color)
        {
            fraction = Mathf.Clamp01(fraction);
            if (fraction <= 0f)
            {
                return;
            }

            var top = center.y - size;
            var cutY = top + 2f * size * (1f - fraction);
            var polygon = new List<Vector2>();
            for (var i = 0; i < 6; i++)
            {
                polygon.Add(center + HexLayout.CornerOffset(size, i));
            }

            // Отсечение полуплоскостью y >= cutY (Сазерленд — Ходжмен).
            var clipped = new List<Vector2>();
            for (var i = 0; i < polygon.Count; i++)
            {
                var current = polygon[i];
                var next = polygon[(i + 1) % polygon.Count];
                var currentInside = current.y >= cutY;
                var nextInside = next.y >= cutY;
                if (currentInside)
                {
                    clipped.Add(current);
                }

                if (currentInside != nextInside)
                {
                    var t = (cutY - current.y) / (next.y - current.y);
                    clipped.Add(Vector2.Lerp(current, next, t));
                }
            }

            if (clipped.Count < 3)
            {
                return;
            }

            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(clipped[0]);
            for (var i = 1; i < clipped.Count; i++)
            {
                painter.LineTo(clipped[i]);
            }

            painter.ClosePath();
            painter.Fill();
        }
    }
}
