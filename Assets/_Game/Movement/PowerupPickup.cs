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
        if (!gameObject.activeSelf || !other.TryGetComponent<PlayerController>(out var player)) return;

        player.ApplyPowerup(_kind);
        if (_kind != Kind.PissPuddle) gameObject.SetActive(false);
    }
}
