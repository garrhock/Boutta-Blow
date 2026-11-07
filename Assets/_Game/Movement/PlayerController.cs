using UnityEngine;
using UnityEngine.InputSystem;
using KinematicCharacterController;

public class PlayerController : MonoBehaviour, ICharacterController {
    [SerializeField] private KinematicCharacterMotor _motor;
    [SerializeField] private float _runSpeed = 7f;
    [SerializeField] private float _gravity = 30f;

    // === jumping ===
    [SerializeField] private float _jumpHeight = 2f;
    [SerializeField] private float _doubleJumpHeight = 1.5f;


    private InputAction _moveAction;

    // ==== jump =====
    private InputAction _jumpAction;
    private bool _isJumping;
    private bool _hasDoubleJumped;
    private Vector3 _moveDirection;

    private void Awake() {
        _motor.CharacterController = this;
        _moveAction = InputSystem.actions.FindAction("Player/Move");
        _jumpAction = InputSystem.actions.FindAction("Player/Jump");
    }
    void Update() {
        var moveInput = _moveAction.ReadValue<Vector2>();
        _moveDirection = new Vector3(moveInput.x, 0f, moveInput.y);
        if (_jumpAction.WasPressedThisFrame()) _isJumping = true;
    }
    public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime) {
        var verticalSpeed = currentVelocity.y - _gravity * deltaTime;
        var isGrounded = _motor.GroundingStatus.IsStableOnGround;
        if (isGrounded) verticalSpeed = 0f;
        if (isGrounded) _hasDoubleJumped = false;

        if (_isJumping && isGrounded) {
            verticalSpeed = Mathf.Sqrt(2f * _gravity * _jumpHeight);
            _motor.ForceUnground();
        } else if (_isJumping && !_hasDoubleJumped) {
            verticalSpeed = Mathf.Sqrt(2f * _gravity * _doubleJumpHeight);
            _hasDoubleJumped = true;
        }
        _isJumping = false;

        currentVelocity = _moveDirection * _runSpeed;
        currentVelocity.y = verticalSpeed;
    }

    public void UpdateRotation(ref Quaternion currentRotation, float deltaTime) { }
    public void BeforeCharacterUpdate(float deltaTime) { }
    public void PostGroundingUpdate(float deltaTime) { }
    public void AfterCharacterUpdate(float deltaTime) { }
    public bool IsColliderValidForCollisions(Collider coll) => true;
    public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
    public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
    public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport) { }
    public void OnDiscreteCollisionDetected(Collider hitCollider) { }
}
