using Game.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class PressureHud : MonoBehaviour
    {
        [SerializeField] private PressureHudTuning _tuning;

        internal PressureHudTuning Tuning => _tuning;

        private RunSession _run;
        private VisualElement _fill;
        private float _pressure;

        private void OnEnable()
        {
            _run = GetComponent<RunSession>();
            _fill = GetComponent<UIDocument>().rootVisualElement?.Q<VisualElement>("pressure-fill");
            if (_tuning == null || _fill == null)
            {
                Debug.LogError("Pressure HUD needs its tuning asset and visual tree.", this);
                return;
            }
            SetPressure(0f);
        }

        private void Update()
        {
            if (_tuning == null || _fill == null)
                return;

            if (_run != null)
                SetPressure(_run.Pressure);

            var urgent = _pressure >= _tuning.UrgentThreshold;
            _fill.EnableInClassList("pressure-urgent", urgent);
            _fill.style.opacity = urgent && (_run == null || _run.State == GameState.Playing)
                ? Mathf.Lerp(0.65f, 1f, Mathf.PingPong(Time.unscaledTime * 2f / _tuning.PulsePeriod, 1f))
                : 1f;
        }

        public void SetPressure(float normalizedPressure)
        {
            _pressure = Mathf.Clamp01(normalizedPressure);
            if (_fill != null)
                _fill.style.width = Length.Percent(_pressure * 100f);
        }

        [ContextMenu("Preview Pressure/Low")]
        private void PreviewLow()
        {
            if (Application.isPlaying && _run == null)
                SetPressure(0.25f);
        }

        [ContextMenu("Preview Pressure/High")]
        private void PreviewHigh()
        {
            if (Application.isPlaying && _run == null)
                SetPressure(0.85f);
        }
    }
}
