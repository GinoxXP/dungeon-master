using System;
using System.Collections.Generic;
using DungeonMaster.Core.Hex;
using DungeonMaster.Game.Dungeon;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>
    /// Состояние отображения карты (что подсвечено, где отряд, какие ловушки показывать) и события ввода по карте.
    /// Не зависит от способа отрисовки: 3D-доска (<see cref="BoardView"/>) подписывается на <see cref="Changed"/>.
    /// </summary>
    public sealed class MapViewModel
    {
        private readonly HashSet<HexCoord> highlights = new HashSet<HexCoord>();
        private readonly HashSet<HexCoord> spawnCandidates = new HashSet<HexCoord>();
        private DungeonMap map;
        private HexCoord? partyPosition;
        private HexCoord? hover;
        private HexEdges? ghostExits;
        private HashSet<HexCoord> replayTraps;

        /// <summary>Что-то из отображаемого состояния изменилось — карту нужно перерисовать.</summary>
        public event Action Changed;

        /// <summary>Клик по гексу: координата и кнопка мыши (0 — левая, 1 — правая).</summary>
        public event Action<HexCoord, int> HexClicked;

        /// <summary>Колесо мыши над картой: поворот на <c>steps</c> шагов (+1 — по часовой стрелке).</summary>
        public event Action<int> RotateRequested;

        public DungeonMap Map
        {
            get => map;
            set
            {
                map = value;
                Notify();
            }
        }

        public IReadOnlyCollection<HexCoord> Highlights => highlights;

        /// <summary>Гексы, с которых отряд может начать вторжение (самые дальние от логова).</summary>
        public IReadOnlyCollection<HexCoord> SpawnCandidates => spawnCandidates;

        public HexCoord? PartyPosition
        {
            get => partyPosition;
            set
            {
                if (partyPosition == value)
                {
                    return;
                }

                partyPosition = value;
                Notify();
            }
        }

        /// <summary>Края карточки прохода, которую игрок собирается положить (рисуется под курсором).</summary>
        public HexEdges? GhostExits
        {
            get => ghostExits;
            set
            {
                if (ghostExits == value)
                {
                    return;
                }

                ghostExits = value;
                Notify();
            }
        }

        /// <summary>Гекс под курсором; null — курсор не над картой.</summary>
        public HexCoord? Hover
        {
            get => hover;
            set
            {
                if (hover == value)
                {
                    return;
                }

                hover = value;
                Notify();
            }
        }

        /// <summary>
        /// Ловушки, показываемые во время проигрывания хода вместо состояния карты
        /// (в режиме одноразовых ловушек логика уже убрала разряженные, а визуализация убирает их по событию). null — показывать карту.
        /// </summary>
        public IReadOnlyCollection<HexCoord> ReplayTraps => replayTraps;

        public void SetReplayTraps(IEnumerable<HexCoord> coords)
        {
            replayTraps = coords == null ? null : new HashSet<HexCoord>(coords);
            Notify();
        }

        public void RemoveReplayTrap(HexCoord coord)
        {
            if (replayTraps != null && replayTraps.Remove(coord))
            {
                Notify();
            }
        }

        public void SetHighlights(IEnumerable<HexCoord> coords) => Fill(highlights, coords);

        public void SetSpawnCandidates(IEnumerable<HexCoord> coords) => Fill(spawnCandidates, coords);

        /// <summary>Показывается ли на гексе ловушка (с учётом режима проигрывания).</summary>
        public bool ShowsTrap(DungeonCell cell) => replayTraps != null ? replayTraps.Contains(cell.Coord) : cell.HasTrap;

        /// <summary>Программный клик (для тестов и ввода с доски).</summary>
        public void SimulateClick(HexCoord coord, int button = 0)
        {
            HexClicked?.Invoke(coord, button);
        }

        /// <summary>Программная прокрутка колеса: delta.y &gt; 0 — вниз.</summary>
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

        /// <summary>Сообщить отрисовке, что изменилась сама карта (например, положили проход).</summary>
        public void Notify() => Changed?.Invoke();

        private void Fill(HashSet<HexCoord> set, IEnumerable<HexCoord> coords)
        {
            set.Clear();
            if (coords != null)
            {
                foreach (var coord in coords)
                {
                    set.Add(coord);
                }
            }

            Notify();
        }
    }
}
