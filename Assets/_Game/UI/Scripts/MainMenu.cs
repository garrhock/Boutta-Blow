using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace Game.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenu : MonoBehaviour
    {
        [SerializeField] private string _gameplayScene = "Assets/_Game/Scenes/Sandbox/Sandbox_Movement.unity";
        [SerializeField] private GameObject _gameplayHud;

        private VisualElement _root;
        private VisualElement _title;
        private VisualElement _settings;
        private Button _start;
        private MenuSettings _settingsControls;
        private Label _status;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            _title = _root.Q("title-page");
            _settings = _root.Q("settings-page");
            _start = _root.Q<Button>("start-game");
            _status = _root.Q<Label>("menu-status");
            if (_title == null || _settings == null || _start == null || _status == null)
            {
                Debug.LogError("Assign MainMenu.uxml to the title screen's UI Document.", this);
                return;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ShowSettings(false);
            _root.RegisterCallback<ClickEvent>(OnClick);
            _settingsControls = new MenuSettings(_settings);
        }

        private void OnDisable()
        {
            _root?.UnregisterCallback<ClickEvent>(OnClick);
            _settingsControls?.Dispose();
        }

        private void OnClick(ClickEvent evt)
        {
            var button = evt.target as Button ?? (evt.target as VisualElement)?.GetFirstAncestorOfType<Button>();
            switch (button?.name)
            {
                case "start-game":
                    StartGame();
                    break;
                case "open-settings":
                    ShowSettings(true);
                    break;
                case "settings-back":
                    PlayerPrefs.Save();
                    ShowSettings(false);
                    break;
            }
        }

        private void ShowSettings(bool show)
        {
            _title.EnableInClassList("menu-hidden", show);
            _settings.EnableInClassList("menu-hidden", !show);
            if (show)
                _settingsControls.Refresh();
        }

        private void StartGame()
        {
            if (!Application.CanStreamedLevelBeLoaded(_gameplayScene))
            {
                _status.text = "Add the gameplay scene to the active Build Profile.";
                _status.RemoveFromClassList("menu-hidden");
                return;
            }

            _start.SetEnabled(false);
            var gameplayHud = _gameplayHud;
            SceneManager.LoadSceneAsync(_gameplayScene).completed += _ =>
            {
                if (gameplayHud != null)
                    Instantiate(gameplayHud);
            };
        }
    }
}
