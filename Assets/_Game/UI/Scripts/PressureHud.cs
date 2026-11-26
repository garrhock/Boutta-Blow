using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class PressureHud : MonoBehaviour
    {
        [SerializeField] private PressureHudTuning _tuning;

        internal PressureHudTuning Tuning => _tuning;

        private PauseMenuPreview _pausePreview;
        private VisualElement _panel;
        private VisualElement _fill;
        private float _pressure;
        private float _visibleUntil;
        private float _opacity;

        private void OnEnable()
        {
            _pausePreview = GetComponent<PauseMenuPreview>();
            var root = GetComponent<UIDocument>().rootVisualElement;
            _panel = root?.Q<VisualElement>("pressure-hud");
            _fill = root?.Q<VisualElement>("pressure-fill");
            if (_tuning == null || _panel == null || _fill == null)
            {
                Debug.LogError("Pressure HUD needs its tuning asset and PressureHud visual tree.", this);
                return;
            }

            _fill.style.width = Length.Percent(_pressure * 100f);
            _visibleUntil = Time.unscaledTime;
            _opacity = 0f;
            _panel.style.opacity = 0f;
        }

        private void Update()
        {
            if (_tuning == null || _panel == null || _fill == null)
                return;

            var paused = _pausePreview?.IsOpen == true;
            if (Time.deltaTime > 0f && _pressure < 1f && !paused)
                SetPressure(_pressure + Time.deltaTime / _tuning.SecondsToFullPressure);

            var now = Time.unscaledTime;
            var urgent = _pressure >= _tuning.UrgentThreshold;
            var target = paused || urgent || now < _visibleUntil ? 1f : 0f;
            _opacity = Mathf.MoveTowards(_opacity, target, Time.unscaledDeltaTime / _tuning.FadeDuration);
            var pulse = urgent && !paused ? Mathf.Lerp(0.65f, 1f, Mathf.PingPong(now * 2f / _tuning.PulsePeriod, 1f)) : 1f;
            _panel.style.opacity = _opacity * pulse;
        }

        public void SetPressure(float normalizedPressure)
        {
            var pressure = Mathf.Clamp01(normalizedPressure);
            if (Mathf.Approximately(_pressure, pressure))
                return;

            _pressure = pressure;
            if (_fill == null || _tuning == null)
                return;

            _fill.style.width = Length.Percent(_pressure * 100f);
            _visibleUntil = Time.unscaledTime + _tuning.VisibleDuration;
        }

        [ContextMenu("Preview Pressure/Low")]
        private void PreviewLow()
        {
            if (Application.isPlaying)
                SetPressure(0.25f);
        }

        [ContextMenu("Preview Pressure/High")]
        private void PreviewHigh()
        {
            if (Application.isPlaying)
                SetPressure(0.85f);
        }
    }
}
