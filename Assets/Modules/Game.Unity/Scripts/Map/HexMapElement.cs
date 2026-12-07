using System;
using System.Collections.Generic;
using DungeonMaster.Core.Hex;
using DungeonMaster.Game.Dungeon;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>Отрисовка карты подземелья и обработка кликов по гексам.</summary>
    public sealed class HexMapElement : VisualElement
    {
        public const float DefaultHexSize = 44f;

        private static readonly Color FrontierColor = new Color(1f, 1f, 1f, 0.02f);
        private static readonly Color FrontierOutline = new Color(1f, 1f, 1f, 0.1f);
        private static readonly Color CellColor = new Color(0.36f, 0.33f, 0.31f);
        private static readonly Color CellOutline = new Color(0.08f, 0.07f, 0.07f);
        private static readonly Color PassageColor = new Color(0.72f, 0.6f, 0.42f);
        private static readonly Color LairColor = new Color(0.42f, 0.2f, 0.55f);
        private static readonly Color LairCore = new Color(0.95f, 0.78f, 0.25f);
        private static readonly Color TrapColor = new Color(0.85f, 0.2f, 0.18f);
        private static readonly Color HighlightColor = new Color(0.3f, 0.85f, 0.4f, 0.3f);
        private static readonly Color HoverColor = new Color(0.3f, 0.85f, 0.4f, 0.6f);
        private static readonly Color GhostColor = new Color(0.72f, 0.6f, 0.42f, 0.55f);
        private static readonly Color PartyColor = new Color(0.98f, 0.9f, 0.3f);
        private static readonly Color PartyOutline = new Color(0.25f, 0.18f, 0.05f);

        private readonly HashSet<HexCoord> highlights = new HashSet<HexCoord>();
        private DungeonMap map;
        private HexCoord? partyPosition;
        private HexCoord? hover;
        private HexEdges? ghostExits;
        private HashSet<HexCoord> replayTraps;

        public HexMapElement()
        {
            name = "hex-map";
            AddToClassList("hex-map");
            pickingMode = PickingMode.Position;
            generateVisualContent += Draw;
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerLeaveEvent>(_ => SetHover(null));
            RegisterCallback<WheelEvent>(OnWheel);
        }

        /// <summary>Клик по гексу: координата и кнопка мыши (0 — левая, 1 — правая).</summary>
        public event Action<HexCoord, int> HexClicked;

        /// <summary>Колесо мыши над картой: поворот на <c>steps</c> шагов (+1 — по часовой стрелке).</summary>
        public event Action<int> RotateRequested;

        public float HexSize { get; set; } = DefaultHexSize;

        public DungeonMap Map
        {
            get => map;
            set
            {
                map = value;
                MarkDirtyRepaint();
            }
        }

        public IReadOnlyCollection<HexCoord> Highlights => highlights;

        public HexCoord? PartyPosition
        {
            get => partyPosition;
            set
            {
                partyPosition = value;
                MarkDirtyRepaint();
            }
        }

        /// <summary>Края карточки прохода, которую игрок собирается положить (рисуется под курсором).</summary>
        public HexEdges? GhostExits
        {
            get => ghostExits;
            set
            {
                ghostExits = value;
                MarkDirtyRepaint();
            }
        }

        public HexLayout Layout => new HexLayout(HexSize, contentRect.center);

        /// <summary>
        /// Ловушки, показываемые во время проигрывания хода вместо состояния карты
        /// (в режиме одноразовых ловушек логика уже убрала разряженные, а визуализация убирает их по событию). null — показывать карту.
        /// </summary>
        public IReadOnlyCollection<HexCoord> ReplayTraps => replayTraps;

        public void SetReplayTraps(IEnumerable<HexCoord> coords)
        {
            replayTraps = coords == null ? null : new HashSet<HexCoord>(coords);
            MarkDirtyRepaint();
        }

        public void RemoveReplayTrap(HexCoord coord)
        {
            if (replayTraps != null && replayTraps.Remove(coord))
            {
                MarkDirtyRepaint();
            }
        }

        public void SetHighlights(IEnumerable<HexCoord> coords)
        {
            highlights.Clear();
            if (coords != null)
            {
                foreach (var coord in coords)
                {
                    highlights.Add(coord);
                }
            }

            MarkDirtyRepaint();
        }

        /// <summary>Программный клик (для тестов и альтернативного ввода).</summary>
        public void SimulateClick(HexCoord coord, int button = 0)
        {
            HexClicked?.Invoke(coord, button);
        }

        /// <summary>Программная прокрутка колеса (для тестов): delta.y &gt; 0 — вниз.</summary>
        public void SimulateWheel(float deltaY)
        {
            var steps = WheelSteps(deltaY);
            if (steps != 0)
            {
                RotateRequested?.Invoke(steps);
            }
        }

        /// <summary>Прокрутка вниз — по часовой стрелке (+1), вверх — против (−1).</summary>
        public static int WheelSteps(float deltaY)
        {
            return deltaY > 0f ? 1 : deltaY < 0f ? -1 : 0;
        }

        private void OnWheel(WheelEvent evt)
        {
            SimulateWheel(evt.delta.y);
            evt.StopPropagation();
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            HexClicked?.Invoke(Layout.FromPixel(evt.localPosition), evt.button);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            SetHover(Layout.FromPixel(evt.localPosition));
        }

        private void SetHover(HexCoord? coord)
        {
            if (hover == coord)
            {
                return;
            }

            hover = coord;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (map == null)
            {
                return;
            }

            var painter = context.painter2D;
            var layout = Layout;
            var cellSize = HexSize - 1.5f;

            foreach (var coord in map.GetFrontier())
            {
                var center = layout.ToPixel(coord);
                HexPainter.FillHex(painter, center, cellSize, FrontierColor);
                HexPainter.StrokeHex(painter, center, cellSize, FrontierOutline, 1f);
            }

            foreach (var coord in highlights)
            {
                HexPainter.FillHex(painter, layout.ToPixel(coord), cellSize, HighlightColor);
            }

            foreach (var cell in map.Cells)
            {
                var center = layout.ToPixel(cell.Coord);
                HexPainter.FillHex(painter, center, cellSize, cell.IsLair ? LairColor : CellColor);
                HexPainter.StrokeHex(painter, center, cellSize, CellOutline, 2f);
                HexPainter.Passages(painter, center, cellSize, cell.Exits, PassageColor, HexSize * 0.32f);
                if (cell.IsLair)
                {
                    HexPainter.Circle(painter, center, HexSize * 0.3f, LairCore);
                }

                if (replayTraps != null ? replayTraps.Contains(cell.Coord) : cell.HasTrap)
                {
                    HexPainter.Circle(painter, center, HexSize * 0.24f, TrapColor);
                }
            }

            if (hover.HasValue && highlights.Contains(hover.Value))
            {
                var center = layout.ToPixel(hover.Value);
                HexPainter.FillHex(painter, center, cellSize, HoverColor);
                if (ghostExits.HasValue)
                {
                    HexPainter.Passages(painter, center, cellSize, ghostExits.Value, GhostColor, HexSize * 0.32f);
                }
            }

            if (partyPosition.HasValue)
            {
                var center = layout.ToPixel(partyPosition.Value);
                HexPainter.Circle(painter, center, HexSize * 0.36f, PartyOutline);
                HexPainter.Circle(painter, center, HexSize * 0.3f, PartyColor);
            }
        }
    }
}
