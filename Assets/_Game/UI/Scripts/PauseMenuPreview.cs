using Game.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace Game.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class PauseMenuPreview : MonoBehaviour
    {
        private const int CountdownSeconds = 60;

        [SerializeField] private string _mainMenuScene;
        [SerializeField] private GameStateRequestChannel _pauseRequested;
        [SerializeField] private GameStateRequestChannel _resumeRequested;
        [SerializeField] private GameStateChannel _gameStateChanged;

        private Button _pauseButton;
        private MenuSettings _settingsControls;
        private Label _countdown;
        private Label _resumeCountdown;
        private VisualElement _overlay;
        private VisualElement _main;
        private VisualElement _settings;
        private VisualElement _confirmation;
        private float _runElapsed;
        private int _elapsedSecond = -1;
        private int _resumeSecond;
        private double _resumeAt;
        private bool _previewOpen;
        private CursorLockMode _previousCursorLock;
        private bool _previousCursorVisibility;
        private VisualElement _root;

        internal bool IsOpen => _previewOpen;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _overlay = root?.Q("pause-overlay");
            if (_overlay == null)
                return;

            _root = root;
            _main = _overlay.Q("pause-main");
            _settings = _overlay.Q("pause-options");
            _confirmation = _overlay.Q("pause-confirmation");
            _pauseButton = root.Q<Button>("sandbox-pause-button");
            _countdown = root.Q<Label>("sandbox-countdown");
            _resumeCountdown = root.Q<Label>("resume-countdown");
            _settingsControls = new MenuSettings(_settings);
            if (_gameStateChanged != null)
                _gameStateChanged.Raised += OnGameStateChanged;
            _pauseButton.clicked += OpenPreview;
            _root.RegisterCallback<KeyDownEvent>(OnKeyDown);
            _overlay.RegisterCallback<ClickEvent>(OnClick);
        }

        private void OnDisable()
        {
            _overlay?.UnregisterCallback<ClickEvent>(OnClick);
            _root?.UnregisterCallback<KeyDownEvent>(OnKeyDown);
            _settingsControls?.Dispose();
            if (_gameStateChanged != null)
                _gameStateChanged.Raised -= OnGameStateChanged;
            PlayerPrefs.Save();
            if (_pauseButton != null)
            {
                _pauseButton.clicked -= OpenPreview;
                _pauseButton.AddToClassList("pause-hidden");
            }
            _overlay?.AddToClassList("pause-hidden");
            RestoreCursor();
            _overlay = null;
        }

        private void Start()
        {
            if (_overlay != null)
            {
                UpdateTimers();
                ClosePreview();
            }
        }

        private void Update()
        {
            if (_overlay == null)
                return;

            if (_resumeSecond > 0)
                UpdateResumeCountdown();

            if (!_previewOpen)
            {
                _runElapsed += Time.unscaledDeltaTime;
                UpdateTimers();
            }
        }

        private void UpdateTimers()
        {
            var elapsed = Mathf.FloorToInt(_runElapsed);
            if (elapsed == _elapsedSecond)
                return;

            _elapsedSecond = elapsed;
            var remaining = Mathf.Max(0, CountdownSeconds - elapsed);
            _countdown.text = $"Time Remaining: {remaining / 60:D2}:{remaining % 60:D2}\nRun Time: {elapsed / 60:D2}:{elapsed % 60:D2}";
        }

        [ContextMenu("Open Pause Menu Preview")]
        private void OpenPreview()
        {
            if (!Application.isPlaying || _overlay == null || _previewOpen)
                return;

            _pauseRequested?.Raise();
        }

        private void OnGameStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Playing:
                    ClosePreview();
                    break;
                case GameState.Paused:
                    ShowPause();
                    break;
                case GameState.Resuming:
                    _resumeAt = Time.unscaledTimeAsDouble + GameStateMachine.ResumeCountdownSeconds;
                    _overlay.AddToClassList("pause-hidden");
                    _resumeCountdown.RemoveFromClassList("pause-hidden");
                    UpdateResumeCountdown();
                    break;
            }
        }

        private void UpdateResumeCountdown()
        {
            var seconds = Mathf.Max(1, Mathf.CeilToInt((float)(_resumeAt - Time.unscaledTimeAsDouble)));
            if (seconds == _resumeSecond)
                return;

            _resumeSecond = seconds;
            _resumeCountdown.text = seconds.ToString();
        }

        private void ShowPause()
        {
            _previewOpen = true;
            _previousCursorLock = Cursor.lockState;
            _previousCursorVisibility = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _pauseButton.AddToClassList("pause-hidden");
            _overlay.RemoveFromClassList("pause-hidden");
            ShowPage(_main);
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.Escape)
                return;

            if (_previewOpen)
                _resumeRequested?.Raise();
            else
                OpenPreview();

            evt.StopPropagation();
        }

        private void OnClick(ClickEvent evt)
        {
            var button = evt.target as Button ?? (evt.target as VisualElement)?.GetFirstAncestorOfType<Button>();
            switch (button?.name)
            {
                case "pause-settings":
                    _settingsControls.Refresh();
                    ShowPage(_settings);
                    break;
                case "pause-exit":
                    ShowPage(_confirmation);
                    break;
                case "pause-options-back":
                    PlayerPrefs.Save();
                    ShowPage(_main);
                    break;
                case "pause-cancel-exit":
                    ShowPage(_main);
                    break;
                case "pause-resume":
                    _resumeRequested?.Raise();
                    break;
                case "pause-confirm-exit":
                    if (!string.IsNullOrWhiteSpace(_mainMenuScene))
                    {
                        if (!Application.CanStreamedLevelBeLoaded(_mainMenuScene))
                        {
                            Debug.LogError("Add the title scene to the active Build Profile.", this);
                            break;
                        }

                        button.SetEnabled(false);
                        SceneManager.LoadSceneAsync(_mainMenuScene);
                        break;
                    }

                    _resumeRequested?.Raise();
                    break;
            }
        }

        private void ClosePreview()
        {
            _resumeSecond = 0;
            _resumeCountdown.AddToClassList("pause-hidden");
            _overlay.AddToClassList("pause-hidden");
            _pauseButton.RemoveFromClassList("pause-hidden");
            _pauseButton.Focus();
            RestoreCursor();
        }

        private void RestoreCursor()
        {
            if (!_previewOpen)
                return;

            _previewOpen = false;
            Cursor.lockState = _previousCursorLock;
            Cursor.visible = _previousCursorVisibility;
        }

        private void ShowPage(VisualElement page)
        {
            _main.EnableInClassList("pause-hidden", page != _main);
            _settings.EnableInClassList("pause-hidden", page != _settings);
            _confirmation.EnableInClassList("pause-hidden", page != _confirmation);
            page.Q<Button>()?.Focus();
        }
    }
}
