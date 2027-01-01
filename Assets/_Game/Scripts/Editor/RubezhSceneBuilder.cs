using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rubezh.Editor
{
    /// <summary>Создаёт сцену прототипа, чтобы не собирать её вручную.</summary>
    public static class RubezhSceneBuilder
    {
        private const string ScenePath = "Assets/_Game/Scenes/Prototype.unity";

        [MenuItem("Rubezh/Создать сцену прототипа", false, 1)]
        public static void CreatePrototypeScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                if (!EditorUtility.DisplayDialog(
                        "Сцена уже существует",
                        "Открыть существующую сцену Prototype.unity?",
                        "Открыть",
                        "Отмена"))
                {
                    return;
                }

                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            EnsureFolders();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Rubezh Battle");
            root.AddComponent<Rubezh.Unity.BattleRunner>();
            Selection.activeGameObject = root;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Сцена прототипа создана: {ScenePath}");
        }

        [MenuItem("Rubezh/Открыть сцену прототипа", false, 2)]
        public static void OpenPrototypeScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                CreatePrototypeScene();
                return;
            }

            EditorSceneManager.OpenScene(ScenePath);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game"))
            {
                AssetDatabase.CreateFolder("Assets", "_Game");
            }

            if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets/_Game", "Scenes");
            }
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == path)
                {
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
