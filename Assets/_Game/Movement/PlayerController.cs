using UnityEngine;
using UnityEngine.InputSystem;
using KinematicCharacterController;

public class PlayerController : MonoBehaviour, ICharacterController {


    // movement
    [SerializeField] private KinematicCharacterMotor _motor;
    [SerializeField] private float _runSpeed = 7f;
    [SerializeField] private float _gravity = 30f;
    [Tooltip("Jump height in meters. Fixed: holding jump longer does not change it.")]
    [SerializeField] private float _jumpHeight = 3f;
    [SerializeField] private float _doubleJumpHeight = 1.5f;
    [SerializeField] private float _sprintSpeed = 12f;
    [SerializeField] private float _crouchSpeed = 4f;

    // ===== Acceleration
    [Tooltip("How fast you reach target speed on the ground in m/s^2. higher values feel snappier.")]
    [SerializeField] private float _groundAccel = 60f;
    [Tooltip("How fast you slow down on the ground when releasing input or going over target speed in m/s^2.")]
    [SerializeField] private float _groundFriction = 40f;
    [Tooltip("How much you can steer/speed up in the air in m/s^2.")]
    [SerializeField] private float _airAccel = 25f;

    // ===== Jump forgiveness
    [Tooltip("Seconds after walking off a ledge where a jump still counts as a ground jump.")]
    [SerializeField] private float _coyoteTime = 0.1f;
    [Tooltip("Seconds a jump press is remembered before landing, so early presses still jump.")]
    [SerializeField] private float _jumpBufferTime = 0.1f;

    // ===== Jump shape
    [Tooltip("Gravity multiplier while falling. Above 1 makes falls snappier than rises.")]
    [SerializeField] private float _fallGravityMultiplier = 1.6f;
    [Tooltip("Gravity multiplier near the top of a jump, for a brief floaty moment to aim.")]
    [SerializeField] private float _apexGravityMultiplier = 0.5f;
    [Tooltip("Vertical speed (m/s) below which you count as being at the apex.")]
    [SerializeField] private float _apexThreshold = 1.5f;

    // ===== Sliding
    [SerializeField] private float _slideMinSpeed = 8f;
    [SerializeField] private float _slideBoost = 3f;
    [SerializeField] private float _slideBoostDecayTime = 1f;
    [SerializeField] private float _slideJumpBoost = 2f;
    [Tooltip("How fast a slide turns toward your input, in degrees per second. Speed is kept while turning.")]
    [SerializeField] private float _slideSteerSpeed = 120f;
    [Tooltip("Hard ceiling on horizontal speed (m/s), so level design can rely on max jump distances.")]
    [SerializeField] private float _speedCap = 16f;

    // ===== Momentum
    [Tooltip("How fast speed above your run/sprint speed drains on the ground while holding forward (m/s^2). Low = earned speed lingers.")]
    [SerializeField] private float _overSpeedDrain = 4f;
    [Tooltip("Seconds after landing where ground friction is skipped, so jumping right away keeps speed (hop).")]
    [SerializeField] private float _hopWindow = 0.1f;
    [Tooltip("Fraction of horizontal speed lost on each hop. 0.05 = 5%, so hop chains slowly bleed speed.")]
    [Range(0f, 1f)]
    [SerializeField] private float _hopSpeedLoss = 0.05f;



    // camera
    [SerializeField] private Transform _cameraTarget;
    [SerializeField] private float _lookSensitivity = 0.1f;
    [SerializeField] private float _lookPitchLimit = 75f;
    [Tooltip("How quickly the body turns to face its movement direction. Higher = snappier; 15 turns ~90% in 0.15 s.")]
    [SerializeField] private float _turnSharpness = 15f;

    private InputAction _lookAction;
    private float _yaw;
    private float _pitch;

    //movement
    private InputAction _moveAction;
    private InputAction _jumpAction;
    private InputAction _sprintAction;
    private InputAction _crouchAction;
    private float _jumpBufferTimer;
    private float _coyoteTimer;
    private float _timeSinceLanded;
    private bool _hasDoubleJumped;
    private bool _isSprinting;
    private bool _isCrouching;
    private bool _isSliding;
    private bool _slideBoostPending;
    private Vector3 _moveDirection;

    // Read-only state for PlayerAnimator. Animation reads movement; nothing flows back.
    public bool IsGrounded => _motor.GroundingStatus.IsStableOnGround;
    public Vector3 Velocity => _motor.BaseVelocity;
    public bool IsSliding => _isSliding;
    public bool IsCrouching => _isCrouching;
    public bool HasMoveInput => _moveDirection.sqrMagnitude > 0.01f;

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

        var moveInput = _moveAction.ReadValue<Vector2>();
        var cameraYaw = Quaternion.Euler(0f, _yaw, 0f);
        _moveDirection = cameraYaw * new Vector3(moveInput.x, 0f, moveInput.y);

        if (_jumpAction.WasPressedThisFrame()) _jumpBufferTimer = _jumpBufferTime;
        _isSprinting = _sprintAction.IsPressed();
        _isCrouching = _crouchAction.IsPressed();
    }

    private void LateUpdate() {
        _cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
    }
    public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime) {
        var verticalSpeed = GetVerticalSpeed(currentVelocity.y, deltaTime);
        var horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        _timeSinceLanded = IsGrounded ? _timeSinceLanded + deltaTime : 0f;

        TrySlide(ref horizontalVelocity);
        TryJump(ref verticalSpeed, ref horizontalVelocity, deltaTime);
        horizontalVelocity = GetHorizontalVelocity(horizontalVelocity, deltaTime);

        currentVelocity = Vector3.ClampMagnitude(horizontalVelocity, _speedCap);
        currentVelocity.y = verticalSpeed;
    }

    private float GetMoveSpeed() {
        var moveSpeed = _runSpeed;
        if (_isSprinting) moveSpeed = _sprintSpeed;
        if (_isCrouching && IsGrounded) moveSpeed = _crouchSpeed;
        return moveSpeed;
    }

    private float GetVerticalSpeed(float currentVerticalSpeed, float deltaTime) {
        if (IsGrounded) return 0f;
        return currentVerticalSpeed - _gravity * GetGravityMultiplier(currentVerticalSpeed) * deltaTime;
    }

    // Rising uses plain gravity so every jump reaches _jumpHeight, however long jump is held.
    private float GetGravityMultiplier(float verticalSpeed) {
        if (Mathf.Abs(verticalSpeed) < _apexThreshold) return _apexGravityMultiplier;
        if (verticalSpeed < 0f) return _fallGravityMultiplier;
        return 1f;
    }

    // Crouch starts a slide on the ground at speed, or any time in the air so you land into it.
    // The entry boost comes on ground contact (slide start or landing), once each time.
    private void TrySlide(ref Vector3 horizontalVelocity) {
        if (!_isCrouching) return;
        if (!_isSliding) {
            if (IsGrounded && horizontalVelocity.magnitude < _slideMinSpeed) return;
            _isSliding = true;
            _slideBoostPending = true;
        }
        if (!IsGrounded) {
            _slideBoostPending = true;
            return;
        }
        if (!_slideBoostPending) return;
        _slideBoostPending = false;

        // Same rule for landing into a slide as for starting one: too slow means no ground slide.
        if (horizontalVelocity.magnitude < _slideMinSpeed) {
            _isSliding = false;
            return;
        }
        horizontalVelocity += horizontalVelocity.normalized * _slideBoost;
    }

    private void TryJump(ref float verticalSpeed, ref Vector3 horizontalVelocity, float deltaTime) {
        if (IsGrounded) {
            _hasDoubleJumped = false;
            _coyoteTimer = _coyoteTime;
        } else {
            _coyoteTimer -= deltaTime;
        }

        // Return early if there is no jump input in the buffer.
        if (_jumpBufferTimer <= 0f) return;
        _jumpBufferTimer -= deltaTime;

        if (_coyoteTimer > 0f) {
            verticalSpeed = Mathf.Sqrt(2f * _gravity * _jumpHeight);
            _motor.ForceUnground();

            if (IsInHopWindow) horizontalVelocity *= 1f - _hopSpeedLoss;

            if (_isSliding) horizontalVelocity += horizontalVelocity.normalized * _slideJumpBoost;
        } else if (!_hasDoubleJumped) {
            verticalSpeed = Mathf.Sqrt(2f * _gravity * _doubleJumpHeight);
            _hasDoubleJumped = true;
        } else {
            return;
        }

        // Clear after a jump so one press can't trigger two jumps.
        _jumpBufferTimer = 0f;
        _coyoteTimer = 0f;
    }

    private Vector3 GetHorizontalVelocity(Vector3 horizontalVelocity, float deltaTime) {
        var currentSpeed = horizontalVelocity.magnitude;

        var isTooSlowToSlide = currentSpeed <= _crouchSpeed;
        // Air slides last while crouch is held; only the ground ends a slide for being too slow.
        var shouldStopSliding = !_isCrouching || (IsGrounded && isTooSlowToSlide);
        if (shouldStopSliding) _isSliding = false;

        if (!IsGrounded) return ApplyAirAccel(horizontalVelocity, deltaTime);

        if (_isSliding) {
            // Turn toward input without losing speed, then bleed off the entry boost.
            var steered = HasMoveInput
                ? Vector3.RotateTowards(horizontalVelocity, _moveDirection, _slideSteerSpeed * Mathf.Deg2Rad * deltaTime, 0f)
                : horizontalVelocity;
            var slowdownPerSecond = _slideBoost / _slideBoostDecayTime;
            return Vector3.MoveTowards(steered, Vector3.zero, slowdownPerSecond * deltaTime);
        }

        var target = _moveDirection * GetMoveSpeed();
        var targetSpeed = target.magnitude;

        // Keep momentum while moving above the target speed.
        var isKeepingMomentum = currentSpeed > targetSpeed && Vector3.Dot(horizontalVelocity, _moveDirection) > 0f;
        if (isKeepingMomentum) {
            var steered = Vector3.MoveTowards(horizontalVelocity, _moveDirection.normalized * currentSpeed, _groundAccel * deltaTime);
            var drain = IsInHopWindow ? 0f : _overSpeedDrain;
            return steered.normalized * Mathf.MoveTowards(currentSpeed, targetSpeed, drain * deltaTime);
        }

        // Use friction when slowing down and acceleration when speeding up or turning.
        var rate = targetSpeed < currentSpeed ? _groundFriction : _groundAccel;
        return Vector3.MoveTowards(horizontalVelocity, target, rate * deltaTime);
    }

    private bool IsInHopWindow => IsGrounded && _timeSinceLanded < _hopWindow;

    private Vector3 ApplyAirAccel(Vector3 horizontalVelocity, float deltaTime) {
        var speedAlongInput = Vector3.Dot(horizontalVelocity, _moveDirection);
        var add = Mathf.Clamp(GetMoveSpeed() - speedAlongInput, 0f, _airAccel * deltaTime);
        return horizontalVelocity + _moveDirection * add;
    }

    // Face where we're actually going (velocity, not input), so animations follow the movement.
    public void UpdateRotation(ref Quaternion currentRotation, float deltaTime) {
        var horizontalVelocity = Vector3.ProjectOnPlane(_motor.BaseVelocity, Vector3.up);
        // Near zero speed the direction is noise; keep the last facing.
        if (horizontalVelocity.sqrMagnitude < 0.01f) return;

        var target = Quaternion.LookRotation(horizontalVelocity, Vector3.up);
        currentRotation = Quaternion.Slerp(currentRotation, target, 1f - Mathf.Exp(-_turnSharpness * deltaTime));
    }
    public void BeforeCharacterUpdate(float deltaTime) { }
    public void PostGroundingUpdate(float deltaTime) { }
    public void AfterCharacterUpdate(float deltaTime) { }
    public bool IsColliderValidForCollisions(Collider coll) => true;
    public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
    public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
    public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport) { }
    public void OnDiscreteCollisionDetected(Collider hitCollider) { }
}
