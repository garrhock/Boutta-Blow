using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Core
{
    public sealed class GameStateMachine : MonoBehaviour
    {
        public const int ResumeCountdownSeconds = 3;

        [SerializeField] private GameStateRequestChannel _pauseRequested;
        [SerializeField] private GameStateRequestChannel _resumeRequested;
        [SerializeField] private GameStateChannel _gameStateChanged;

        private readonly List<InputAction> _suspendedActions = new();
        private GameState _state;
        private float _previousTimeScale;
        private double _resumeAt;

        public GameState State => _state;
        public double ResumeAt => _resumeAt;

        private void OnEnable()
        {
            if (_pauseRequested == null || _resumeRequested == null || _gameStateChanged == null)
            {
                Debug.LogError("Assign the pause, resume and state channels on GameStateMachine.", this);
                return;
            }

            _pauseRequested.Raised += Pause;
            _resumeRequested.Raised += BeginResume;
        }

        private void OnDisable()
        {
            if (_pauseRequested != null)
                _pauseRequested.Raised -= Pause;
            if (_resumeRequested != null)
                _resumeRequested.Raised -= BeginResume;
            if (_state == GameState.Playing)
                return;

            RestoreGameplay();
            _state = GameState.Playing;
        }

        private void Update()
        {
            if (_state != GameState.Resuming || Time.unscaledTimeAsDouble < _resumeAt)
                return;

            RestoreGameplay();
            SetState(GameState.Playing);
        }

        private void Pause()
        {
            if (_state != GameState.Playing)
                return;

            SuspendGameplay();
            SetState(GameState.Paused);
        }

        internal bool TryFinishRun(bool won)
        {
            if (_state != GameState.Playing)
                return false;

            SuspendGameplay();
            SetState(won ? GameState.Won : GameState.Lost);
            return true;
        }

        private void SuspendGameplay()
        {
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            // Mouse look reads input in Update even while scaled simulation is stopped.
            var player = InputSystem.actions?.FindActionMap("Player");
            if (player != null)
            {
                foreach (var action in player.actions)
                {
                    if (!action.enabled)
                        continue;

                    _suspendedActions.Add(action);
                    action.Disable();
                }
            }
        }

        private void BeginResume()
        {
            if (_state != GameState.Paused)
                return;

            _resumeAt = Time.unscaledTimeAsDouble + ResumeCountdownSeconds;
            SetState(GameState.Resuming);
        }

        private void RestoreGameplay()
        {
            foreach (var action in _suspendedActions)
                action.Enable();

            _suspendedActions.Clear();
            Time.timeScale = _previousTimeScale;
        }

        private void SetState(GameState state)
        {
            _state = state;
            _gameStateChanged?.Raise(state);
        }
    }
}
