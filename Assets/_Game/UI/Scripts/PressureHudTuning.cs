using UnityEngine;

namespace Game.UI
{
    [CreateAssetMenu(menuName = "Boutta Blow/UI/Pressure HUD Tuning")]
    public sealed class PressureHudTuning : ScriptableObject
    {
        [SerializeField, Min(0.1f), Tooltip("Seconds the extra-time popup stays visible.")]
        private float _extraTimePopupDuration = 2f;

        [SerializeField, Range(0.01f, 1f), Tooltip("Normalized pressure at which the meter stays visible and pulses.")]
        private float _urgentThreshold = 0.7f;

        [SerializeField, Min(0.1f), Tooltip("Seconds per pulse at high pressure.")]
        private float _pulsePeriod = 1f;

        public float ExtraTimePopupDuration => Mathf.Max(0.1f, _extraTimePopupDuration);
        public float UrgentThreshold => _urgentThreshold;
        public float PulsePeriod => _pulsePeriod;
    }
}
