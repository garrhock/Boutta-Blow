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

    // ===== Sliding
    [SerializeField] private float _slideMinSpeed = 8f;
    [SerializeField] private float _slideBoost = 3f;
    [SerializeField] private float _slideBoostDecayTime = 1f;
    [SerializeField] private float _slideJumpBoost = 2f;
    [SerializeField] private float _speedCap = 16f;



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
    private bool _isSliding;
    private Vector3 _moveDirection;

    private bool IsGrounded => _motor.GroundingStatus.IsStableOnGround;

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
        var verticalSpeed = GetVerticalSpeed(currentVelocity.y, deltaTime);
        var horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);

        TrySlide(ref horizontalVelocity);
        TryJump(ref verticalSpeed, ref horizontalVelocity);
        horizontalVelocity = GetHorizontalVelocity(horizontalVelocity, deltaTime);

        currentVelocity = Vector3.ClampMagnitude(horizontalVelocity, _speedCap);
        currentVelocity.y = verticalSpeed;
    }

    private float GetMoveSpeed(float currentSpeed) {
        var moveSpeed = _runSpeed;
        if (_isSprinting) moveSpeed = _sprintSpeed;
        if (_isCrouching && IsGrounded) moveSpeed = _crouchSpeed;
        if (!IsGrounded) moveSpeed = Mathf.Max(moveSpeed, currentSpeed);
        return moveSpeed;
    }

    private float GetVerticalSpeed(float currentVerticalSpeed, float deltaTime) {
        if (IsGrounded) return 0f;
        return currentVerticalSpeed - _gravity * deltaTime;
    }

    private void TrySlide(ref Vector3 horizontalVelocity) {
        var fastEnough = horizontalVelocity.magnitude >= _slideMinSpeed;
        if (!_isCrouching || !IsGrounded || _isSliding || !fastEnough) return;

        _isSliding = true;
        horizontalVelocity += horizontalVelocity.normalized * _slideBoost;
    }

    private void TryJump(ref float verticalSpeed, ref Vector3 horizontalVelocity) {
        if (IsGrounded) _hasDoubleJumped = false;

        if (_isJumping && IsGrounded) {
            verticalSpeed = Mathf.Sqrt(2f * _gravity * _jumpHeight);
            _motor.ForceUnground();
            if (_isSliding) horizontalVelocity += horizontalVelocity.normalized * _slideJumpBoost;
        } else if (_isJumping && !_hasDoubleJumped) {
            verticalSpeed = Mathf.Sqrt(2f * _gravity * _doubleJumpHeight);
            _hasDoubleJumped = true;
        }

        _isJumping = false;
    }

    private Vector3 GetHorizontalVelocity(Vector3 horizontalVelocity, float deltaTime) {
        var currentSpeed = horizontalVelocity.magnitude;

        var isTooSlowToSlide = currentSpeed <= _crouchSpeed;
        var shouldStopSliding = !_isCrouching || !IsGrounded || isTooSlowToSlide;
        if (shouldStopSliding) _isSliding = false;

        if (_isSliding) {
            var slowdownPerSecond = _slideBoost / _slideBoostDecayTime;
            return Vector3.MoveTowards(horizontalVelocity, Vector3.zero, slowdownPerSecond * deltaTime);
        }

        var isCoastingInAir = !IsGrounded && _moveDirection == Vector3.zero;
        if (isCoastingInAir) return horizontalVelocity;

        return _moveDirection * GetMoveSpeed(currentSpeed);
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
