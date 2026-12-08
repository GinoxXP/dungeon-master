using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Session;
using DungeonMaster.Game.Unity.CameraControl;
using DungeonMaster.Game.Unity.Map;
using DungeonMaster.Game.Unity.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity
{
    /// <summary>Точка входа сцены: создаёт игровую сессию, экран поверх UIDocument и связывает их с 3D-доской и камерой.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Пауза между шагами проигрывания хода, сек.")]
        private float stepDelay = 0.25f;

        [SerializeField]
        [Tooltip("Seed генератора случайных чисел; 0 — случайный.")]
        private int seed;

        [SerializeField]
        [Tooltip("3D-доска, на которой рисуется карта подземелья.")]
        private BoardView board;

        [SerializeField]
        [Tooltip("Наклонённая камера над доской.")]
        private BoardCamera boardCamera;

        private IPanel panel;

        public GameScreen Screen { get; private set; }

        public BoardView Board => board;

        public BoardCamera BoardCamera => boardCamera;

        private void OnEnable()
        {
            StartNewGame(true);
        }

        private void OnDisable()
        {
            DisposeScreen();
        }

        /// <summary>Рестарт: новая партия без панели правил.</summary>
        public void StartNewGame() => StartNewGame(false);

        private void StartNewGame(bool showRules)
        {
            DisposeScreen();
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null)
            {
                return;
            }

            panel = root.panel;
            var random = seed == 0 ? new SeededRandom() : new SeededRandom(seed);
            Screen = new GameScreen(root, new GameSession(random), stepDelay, showRules);
            Screen.RestartRequested += StartNewGame;

            if (board != null)
            {
                board.Bind(Screen.Map);
            }

            if (boardCamera != null)
            {
                boardCamera.FitTo(Screen.Session.Map, true);
                Screen.Session.StateChanged += FitCamera;
                Screen.MapInput.Pick = PickHex;
                Screen.MapInput.Dragged += OnMapDragged;
                if (board != null)
                {
                    Screen.Popups.Anchor = PawnAnchor;
                }
            }
        }

        /// <summary>
        /// Голова пешки на экране, в координатах панели UI Toolkit — откуда вылетают числа урона.
        /// <paramref name="heroId"/> — пешка героя, null — пешка игрока (босса).
        /// </summary>
        private Vector2? PawnAnchor(int? heroId)
        {
            var world = heroId.HasValue ? board.HeroHeadWorldPosition(heroId.Value) : board.BossHeadWorldPosition;
            var camera = boardCamera.Camera;
            if (!world.HasValue || camera == null || panel == null)
            {
                return null;
            }

            var screen = camera.WorldToScreenPoint(world.Value);
            if (screen.z <= 0f)
            {
                return null;
            }

            // ScreenToPanel ждёт экранную точку с y вниз.
            return RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, UnityEngine.Screen.height - screen.y));
        }

        private void FitCamera() => boardCamera.FitTo(Screen.Session.Map, false);

        private HexCoord? PickHex(Vector2 panelPosition) => boardCamera.PickHex(PanelToScreen(panelPosition));

        private void OnMapDragged(Vector2 from, Vector2 to) => boardCamera.DragPan(PanelToScreen(from), PanelToScreen(to));

        /// <summary>Точка панели UI Toolkit (y вниз) → экранные пиксели (y вверх), обратное <see cref="RuntimePanelUtils.ScreenToPanel"/>.</summary>
        private Vector2 PanelToScreen(Vector2 panelPosition)
        {
            if (panel == null)
            {
                return panelPosition;
            }

            const float probe = 100f;
            var origin = RuntimePanelUtils.ScreenToPanel(panel, Vector2.zero);
            var scale = (RuntimePanelUtils.ScreenToPanel(panel, new Vector2(probe, probe)) - origin) / probe;
            var screenYDown = new Vector2((panelPosition.x - origin.x) / scale.x, (panelPosition.y - origin.y) / scale.y);
            return new Vector2(screenYDown.x, UnityEngine.Screen.height - screenYDown.y);
        }

        private void DisposeScreen()
        {
            if (Screen == null)
            {
                return;
            }

            Screen.RestartRequested -= StartNewGame;
            Screen.Session.StateChanged -= FitCamera;
            Screen.MapInput.Dragged -= OnMapDragged;
            Screen.MapInput.Pick = null;
            Screen.Popups.Anchor = null;
            if (board != null)
            {
                board.Bind(null);
            }

            Screen.Dispose();
            Screen = null;
        }
    }
}
