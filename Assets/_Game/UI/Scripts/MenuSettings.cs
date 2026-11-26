using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    internal sealed class MenuSettings
    {
        private const string MasterVolumePreference = "BouttaBlow.MasterVolume";

        private readonly Toggle _fullscreen;
        private readonly SliderInt _masterVolume;
        private readonly IntegerField _masterVolumeValue;

        public MenuSettings(VisualElement page)
        {
            _fullscreen = page.Q<Toggle>("fullscreen");
            _masterVolume = page.Q<SliderInt>("master-volume");
            _masterVolumeValue = page.Q<IntegerField>("master-volume-value");
            _fullscreen.RegisterValueChangedCallback(OnFullscreenChanged);
            _masterVolume.RegisterValueChangedCallback(OnMasterVolumeChanged);
            _masterVolume.RegisterCallback<WheelEvent>(OnVolumeWheel);
            _masterVolumeValue.RegisterValueChangedCallback(OnMasterVolumeChanged);
        }

        public void Dispose()
        {
            _fullscreen.UnregisterValueChangedCallback(OnFullscreenChanged);
            _masterVolume.UnregisterValueChangedCallback(OnMasterVolumeChanged);
            _masterVolume.UnregisterCallback<WheelEvent>(OnVolumeWheel);
            _masterVolumeValue.UnregisterValueChangedCallback(OnMasterVolumeChanged);
        }

        public void Refresh()
        {
            _fullscreen.SetValueWithoutNotify(Screen.fullScreen);
            var volume = Mathf.RoundToInt(AudioListener.volume * 100f);
            _masterVolume.SetValueWithoutNotify(volume);
            _masterVolumeValue.SetValueWithoutNotify(volume);
        }

        private static void OnFullscreenChanged(ChangeEvent<bool> evt)
        {
            Screen.fullScreen = evt.newValue;
        }

        private void OnMasterVolumeChanged(ChangeEvent<int> evt)
        {
            var volume = Mathf.Clamp(evt.newValue, 0, 100);
            _masterVolume.SetValueWithoutNotify(volume);
            _masterVolumeValue.SetValueWithoutNotify(volume);
            AudioListener.volume = volume / 100f;
            PlayerPrefs.SetFloat(MasterVolumePreference, AudioListener.volume);
        }

        private void OnVolumeWheel(WheelEvent evt)
        {
            if (evt.delta.y == 0f)
                return;

            _masterVolume.value += evt.delta.y < 0f ? 1 : -1;
            evt.StopPropagation();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedMasterVolume()
        {
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumePreference, 1f));
        }
    }
}
