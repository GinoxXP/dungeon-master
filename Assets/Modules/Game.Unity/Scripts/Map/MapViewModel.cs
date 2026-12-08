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
        private readonly List<HeroPawn> pawns = new List<HeroPawn>();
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

        /// <summary>Пешки героев (во время проигрывания хода); вне проигрывания — пусто.</summary>
        public IReadOnlyList<HeroPawn> Pawns => pawns;

        /// <summary>Гекс, на котором стоят живые герои; null — отряда на карте нет или все погибли.</summary>
        public HexCoord? PartyPosition
        {
            get
            {
                foreach (var pawn in pawns)
                {
                    if (!pawn.IsDead)
                    {
                        return pawn.Coord;
                    }
                }

                return null;
            }
        }

        /// <summary>Длительность анимации шага пешек, сек (0 — без анимации). Отрисовка берёт её в момент шага.</summary>
        public float MoveDuration { get; set; }

        /// <summary>Поставить пешки отряда на гекс входа; слот пешки — индекс героя в <paramref name="heroIds"/>.</summary>
        public void SetPawns(IEnumerable<int> heroIds, HexCoord at)
        {
            pawns.Clear();
            var slot = 0;
            foreach (var id in heroIds)
            {
                pawns.Add(new HeroPawn(id, slot++, at));
            }

            Notify();
        }

        public void ClearPawns()
        {
            if (pawns.Count == 0)
            {
                return;
            }

            pawns.Clear();
            Notify();
        }

        /// <summary>Живые герои переходят на гекс; пешки погибших остаются лежать на месте.</summary>
        public void MovePawns(HexCoord to)
        {
            foreach (var pawn in pawns)
            {
                if (!pawn.IsDead)
                {
                    pawn.Coord = to;
                }
            }

            Notify();
        }

        public void KillPawn(int heroId)
        {
            foreach (var pawn in pawns)
            {
                if (pawn.HeroId == heroId && !pawn.IsDead)
                {
                    pawn.IsDead = true;
                    Notify();
                    return;
                }
            }
        }

        /// <summary>Босс (пешка игрока) получил урон: величина урона. Доска вздрагивает, HUD показывает число.</summary>
        public event Action<int> BossDamaged;

        /// <summary>Гекс пешки игрока (босса): он всегда стоит на логове. null — карты нет.</summary>
        public HexCoord? BossCoord => map?.LairCoord;

        /// <summary>Босс пал (конец игры): пешка игрока лежит на логове.</summary>
        public bool IsBossDead { get; private set; }

        /// <summary>Герой получил урон: id героя и величина урона — над его пешкой вылетает число.</summary>
        public event Action<int, int> HeroDamaged;

        public void DamageHero(int heroId, int damage)
        {
            if (damage > 0)
            {
                HeroDamaged?.Invoke(heroId, damage);
            }
        }

        public void DamageBoss(int damage)
        {
            if (damage > 0)
            {
                BossDamaged?.Invoke(damage);
            }
        }

        public void KillBoss()
        {
            if (!IsBossDead)
            {
                IsBossDead = true;
                Notify();
            }
        }

        public void ReviveBoss()
        {
            if (IsBossDead)
            {
                IsBossDead = false;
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
