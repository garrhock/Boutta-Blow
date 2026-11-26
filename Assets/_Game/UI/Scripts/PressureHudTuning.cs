using UnityEngine;

namespace Game.UI
{
    [CreateAssetMenu(menuName = "Boutta Blow/UI/Pressure HUD Tuning")]
    public sealed class PressureHudTuning : ScriptableObject
    {
        [SerializeField, Min(0.1f), Tooltip("Seconds to fill the pressure meter from empty through passive buildup alone.")]
        private float _secondsToFullPressure = 60f;

        [SerializeField, Min(1), Tooltip("Seconds added to the countdown by an extra-time pickup.")]
        private int _extraTimePickupSeconds = 5;

        [SerializeField, Min(0.1f), Tooltip("Seconds the extra-time popup stays visible.")]
        private float _extraTimePopupDuration = 2f;

        [SerializeField, Range(0.01f, 1f), Tooltip("Normalized pressure at which the meter stays visible and pulses.")]
        private float _urgentThreshold = 0.7f;

        [SerializeField, Min(0.1f), Tooltip("Seconds the meter stays visible after pressure changes.")]
        private float _visibleDuration = 1.25f;

        [SerializeField, Min(0.01f), Tooltip("Seconds to fade between hidden and fully visible.")]
        private float _fadeDuration = 0.2f;

        [SerializeField, Min(0.1f), Tooltip("Seconds per pulse at high pressure.")]
        private float _pulsePeriod = 1f;

        public float SecondsToFullPressure => Mathf.Max(0.1f, _secondsToFullPressure);
        public int ExtraTimePickupSeconds => Mathf.Max(1, _extraTimePickupSeconds);
        public float ExtraTimePopupDuration => Mathf.Max(0.1f, _extraTimePopupDuration);
        public float UrgentThreshold => _urgentThreshold;
        public float VisibleDuration => _visibleDuration;
        public float FadeDuration => _fadeDuration;
        public float PulsePeriod => _pulsePeriod;
    }
}
