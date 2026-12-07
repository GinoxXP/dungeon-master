using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.Tests
{
    public class GameSceneTests
    {
        private const string ScenePath = "Assets/Scenes/Game.unity";

        [Test]
        public void GameScene_IsFirstInBuildSettings()
        {
            Assert.That(EditorBuildSettings.scenes.Length, Is.GreaterThan(0));
            Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo(ScenePath));
            Assert.That(EditorBuildSettings.scenes[0].enabled, Is.True);
        }

        [Test]
        public void GameScene_HasConfiguredUiDocumentAndBootstrap()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                GameBootstrap bootstrap = null;
                foreach (var rootObject in scene.GetRootGameObjects())
                {
                    bootstrap = bootstrap != null ? bootstrap : rootObject.GetComponentInChildren<GameBootstrap>(true);
                }

                Assert.That(bootstrap, Is.Not.Null, "GameBootstrap missing");
                var document = bootstrap.GetComponent<UIDocument>();
                Assert.That(document.panelSettings, Is.Not.Null);
                Assert.That(document.panelSettings.themeStyleSheet, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(document.visualTreeAsset),
                    Is.EqualTo("Assets/Modules/Game.Unity/UI/GameScreen.uxml"));

                Assert.That(bootstrap.Board, Is.Not.Null, "GameBootstrap.board not assigned");
                Assert.That(bootstrap.Board.LitMaterial, Is.Not.Null, "BoardView lit material");
                Assert.That(bootstrap.Board.OverlayMaterial, Is.Not.Null, "BoardView overlay material");
                Assert.That(bootstrap.BoardCamera, Is.Not.Null, "GameBootstrap.boardCamera not assigned");
                var camera = bootstrap.BoardCamera.GetComponent<UnityEngine.Camera>();
                Assert.That(camera.orthographic, Is.False, "board camera must be perspective");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
