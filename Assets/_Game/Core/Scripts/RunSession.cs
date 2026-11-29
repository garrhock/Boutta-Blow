using System;
using UnityEngine;

namespace Game.Core
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameStateMachine))]
    public sealed class RunSession : MonoBehaviour
    {
        private const string BestTimePreference = "BouttaBlow.MallBestTimeCentiseconds";

        [SerializeField, Min(1f)] private float _startingSeconds = 60f;
        [SerializeField, Min(1)] private int _extraTimeSeconds = 5;

        private GameStateMachine _state;
        private ExtraTimeCollectedChannel _extraTime;
        private float _duration;

        public float SecondsRemaining { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int FinishTimeCentiseconds => Mathf.Max(1, Mathf.RoundToInt(ElapsedSeconds * 100f));
        public int BestTimeCentiseconds { get; private set; }
        public bool IsPersonalBest { get; private set; }
        public float Pressure => Mathf.Clamp01(1f - SecondsRemaining / Mathf.Max(1f, _duration));
        public GameState State => _state.State;

        public event Action<int> ExtraTimeAdded;

        private void Awake()
        {
            _state = GetComponent<GameStateMachine>();
            _duration = Mathf.Max(1f, _startingSeconds);
            SecondsRemaining = _duration;
            BestTimeCentiseconds = PlayerPrefs.GetInt(BestTimePreference);
        }

        private void OnEnable()
        {
            _extraTime = ExtraTimeCollectedChannel.Load();
            if (_extraTime != null)
                _extraTime.Raised += AddExtraTime;
        }

        private void OnDisable()
        {
            if (_extraTime != null)
                _extraTime.Raised -= AddExtraTime;
        }

        private void Update()
        {
            if (State != GameState.Playing)
                return;

            var step = Mathf.Min(Time.deltaTime, SecondsRemaining);
            SecondsRemaining -= step;
            ElapsedSeconds += step;

            if (SecondsRemaining <= 0f)
                _state.TryFinishRun(false);
        }

        public bool TryWin()
        {
            if (State != GameState.Playing || SecondsRemaining <= 0f)
                return false;

            var finishTime = FinishTimeCentiseconds;
            if (BestTimeCentiseconds <= 0 || finishTime < BestTimeCentiseconds)
            {
                BestTimeCentiseconds = finishTime;
                IsPersonalBest = true;
                PlayerPrefs.SetInt(BestTimePreference, finishTime);
                PlayerPrefs.Save();
            }

            return _state.TryFinishRun(true);
        }

        public bool TryFail() => _state.TryFinishRun(false);

        private void AddExtraTime()
        {
            if (State != GameState.Playing || SecondsRemaining <= 0f)
                return;

            var bonus = Mathf.Max(1, _extraTimeSeconds);
            SecondsRemaining += bonus;
            ExtraTimeAdded?.Invoke(bonus);
        }
    }
}
