using Game.Core;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public sealed class PowerupPickup : MonoBehaviour {
    public enum Kind {
        Faster,
        BiggerJump,
        ExtraTime,
        Dash,
        PissPuddle
    }

    [SerializeField] private Kind _kind;

    private void OnTriggerEnter(Collider other) {
        if (!gameObject.activeSelf) return;

        if (_kind == Kind.ExtraTime) {
            if (other.gameObject.layer != LayerMask.NameToLayer("Player")) return;

            var channel = ExtraTimeCollectedChannel.Load();
            if (channel == null) {
                Debug.LogError("Run Tools > Boutta Blow > Set Up Main Menu to create the extra-time event channel.", this);
                return;
            }

            gameObject.SetActive(false);
            channel.Raise();
            return;
        }

        if (!other.TryGetComponent<PlayerController>(out var player)) return;
        player.ApplyPowerup(_kind);
        if (_kind != Kind.PissPuddle) gameObject.SetActive(false);
    }
}
