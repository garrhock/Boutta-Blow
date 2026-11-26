using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Game.UI.Editor
{
    internal static class MainMenuSetup
    {
        private const string UiFolder = "Assets/_Game/UI/";
        private const string TitleScene = UiFolder + "MainMenu.unity";
        private const string GameplayHud = UiFolder + "GameplayHud.prefab";
        private const string GameplayScene = "Assets/_Game/Scenes/Sandbox/Sandbox_Movement.unity";
        private const string UiSandbox = "Assets/_Game/Scenes/Sandbox/Sandbox_UI.unity";
        private const string SetupRequest = "Library/BouttaBlowMainMenuSetup.pending";
        private const string EventFolder = "Assets/_Game/Core/EventAssets";

        [InitializeOnLoadMethod]
        private static void ScheduleRequestedSetup()
        {
            if (!File.Exists(SetupRequest))
                return;

            if (EditorApplication.isPlayingOrWillChangePlaymode)
                EditorApplication.playModeStateChanged += SetUpAfterPlayMode;
            else
                EditorApplication.delayCall += Setup;
        }

        private static void SetUpAfterPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
                return;

            EditorApplication.playModeStateChanged -= SetUpAfterPlayMode;
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("Tools/Boutta Blow/Set Up Main Menu")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiFolder + "MainMenu.uxml");
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(UiFolder + "SandboxPressurePanel.asset");
            if (layout == null || panel == null ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(GameplayScene) == null ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(UiSandbox) == null)
                throw new InvalidOperationException("Main menu setup requires its UI assets and both sandbox scenes.");

            var title = GetOpenSceneOrLoad(TitleScene);
            if (!title.IsValid())
                title = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

            var menu = FindInScene<MainMenu>(title);
            if (menu == null)
            {
                var titleScreen = new GameObject("Title Screen");
                SceneManager.MoveGameObjectToScene(titleScreen, title);
                menu = titleScreen.AddComponent<MainMenu>();
            }

            var document = menu.GetComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = layout;
            EditorUtility.SetDirty(document);
            EnsureTitleCamera(title);

            var sandbox = GetOpenSceneOrLoad(UiSandbox);
            var preview = FindInScene<PauseMenuPreview>(sandbox);
            if (preview == null || preview.GetComponent<PressureHud>() == null)
                throw new InvalidOperationException("Sandbox_UI needs its existing pressure HUD and pause preview.");

            if (!AssetDatabase.IsValidFolder(EventFolder))
                AssetDatabase.CreateFolder("Assets/_Game/Core", "EventAssets");
            var resources = EventFolder + "/Resources";
            if (!AssetDatabase.IsValidFolder(resources))
                AssetDatabase.CreateFolder(EventFolder, "Resources");
            LoadOrCreateChannel<ExtraTimeCollectedChannel>(ExtraTimeCollectedChannel.ResourceName, resources);
            LoadOrCreateChannel<TimedPowerupAppliedChannel>(TimedPowerupAppliedChannel.ResourceName, resources);

            var pause = LoadOrCreateChannel<GameStateRequestChannel>("PauseRequested");
            var resume = LoadOrCreateChannel<GameStateRequestChannel>("ResumeRequested");
            var state = LoadOrCreateChannel<GameStateChannel>("GameStateChanged");
            ConfigurePause(preview, pause, resume, state);
            SaveScene(sandbox, UiSandbox);

            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayHud);
            if (hud == null)
                hud = PrefabUtility.SaveAsPrefabAsset(preview.gameObject, GameplayHud);
            else
            {
                var contents = PrefabUtility.LoadPrefabContents(GameplayHud);
                try
                {
                    ConfigurePause(contents.GetComponent<PauseMenuPreview>(), pause, resume, state);
                    hud = PrefabUtility.SaveAsPrefabAsset(contents, GameplayHud);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
            }
            if (hud == null)
                throw new InvalidOperationException("Could not create the gameplay HUD prefab.");

            var serializedMenu = new SerializedObject(menu);
            serializedMenu.FindProperty("_gameplayHud").objectReferenceValue = hud;
            serializedMenu.ApplyModifiedProperties();
            SaveScene(title, TitleScene);

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(scene => scene.path == TitleScene || scene.path == GameplayScene);
            scenes.Insert(0, new EditorBuildSettingsScene(TitleScene, true));
            scenes.Insert(1, new EditorBuildSettingsScene(GameplayScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            EditorSceneManager.OpenScene(TitleScene, OpenSceneMode.Single);
            if (File.Exists(SetupRequest))
                File.Delete(SetupRequest);
            Debug.Log("Boutta Blow main menu is ready. Press Play to test Start and Settings.");
        }

        private static Scene GetOpenSceneOrLoad(string path)
        {
            var scene = SceneManager.GetSceneByPath(path);
            if (scene.isLoaded || AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                return scene;

            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static T LoadOrCreateChannel<T>(string name, string folder = EventFolder) where T : ScriptableObject
        {
            var path = $"{folder}/{name}.asset";
            var channel = AssetDatabase.LoadAssetAtPath<T>(path);
            if (channel != null)
                return channel;

            channel = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(channel, path);
            return channel;
        }

        private static void ConfigurePause(PauseMenuPreview preview, GameStateRequestChannel pause,
            GameStateRequestChannel resume, GameStateChannel state)
        {
            var machine = preview.GetComponent<GameStateMachine>();
            if (machine == null)
                machine = preview.gameObject.AddComponent<GameStateMachine>();

            BindPauseChannels(new SerializedObject(machine), pause, resume, state);
            var serializedPreview = new SerializedObject(preview);
            serializedPreview.FindProperty("_mainMenuScene").stringValue = TitleScene;
            BindPauseChannels(serializedPreview, pause, resume, state);
        }

        private static void BindPauseChannels(SerializedObject target, GameStateRequestChannel pause,
            GameStateRequestChannel resume, GameStateChannel state)
        {
            target.FindProperty("_pauseRequested").objectReferenceValue = pause;
            target.FindProperty("_resumeRequested").objectReferenceValue = resume;
            target.FindProperty("_gameStateChanged").objectReferenceValue = state;
            target.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureTitleCamera(Scene title)
        {
            if (FindInScene<Camera>(title) != null)
                return;

            var cameraObject = new GameObject("Title Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, title);
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(35, 24, 50, 255);
            camera.cullingMask = 0;
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var component = root.GetComponentInChildren<T>(true);
                if (component != null)
                    return component;
            }

            return null;
        }

        private static void SaveScene(Scene scene, string path)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException($"Could not save {path}.");
        }
    }
}
