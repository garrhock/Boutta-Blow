using UnityEngine;

namespace Game.UI
{
    [CreateAssetMenu(menuName = "Boutta Blow/UI/Pressure HUD Tuning")]
    public sealed class PressureHudTuning : ScriptableObject
    {
        [SerializeField, Range(0.01f, 1f), Tooltip("Normalized pressure at which the meter stays visible and pulses.")]
        private float _urgentThreshold = 0.7f;

        [SerializeField, Min(0.1f), Tooltip("Seconds the meter stays visible after pressure changes.")]
        private float _visibleDuration = 1.25f;

        [SerializeField, Min(0.01f), Tooltip("Seconds to fade between hidden and fully visible.")]
        private float _fadeDuration = 0.2f;

        [SerializeField, Min(0.1f), Tooltip("Seconds per pulse at high pressure.")]
        private float _pulsePeriod = 1f;

        public float UrgentThreshold => _urgentThreshold;
        public float VisibleDuration => _visibleDuration;
        public float FadeDuration => _fadeDuration;
        public float PulsePeriod => _pulsePeriod;
    }
}
