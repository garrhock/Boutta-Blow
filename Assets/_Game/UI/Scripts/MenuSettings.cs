using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    internal sealed class MenuSettings
    {
        private const string MasterVolumePreference = "BouttaBlow.MasterVolume";
        private const string FullscreenPreference = "BouttaBlow.Fullscreen";
        private const string ShowCountdownPreference = "BouttaBlow.ShowCountdown";

        private readonly Toggle _showCountdown;
        private readonly Toggle _fullscreen;
        private readonly SliderInt _masterVolume;
        private readonly IntegerField _masterVolumeValue;
        private readonly Action _countdownVisibilityChanged;

        public static bool ShowCountdown => PlayerPrefs.GetInt(ShowCountdownPreference, 1) != 0;

        public MenuSettings(VisualElement page, Action countdownVisibilityChanged = null)
        {
            _countdownVisibilityChanged = countdownVisibilityChanged;
            _showCountdown = page.Q<Toggle>("show-countdown");
            _fullscreen = page.Q<Toggle>("fullscreen");
            _masterVolume = page.Q<SliderInt>("master-volume");
            _masterVolumeValue = page.Q<IntegerField>("master-volume-value");
            _showCountdown.RegisterValueChangedCallback(OnShowCountdownChanged);
            _fullscreen.RegisterValueChangedCallback(OnFullscreenChanged);
            _masterVolume.RegisterValueChangedCallback(OnMasterVolumeChanged);
            _masterVolume.RegisterCallback<WheelEvent>(OnVolumeWheel);
            _masterVolumeValue.RegisterValueChangedCallback(OnMasterVolumeChanged);
            _masterVolumeValue.RegisterCallback<FocusOutEvent>(OnVolumeFieldFocusOut);
        }

        public void Dispose()
        {
            _showCountdown.UnregisterValueChangedCallback(OnShowCountdownChanged);
            _fullscreen.UnregisterValueChangedCallback(OnFullscreenChanged);
            _masterVolume.UnregisterValueChangedCallback(OnMasterVolumeChanged);
            _masterVolume.UnregisterCallback<WheelEvent>(OnVolumeWheel);
            _masterVolumeValue.UnregisterValueChangedCallback(OnMasterVolumeChanged);
            _masterVolumeValue.UnregisterCallback<FocusOutEvent>(OnVolumeFieldFocusOut);
        }

        public void Refresh()
        {
            _showCountdown.SetValueWithoutNotify(ShowCountdown);
            _fullscreen.SetValueWithoutNotify(PlayerPrefs.GetInt(FullscreenPreference, Screen.fullScreen ? 1 : 0) != 0);
            var volume = Mathf.RoundToInt(AudioListener.volume * 100f);
            _masterVolume.SetValueWithoutNotify(volume);
            _masterVolumeValue.SetValueWithoutNotify(volume);
        }

        private static void OnFullscreenChanged(ChangeEvent<bool> evt)
        {
            Screen.fullScreen = evt.newValue;
            PlayerPrefs.SetInt(FullscreenPreference, evt.newValue ? 1 : 0);
        }

        private void OnShowCountdownChanged(ChangeEvent<bool> evt)
        {
            PlayerPrefs.SetInt(ShowCountdownPreference, evt.newValue ? 1 : 0);
            _countdownVisibilityChanged?.Invoke();
        }

        private void OnMasterVolumeChanged(ChangeEvent<int> evt)
        {
            var volume = Mathf.Clamp(evt.newValue, 0, 100);
            _masterVolume.SetValueWithoutNotify(volume);
            if (evt.target != _masterVolumeValue)
                _masterVolumeValue.SetValueWithoutNotify(volume);

            AudioListener.volume = volume / 100f;
            PlayerPrefs.SetFloat(MasterVolumePreference, AudioListener.volume);
        }

        private void OnVolumeFieldFocusOut(FocusOutEvent evt)
        {
            _masterVolumeValue.SetValueWithoutNotify(_masterVolume.value);
        }

        private void OnVolumeWheel(WheelEvent evt)
        {
            if (evt.delta.y == 0f)
                return;

            _masterVolume.value += evt.delta.y < 0f ? 1 : -1;
            evt.StopPropagation();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedSettings()
        {
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumePreference, 1f));
            if (PlayerPrefs.HasKey(FullscreenPreference))
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenPreference) != 0;
        }
    }
}
