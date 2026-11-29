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
        [SerializeField] private string _mainMenuScene;
        [SerializeField] private GameStateRequestChannel _pauseRequested;
        [SerializeField] private GameStateRequestChannel _resumeRequested;
        [SerializeField] private GameStateChannel _gameStateChanged;

        private Button _pauseButton;
        private MenuSettings _settingsControls;
        private Label _countdown;
        private Label _extraTimePopup;
        private Label _fasterPowerup;
        private Label _biggerJumpPowerup;
        private Label _resumeCountdown;
        private VisualElement _overlay;
        private VisualElement _main;
        private VisualElement _settings;
        private VisualElement _confirmation;
        private VisualElement _result;
        private Label _resultTitle;
        private Label _resultDetail;
        private Button _retryButton;
        private Button _titleButton;
        private RunSession _run;
        private GameStateMachine _machine;
        private bool _leavingScene;
        private float _extraTimePopupEndsAt;
        private float _fasterPowerupEndsAt;
        private float _biggerJumpPowerupEndsAt;
        private int _fasterSeconds;
        private int _biggerJumpSeconds;
        private int _remainingSecond = -1;
        private int _resumeSecond;
        private bool _previewOpen;
        private CursorLockMode _previousCursorLock;
        private bool _previousCursorVisibility;
        private VisualElement _root;
        private TimedPowerupAppliedChannel _timedPowerupApplied;
        private PressureHudTuning _hudTuning;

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
            _result = root.Q("run-result");
            _resultTitle = _result.Q<Label>("run-result-title");
            _resultDetail = _result.Q<Label>("run-result-detail");
            _retryButton = _result.Q<Button>("run-retry");
            _titleButton = _result.Q<Button>("run-title");
            _pauseButton = root.Q<Button>("sandbox-pause-button");
            _countdown = root.Q<Label>("sandbox-countdown");
            _extraTimePopup = root.Q<Label>("extra-time-popup");
            _fasterPowerup = root.Q<Label>("faster-powerup");
            _biggerJumpPowerup = root.Q<Label>("bigger-jump-powerup");
            _resumeCountdown = root.Q<Label>("resume-countdown");
            _settingsControls = new MenuSettings(_settings, RefreshTimers);
            _hudTuning = GetComponent<PressureHud>()?.Tuning;
            _machine = GetComponent<GameStateMachine>();
            _run = GetComponent<RunSession>();
            _countdown.EnableInClassList("pause-hidden", _run == null);
            if (_run != null)
                _run.ExtraTimeAdded += OnExtraTimeAdded;
            _timedPowerupApplied = Resources.Load<TimedPowerupAppliedChannel>(TimedPowerupAppliedChannel.ResourceName);
            if (_timedPowerupApplied != null)
                _timedPowerupApplied.Raised += OnTimedPowerupApplied;
            if (_gameStateChanged != null)
                _gameStateChanged.Raised += OnGameStateChanged;
            _pauseButton.clicked += OpenPreview;
            _root.RegisterCallback<KeyDownEvent>(OnKeyDown);
            _overlay.RegisterCallback<ClickEvent>(OnClick);
            _result.RegisterCallback<ClickEvent>(OnClick);
        }

        private void OnDisable()
        {
            _overlay?.UnregisterCallback<ClickEvent>(OnClick);
            _result?.UnregisterCallback<ClickEvent>(OnClick);
            _root?.UnregisterCallback<KeyDownEvent>(OnKeyDown);
            _settingsControls?.Dispose();
            if (_gameStateChanged != null)
                _gameStateChanged.Raised -= OnGameStateChanged;
            if (_run != null)
                _run.ExtraTimeAdded -= OnExtraTimeAdded;
            if (_timedPowerupApplied != null)
                _timedPowerupApplied.Raised -= OnTimedPowerupApplied;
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

            if (_machine != null && _machine.State == GameState.Playing)
            {
                UpdateTimers();
                UpdateTimedPowerup(_fasterPowerup, "Faster Powerup", _fasterPowerupEndsAt, ref _fasterSeconds);
                UpdateTimedPowerup(_biggerJumpPowerup, "Bigger Jump Powerup", _biggerJumpPowerupEndsAt, ref _biggerJumpSeconds);
                if (_extraTimePopupEndsAt > 0f && Time.time >= _extraTimePopupEndsAt)
                {
                    _extraTimePopupEndsAt = 0f;
                    _extraTimePopup.AddToClassList("pause-hidden");
                }
            }
        }

        private void OnTimedPowerupApplied(TimedPowerupKind kind, float expiresAt)
        {
            if (kind == TimedPowerupKind.Faster)
                _fasterPowerupEndsAt = expiresAt;
            else if (kind == TimedPowerupKind.BiggerJump)
                _biggerJumpPowerupEndsAt = expiresAt;
        }

        private static void UpdateTimedPowerup(Label label, string title, float expiresAt, ref int displayedSeconds)
        {
            var remaining = Mathf.Max(0, Mathf.CeilToInt(expiresAt - Time.time));
            if (remaining == displayedSeconds)
                return;

            displayedSeconds = remaining;
            label.EnableInClassList("pause-hidden", remaining == 0);
            if (remaining > 0)
                label.text = $"{title}   {remaining}s";
        }

        private void OnExtraTimeAdded(int bonus)
        {
            if (_hudTuning == null)
                return;

            RefreshTimers();
            _extraTimePopup.text = $"+{bonus} {(bonus == 1 ? "second" : "seconds")}";
            _extraTimePopup.RemoveFromClassList("pause-hidden");
            _extraTimePopupEndsAt = Time.time + _hudTuning.ExtraTimePopupDuration;
        }

        private void UpdateTimers()
        {
            if (_run == null)
                return;

            var remaining = Mathf.CeilToInt(_run.SecondsRemaining);
            if (remaining == _remainingSecond)
                return;

            _remainingSecond = remaining;
            _countdown.EnableInClassList("pause-hidden", !MenuSettings.ShowCountdown);
            _countdown.text = FormatTime(remaining);
        }

        private static string FormatTime(int seconds) => $"{seconds / 60:D2}:{seconds % 60:D2}";

        private static string FormatFinishTime(int centiseconds) =>
            $"{FormatTime(centiseconds / 100)}.{centiseconds % 100:D2}";

        private void RefreshTimers()
        {
            _remainingSecond = -1;
            UpdateTimers();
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
                    _overlay.AddToClassList("pause-hidden");
                    _resumeCountdown.RemoveFromClassList("pause-hidden");
                    UpdateResumeCountdown();
                    break;
                case GameState.Won:
                case GameState.Lost:
                    ShowResult(state == GameState.Won);
                    break;
            }
        }

        private void UpdateResumeCountdown()
        {
            var seconds = Mathf.Max(1, Mathf.CeilToInt((float)(_machine.ResumeAt - Time.unscaledTimeAsDouble)));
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

            if (_machine == null)
                return;

            if (_machine.State == GameState.Paused)
                _resumeRequested?.Raise();
            else if (_machine.State == GameState.Playing)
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
                        if (LoadScene(_mainMenuScene))
                            button.SetEnabled(false);
                        break;
                    }

                    _resumeRequested?.Raise();
                    break;
                case "run-retry":
                    if (LoadScene(SceneManager.GetActiveScene().path))
                        DisableResultButtons();
                    break;
                case "run-title":
                    if (LoadScene(_mainMenuScene))
                        DisableResultButtons();
                    break;
            }
        }

        private bool LoadScene(string path)
        {
            if (_leavingScene)
                return false;

            if (!Application.CanStreamedLevelBeLoaded(path))
            {
                Debug.LogError($"Add {path} to the active Build Profile.", this);
                return false;
            }

            _leavingScene = true;
            SceneManager.LoadSceneAsync(path);
            return true;
        }

        private void DisableResultButtons()
        {
            _retryButton.SetEnabled(false);
            _titleButton.SetEnabled(false);
        }

        private void ShowResult(bool won)
        {
            _resumeSecond = 0;
            _resumeCountdown.AddToClassList("pause-hidden");
            _pauseButton.AddToClassList("pause-hidden");
            _overlay.AddToClassList("pause-hidden");
            UpdateTimers();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _resultTitle.text = won ? "You made it!" : _run.SecondsRemaining <= 0f ? "Time’s up" : "Run ended";
            if (won)
            {
                var time = FormatFinishTime(_run.FinishTimeCentiseconds);
                var record = _run.IsPersonalBest ? "New best!" : $"Best {FormatFinishTime(_run.BestTimeCentiseconds)}";
                _resultDetail.text = $"Finished in {time}\n{record}";
            }
            else
                _resultDetail.text = _run.SecondsRemaining <= 0f ? "Try another run." : "You fell off the course.";
            _result.RemoveFromClassList("pause-hidden");
            _retryButton.Focus();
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
