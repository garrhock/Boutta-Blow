using Game.Core;
using UnityEngine;

public sealed class FallBoundary : MonoBehaviour
{
    [SerializeField] private PlayerController _player;
    [SerializeField] private RunSession _run;
    [SerializeField] private float _failBelow = -5f;

    private void LateUpdate()
    {
        if (_run.State == GameState.Playing && _player.BodyPosition.y < _failBelow)
            _run.TryFail();
    }
}
