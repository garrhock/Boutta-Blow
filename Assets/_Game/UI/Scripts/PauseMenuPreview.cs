using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class PauseMenuPreview : MonoBehaviour
    {
        private const int CountdownSeconds = 60;

        private Button _pauseButton;
        private Toggle _countdownToggle;
        private Label _countdown;
        private VisualElement _overlay;
        private VisualElement _main;
        private VisualElement _settings;
        private VisualElement _confirmation;
        private float _countdownEndsAt;
        private int _displayedSecond;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _overlay = root?.Q("pause-overlay");
            if (_overlay == null)
                return;

            _main = _overlay.Q("pause-main");
            _settings = _overlay.Q("pause-options");
            _confirmation = _overlay.Q("pause-confirmation");
            _pauseButton = root.Q<Button>("sandbox-pause-button");
            _countdown = root.Q<Label>("sandbox-countdown");
            _countdownToggle = _settings.Q<Toggle>("pause-countdown-toggle");
            _pauseButton.clicked += OpenPreview;
            _overlay.RegisterCallback<ClickEvent>(OnClick);
        }

        private void OnDisable()
        {
            _overlay?.UnregisterCallback<ClickEvent>(OnClick);
            if (_pauseButton != null)
            {
                _pauseButton.clicked -= OpenPreview;
                _pauseButton.AddToClassList("pause-hidden");
            }
            _overlay?.AddToClassList("pause-hidden");
            HideCountdown();
            _overlay = null;
        }

        private void Start()
        {
            if (_overlay != null)
                ClosePreview();
        }

        private void Update()
        {
            if (_displayedSecond == 0)
                return;

            var seconds = Mathf.CeilToInt(_countdownEndsAt - Time.unscaledTime);
            if (seconds <= 0)
                HideCountdown();
            else if (seconds != _displayedSecond)
                ShowCountdownSecond(seconds);
        }

        [ContextMenu("Open Pause Menu Preview")]
        private void OpenPreview()
        {
            if (!Application.isPlaying || _overlay == null)
                return;

            HideCountdown();
            _pauseButton.AddToClassList("pause-hidden");
            _overlay.RemoveFromClassList("pause-hidden");
            ShowPage(_main);
        }

        private void OnClick(ClickEvent evt)
        {
            var button = evt.target as Button ?? (evt.target as VisualElement)?.GetFirstAncestorOfType<Button>();
            switch (button?.name)
            {
                case "pause-settings":
                    ShowPage(_settings);
                    break;
                case "pause-exit":
                    ShowPage(_confirmation);
                    break;
                case "pause-options-back":
                case "pause-cancel-exit":
                    ShowPage(_main);
                    break;
                case "pause-resume":
                    ClosePreview();
                    if (_countdownToggle.value)
                    {
                        _countdownEndsAt = Time.unscaledTime + CountdownSeconds;
                        ShowCountdownSecond(CountdownSeconds);
                    }
                    break;
                case "pause-confirm-exit":
                    ClosePreview();
                    break;
            }
        }

        private void ClosePreview()
        {
            _overlay.AddToClassList("pause-hidden");
            _pauseButton.RemoveFromClassList("pause-hidden");
        }

        private void ShowCountdownSecond(int seconds)
        {
            _displayedSecond = seconds;
            var elapsed = CountdownSeconds - seconds;
            _countdown.text = $"Time Remaining: {seconds / 60:D2}:{seconds % 60:D2}\nCurrent Time: {elapsed / 60:D2}:{elapsed % 60:D2}";
            _countdown.RemoveFromClassList("pause-hidden");
        }

        private void HideCountdown()
        {
            _displayedSecond = 0;
            _countdown?.AddToClassList("pause-hidden");
        }

        private void ShowPage(VisualElement page)
        {
            _main.EnableInClassList("pause-hidden", page != _main);
            _settings.EnableInClassList("pause-hidden", page != _settings);
            _confirmation.EnableInClassList("pause-hidden", page != _confirmation);
        }
    }
}
