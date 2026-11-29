using Game.Core;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public sealed class RestroomGoal : MonoBehaviour
{
    [SerializeField] private RunSession _run;

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<PlayerController>(out var player) && player.CanCollectPickups)
            _run.TryWin();
    }
}
