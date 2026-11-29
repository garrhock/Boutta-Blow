using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Editor
{
    internal static class PressureHudSandboxMenu
    {
        private const string UiFolder = "Assets/_Game/UI";
        private const string ScenePath = "Assets/_Game/Scenes/Sandbox/Sandbox_UI.unity";

        [MenuItem("Tools/Boutta Blow/Open Pressure HUD Sandbox")]
        private static void OpenSandbox()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiFolder + "/PressureHud.uxml");
            if (tree == null)
            {
                Debug.LogError("Unity could not load PressureHud.uxml. Check the Console for import errors.");
                return;
            }

            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null
                ? EditorSceneManager.OpenScene(ScenePath)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            PressureHud hud = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                hud = root.GetComponentInChildren<PressureHud>(true);
                if (hud != null)
                    break;
            }

            if (hud == null)
                hud = new GameObject("Pressure HUD").AddComponent<PressureHud>();

            if (hud.GetComponent<PauseMenuPreview>() == null)
                hud.gameObject.AddComponent<PauseMenuPreview>();

            var document = hud.GetComponent<UIDocument>();
            if (document.panelSettings == null)
                document.panelSettings = LoadOrCreate<PanelSettings>("SandboxPressurePanel");
            if (document.visualTreeAsset == null)
                document.visualTreeAsset = tree;
            EditorUtility.SetDirty(document);

            var serializedHud = new SerializedObject(hud);
            var tuning = serializedHud.FindProperty("_tuning");
            if (tuning.objectReferenceValue == null)
            {
                tuning.objectReferenceValue = LoadOrCreate<PressureHudTuning>("SandboxPressureHudTuning");
                serializedHud.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("Could not save Sandbox_UI. The sandbox is still open.");
            }

            Selection.activeGameObject = hud.gameObject;
        }

        private static T LoadOrCreate<T>(string name) where T : ScriptableObject
        {
            var path = UiFolder + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
