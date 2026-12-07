using DungeonMaster.Core.Random;
using DungeonMaster.Game.Session;
using DungeonMaster.Game.Unity.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity
{
    /// <summary>Точка входа сцены: создаёт игровую сессию и экран поверх UIDocument.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Пауза между шагами проигрывания хода, сек.")]
        private float stepDelay = 0.25f;

        [SerializeField]
        [Tooltip("Seed генератора случайных чисел; 0 — случайный.")]
        private int seed;

        public GameScreen Screen { get; private set; }

        private void OnEnable()
        {
            StartNewGame();
        }

        private void OnDisable()
        {
            DisposeScreen();
        }

        public void StartNewGame()
        {
            DisposeScreen();
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null)
            {
                return;
            }

            var random = seed == 0 ? new SeededRandom() : new SeededRandom(seed);
            Screen = new GameScreen(root, new GameSession(random), stepDelay);
            Screen.RestartRequested += StartNewGame;
        }

        private void DisposeScreen()
        {
            if (Screen == null)
            {
                return;
            }

            Screen.RestartRequested -= StartNewGame;
            Screen.Dispose();
            Screen = null;
        }
    }
}
