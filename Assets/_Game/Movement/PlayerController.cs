using UnityEngine;
using UnityEngine.InputSystem;
using KinematicCharacterController;

public class PlayerController : MonoBehaviour, ICharacterController {


    // movement
    [SerializeField] private KinematicCharacterMotor _motor;
    [SerializeField] private float _runSpeed = 7f;
    [SerializeField] private float _gravity = 30f;
    [SerializeField] private float _jumpHeight = 2f;
    [SerializeField] private float _doubleJumpHeight = 1.5f;
    [SerializeField] private float _sprintSpeed = 12f;
    [SerializeField] private float _crouchSpeed = 4f;

    // camera
    [SerializeField] private Transform _cameraTarget;
    [SerializeField] private float _lookSensitivity = 0.1f;
    [SerializeField] private float _lookPitchLimit = 75f;

    private InputAction _lookAction;
    private float _yaw;
    private float _pitch;

    //movement
    private InputAction _moveAction;
    private InputAction _jumpAction;
    private InputAction _sprintAction;
    private InputAction _crouchAction;
    private bool _isJumping;
    private bool _hasDoubleJumped;
    private bool _isSprinting;
    private bool _isCrouching;
    private Vector3 _moveDirection;

    private void Awake() {
        _motor.CharacterController = this;
        _moveAction = InputSystem.actions.FindAction("Player/Move");
        _jumpAction = InputSystem.actions.FindAction("Player/Jump");
        _sprintAction = InputSystem.actions.FindAction("Player/Sprint");
        _crouchAction = InputSystem.actions.FindAction("Player/Crouch");

        _lookAction = InputSystem.actions.FindAction("Player/Look");
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    void Update() {
        var lookInput = _lookAction.ReadValue<Vector2>() * _lookSensitivity;
        _yaw += lookInput.x;
        _pitch = Mathf.Clamp(_pitch - lookInput.y, -_lookPitchLimit, _lookPitchLimit);
        _cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

        var moveInput = _moveAction.ReadValue<Vector2>();
        var cameraYaw = Quaternion.Euler(0f, _yaw, 0f);
        _moveDirection = cameraYaw * new Vector3(moveInput.x, 0f, moveInput.y);

        if (_jumpAction.WasPressedThisFrame()) _isJumping = true;
        _isSprinting = _sprintAction.IsPressed();
        _isCrouching = _crouchAction.IsPressed();
    }
    public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime) {
        var verticalSpeed = currentVelocity.y - _gravity * deltaTime;
        var moveSpeed = _runSpeed;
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

        if (_isSprinting) moveSpeed = _sprintSpeed;
        if (_isCrouching && isGrounded) moveSpeed = _crouchSpeed;

        currentVelocity = _moveDirection * moveSpeed;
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
