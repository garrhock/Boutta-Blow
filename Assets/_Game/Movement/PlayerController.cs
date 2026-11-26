using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using KinematicCharacterController;
using Game.Movement;

public class PlayerController : MonoBehaviour, ICharacterController {

    [SerializeField] private KinematicCharacterMotor _motor;

    [Header("Camera")]
    [SerializeField] private Transform _cameraTarget;
    [SerializeField] private float _lookSensitivity = 0.1f;
    [SerializeField] private float _lookPitchLimit = 75f;
    [Tooltip("How fast the body turns to face its movement. Higher = snappier.")]
    [SerializeField] private float _turnSharpness = 15f;

    [Header("Ground")]
    [SerializeField] private float _runSpeed = 7f;
    [SerializeField] private float _sprintSpeed = 12f;
    [SerializeField] private float _crouchSpeed = 4f;
    [Tooltip("m/s². Higher = snappier.")]
    [SerializeField] private float _groundAccel = 60f;
    [Tooltip("m/s² slowdown when releasing input or above target speed.")]
    [SerializeField] private float _groundFriction = 40f;
    [Tooltip("m/s² drain of speed above run/sprint speed. Low = earned speed lingers.")]
    [SerializeField] private float _overSpeedDrain = 4f;
    [Tooltip("Hard horizontal speed cap (m/s).")]
    [SerializeField] private float _speedCap = 16f;

    [Header("Air")]
    [SerializeField] private float _gravity = 30f;
    [Tooltip("m/s² of steering in the air.")]
    [SerializeField] private float _airAccel = 25f;
    [SerializeField] private float _fallGravityMultiplier = 1.6f;
    [Tooltip("Gravity multiplier near the apex, for a brief float.")]
    [SerializeField] private float _apexGravityMultiplier = 0.5f;
    [Tooltip("Vertical speed (m/s) below which you're at the apex.")]
    [SerializeField] private float _apexThreshold = 1.5f;

    [Header("Jump")]
    [Tooltip("Meters. Holding jump doesn't change it.")]
    [SerializeField] private float _jumpHeight = 3f;
    [Tooltip("Seconds after leaving a ledge that a jump still counts.")]
    [SerializeField] private float _coyoteTime = 0.1f;
    [Tooltip("Seconds a jump press is remembered before landing.")]
    [SerializeField] private float _jumpBufferTime = 0.1f;
    [Tooltip("Seconds after landing without friction, so an instant re-jump keeps speed.")]
    [SerializeField] private float _hopWindow = 0.1f;
    [Tooltip("Fraction of speed lost per hop.")]
    [Range(0f, 1f)]
    [SerializeField] private float _hopSpeedLoss = 0.05f;

    [Header("Air Kick")]
    [Tooltip("Meters per kick.")]
    [FormerlySerializedAs("_doubleJumpHeight")]
    [SerializeField] private float _airKickHeight = 1.5f;
    [Tooltip("Kicks per jump, refilled on landing.")]
    [SerializeField] private int _airKicksPerJump = 2;
    [Tooltip("Input this far (degrees) from the body's facing turns the kick into a backflip.")]
    [SerializeField] private float _backflipInputAngle = 120f;
    [Tooltip("Seconds the body keeps its facing during a backflip.")]
    [SerializeField] private float _backflipFaceTime = 0.5f;

    [Header("Slide & Crouch")]
    [SerializeField] private float _slideMinSpeed = 8f;
    [SerializeField] private float _slideBoost = 3f;
    [SerializeField] private float _slideBoostDecayTime = 1f;
    [SerializeField] private float _slideJumpBoost = 2f;
    [Tooltip("Degrees per second a slide turns toward input.")]
    [SerializeField] private float _slideSteerSpeed = 270f;
    [Tooltip("Capsule height (m) while crouching or sliding.")]
    [SerializeField] private float _crouchHeight = 1.2f;

    [Header("Skid (animation only)")]
    [Tooltip("Minimum ground speed (m/s) to skid.")]
    [SerializeField] private float _skidMinSpeed = 6f;
    [Tooltip("Input this far (degrees) from velocity counts as reversing.")]
    [SerializeField] private float _skidInputAngle = 120f;

    [Header("Wall Kick")]
    [SerializeField] private LayerMask _wallKickLayers;
    [Tooltip("Seconds of near-still hold before sliding down.")]
    [SerializeField] private float _wallClingTime = 0.6f;
    [Tooltip("m/s down during the hold.")]
    [SerializeField] private float _wallClingSlideSpeed = 1.5f;
    [Tooltip("m/s down after the hold.")]
    [SerializeField] private float _wallSlideSpeed = 4f;
    [SerializeField] private float _wallKickHeight = 2.5f;
    [SerializeField] private float _wallKickAwaySpeed = 7f;
    [Tooltip("Seconds the body faces the wall after a kick.")]
    [SerializeField] private float _wallKickFaceTime = 0.5f;

    [Header("Mantle")]
    [Tooltip("Leave out the Player layer.")]
    [SerializeField] private LayerMask _mantleLayers = ~0;
    [Tooltip("Highest ledge (m above feet) you can mantle.")]
    [SerializeField] private float _mantleMaxHeight = 2.2f;
    [Tooltip("Lowest ledge (m above feet) worth mantling.")]
    [SerializeField] private float _mantleMinHeight = 0.3f;
    [SerializeField] private float _mantleDuration = 0.35f;
    [Tooltip("Minimum speed (m/s) coming out of a mantle.")]
    [SerializeField] private float _mantleExitSpeed = 7f;

    private const float PowerupDuration = 10f;
    private const float ExtraTimeMessageDuration = 2f;
    private const float DashDuration = 0.25f;
    private const float DashSpeedBonus = 35f;
    private const float FasterMultiplier = 1.5f;
    private const float BiggerJumpMultiplier = 1.5f;
    private const float RagdollDuration = 2.5f;
    private const float SkidEndSpeed = 0.5f;
    private const float MaxWallNormalY = 0.3f;
    private const float WallStickSpeed = 1f; // keeps wall contact reporting while clinging
    private const float MantleInputDot = 0.5f;
    private const float MantleRisePortion = 0.6f;
    private const float LedgeProbeMargin = 0.1f;
    private const float MinLedgeNormalY = 0.7f;
    private const float StandLift = 0.02f;

    private InputAction _moveAction, _lookAction, _jumpAction, _sprintAction, _crouchAction;
    private Vector3 _moveDirection;
    private float _yaw;
    private float _pitch;
    private bool _isSprinting;
    private bool _isCrouching;
    private float _jumpBufferTimer;
    private float _coyoteTimer;
    private float _timeSinceLanded;
    private int _airKicksUsed;

    private bool _isSliding;
    private bool _slideBoostPending;
    private bool _isSkidding;
    private bool _isCapsuleShort;
    private bool _isHeadBlocked;
    private float _standingHeight;

    private bool _wallTouched;
    private Vector3 _wallNormal;
    private bool _kickWallTouched;
    private Vector3 _kickWallNormal;
    private bool _isWallClinging;
    private float _wallClingTimer;
    private bool _hasWallKicked;

    private bool _isMantling;
    private bool _mantleExitPending;
    private float _mantleTimer;
    private Vector3 _mantleStart;
    private Vector3 _mantleTarget;
    private Vector3 _mantleExitVelocity;

    private Vector3 _faceDirection;
    private float _faceTimer;
    private readonly Collider[] _overlapBuffer = new Collider[8];

    private float _fasterUntil;
    private float _biggerJumpUntil;
    private float _extraTimeMessageUntil;
    private Vector3 _dashDirection;
    private float _dashStartSpeed;
    private float _dashRemaining;
    private float _ragdollUntil;
    private PlayerAnimator _ragdollAnimator;
    private Vector3 _cameraTargetLocalPosition;
    private Vector3 _ragdollCameraOffset;
    private GUIStyle _powerupLabel;
    private GUIStyle _extraTimeLabel;

    public event System.Action<bool> AirKicked; // true = backflip
    public event System.Action WallKicked;

    public Vector3 Velocity => _motor.BaseVelocity;
    public bool IsGrounded => _motor.GroundingStatus.IsStableOnGround;
    public bool HasMoveInput => _moveDirection.sqrMagnitude > 0.01f;
    public bool IsCrouching => IsCrouchHeld;
    public bool IsSliding => _isSliding;
    public bool IsSkidding => _isSkidding;
    public bool IsWallClinging => _isWallClinging;
    public bool IsMantling => _isMantling;
    public float MantleLedgeY => _mantleTarget.y;
    public bool HasUsedAirMove => _airKicksUsed > 0 || _isWallClinging || _hasWallKicked || _isMantling;

    public float ActionSpeed => Time.time < _fasterUntil ? FasterMultiplier : 1f;
    private float JumpHeightMultiplier => Time.time < _biggerJumpUntil ? BiggerJumpMultiplier : 1f;

    public void ApplyPowerup(PowerupPickup.Kind kind) {
        var expiresAt = Time.time + PowerupDuration;
        if (kind == PowerupPickup.Kind.Faster) _fasterUntil = expiresAt;
        if (kind == PowerupPickup.Kind.BiggerJump) _biggerJumpUntil = expiresAt;
        if (kind == PowerupPickup.Kind.ExtraTime) _extraTimeMessageUntil = Time.time + ExtraTimeMessageDuration;
        if (kind == PowerupPickup.Kind.Dash) StartDash();
        if (kind == PowerupPickup.Kind.PissPuddle) StartRagdoll();
    }

    private void StartRagdoll() {
        if (_ragdollAnimator != null || !TryGetComponent<PlayerAnimator>(out var playerAnimator)) return;
        if (!playerAnimator.TryStartRagdoll(_motor.Capsule, _motor.Velocity)) return;

        _ragdollAnimator = playerAnimator;
        _ragdollCameraOffset = _cameraTarget.position - playerAnimator.RagdollCameraAnchor;
        _ragdollUntil = Time.time + RagdollDuration;
        _motor.enabled = false;
        _motor.BaseVelocity = Vector3.zero;
        _moveDirection = Vector3.zero;
        _jumpBufferTimer = 0f;
        _dashRemaining = 0f;
        _coyoteTimer = 0f;
        _faceTimer = 0f;
        _isSprinting = false;
        _isCrouching = false;
        _isSliding = false;
        _isSkidding = false;
        _slideBoostPending = false;
        _isWallClinging = false;
        _isMantling = false;
        _mantleExitPending = false;
        _wallTouched = false;
        _kickWallTouched = false;
    }

    private void RecoverFromRagdoll() {
        var hipsPosition = _ragdollAnimator.StopRagdoll();
        _ragdollAnimator = null;

        var rotation = _motor.TransientRotation;
        var layers = _motor.CollidableLayers & ~(1 << gameObject.layer);
        var probe = hipsPosition + Vector3.up * 0.25f;
        var position = hipsPosition - Vector3.up * _motor.Capsule.center.y;
        if (Physics.Raycast(probe, Vector3.down, out var ground, 2f, layers, QueryTriggerInteraction.Ignore)) {
            position = ground.point + Vector3.up * StandLift;
        }
        if (_motor.CharacterOverlap(position, rotation, _overlapBuffer, _motor.CollidableLayers, QueryTriggerInteraction.Ignore) > 0) {
            position = _motor.TransientPosition;
        }

        _motor.SetPositionAndRotation(position, rotation);
        _cameraTarget.localPosition = _cameraTargetLocalPosition;
        _motor.enabled = true;
    }

    private void StartDash() {
        if (_ragdollAnimator != null) return;

        var horizontalVelocity = Vector3.ProjectOnPlane(_motor.BaseVelocity, Vector3.up);
        _dashDirection = horizontalVelocity.sqrMagnitude > 0.01f
            ? horizontalVelocity.normalized
            : HasMoveInput ? _moveDirection.normalized : _motor.TransientRotation * Vector3.forward;
        _dashStartSpeed = Mathf.Max(horizontalVelocity.magnitude, GetMoveSpeed()) + DashSpeedBonus;
        _dashRemaining = DashDuration;
    }

    private void OnGUI() {
        var fasterRemaining = _fasterUntil - Time.time;
        var biggerJumpRemaining = _biggerJumpUntil - Time.time;
        var showExtraTime = Time.time < _extraTimeMessageUntil;
        if (Event.current.type != EventType.Repaint || (!showExtraTime && fasterRemaining <= 0f && biggerJumpRemaining <= 0f)) return;

        _powerupLabel ??= new GUIStyle(GUI.skin.label) {
            alignment = TextAnchor.MiddleRight,
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white },
            padding = new RectOffset(8, 12, 0, 0)
        };

        const float margin = 16f;
        const float width = 245f;
        if (showExtraTime) {
            _extraTimeLabel ??= new GUIStyle(_powerupLabel) {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset()
            };
            const float messageWidth = 140f;
            var message = new Rect((Screen.width - messageWidth) * 0.5f, margin, messageWidth, 30f);
            GUI.Box(message, GUIContent.none);
            GUI.Label(message, "+5 seconds", _extraTimeLabel);
        }

        var row = new Rect(Screen.width - width - margin, margin, width, 30f);
        if (fasterRemaining > 0f) {
            DrawPowerupRow(row, "Faster Powerup", fasterRemaining);
            row.y += row.height + 4f;
        }
        if (biggerJumpRemaining > 0f) DrawPowerupRow(row, "Bigger Jump Powerup", biggerJumpRemaining);
    }

    private void DrawPowerupRow(Rect row, string powerupName, float remaining) {
        GUI.Box(row, GUIContent.none);
        GUI.Label(row, $"{powerupName}   {Mathf.CeilToInt(remaining)}s", _powerupLabel);
    }

    // No room to stand keeps you crouched.
    private bool IsCrouchHeld => _isCrouching || _isHeadBlocked;
    private bool IsInHopWindow => IsGrounded && _timeSinceLanded < _hopWindow;

    private void Awake() {
        _cameraTargetLocalPosition = _cameraTarget.localPosition;
        _motor.CharacterController = this;
        _standingHeight = _motor.Capsule.height;
        _moveAction = InputSystem.actions.FindAction("Player/Move");
        _lookAction = InputSystem.actions.FindAction("Player/Look");
        _jumpAction = InputSystem.actions.FindAction("Player/Jump");
        _sprintAction = InputSystem.actions.FindAction("Player/Sprint");
        _crouchAction = InputSystem.actions.FindAction("Player/Crouch");
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update() {
        if (_ragdollAnimator != null) {
            if (Time.time >= _ragdollUntil) RecoverFromRagdoll();
            return;
        }

        var lookInput = _lookAction.ReadValue<Vector2>() * _lookSensitivity;
        _yaw += lookInput.x;
        _pitch = Mathf.Clamp(_pitch - lookInput.y, -_lookPitchLimit, _lookPitchLimit);

        var moveInput = _moveAction.ReadValue<Vector2>();
        _moveDirection = Quaternion.Euler(0f, _yaw, 0f) * new Vector3(moveInput.x, 0f, moveInput.y);

        if (_jumpAction.WasPressedThisFrame()) _jumpBufferTimer = _jumpBufferTime;
        _isSprinting = _sprintAction.IsPressed();
        _isCrouching = _crouchAction.IsPressed();
    }

    // Set the orbit after KCC rotates the body, before Cinemachine updates.
    private void LateUpdate() {
        if (_ragdollAnimator != null) {
            _cameraTarget.position = _ragdollAnimator.RagdollCameraAnchor + _ragdollCameraOffset;
        }
        _cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
    }

    // Before movement, so a blocked head counts as crouching this same tick.
    public void BeforeCharacterUpdate(float deltaTime) {
        var wantShort = _isCrouching && (IsGrounded || _isSliding);
        if (wantShort) {
            _isHeadBlocked = false;
            if (!_isCapsuleShort) SetCapsuleHeight(_crouchHeight);
            _isCapsuleShort = true;
            return;
        }
        if (!_isCapsuleShort) return;

        SetCapsuleHeight(_standingHeight);
        _isHeadBlocked = _motor.CharacterOverlap(_motor.TransientPosition, _motor.TransientRotation, _overlapBuffer, _motor.CollidableLayers, QueryTriggerInteraction.Ignore) > 0;
        if (_isHeadBlocked) SetCapsuleHeight(_crouchHeight);
        _isCapsuleShort = _isHeadBlocked;
    }

    public void UpdateRotation(ref Quaternion currentRotation, float deltaTime) {
        var facing = _faceTimer > 0f ? _faceDirection : Vector3.ProjectOnPlane(_motor.BaseVelocity, Vector3.up);
        if (facing.sqrMagnitude < 0.01f) return;

        var target = Quaternion.LookRotation(facing, Vector3.up);
        currentRotation = Quaternion.Slerp(currentRotation, target, 1f - Mathf.Exp(-_turnSharpness * ActionSpeed * deltaTime));
    }

    public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime) {
        _faceTimer -= deltaTime;
        if (UpdateMantle(ref currentVelocity, deltaTime) || UpdateWallCling(ref currentVelocity, deltaTime)) {
            _dashRemaining = 0f;
            return;
        }

        var verticalSpeed = GetVerticalSpeed(currentVelocity.y, deltaTime);
        var horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        _timeSinceLanded = IsGrounded ? _timeSinceLanded + deltaTime : 0f;

        TrySlide(ref horizontalVelocity);
        UpdateSkid(horizontalVelocity);
        TryJump(ref verticalSpeed, ref horizontalVelocity, deltaTime);
        horizontalVelocity = GetHorizontalVelocity(horizontalVelocity, deltaTime);

        horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity, _speedCap * ActionSpeed);
        if (_dashRemaining > 0f) {
            var exitSpeed = GetMoveSpeed() * Mathf.Max(0f, Vector3.Dot(_moveDirection, _dashDirection));
            horizontalVelocity = _dashDirection * Mathf.Lerp(exitSpeed, _dashStartSpeed, _dashRemaining / DashDuration);
            _dashRemaining = Mathf.Max(0f, _dashRemaining - deltaTime);
        }

        currentVelocity = horizontalVelocity;
        currentVelocity.y = verticalSpeed;
    }

    private bool UpdateMantle(ref Vector3 velocity, float deltaTime) {
        var touched = _wallTouched;
        _wallTouched = false;

        // Tick after the climb: collisions back on, keep momentum over the top.
        if (_mantleExitPending) {
            _mantleExitPending = false;
            _isMantling = false;
            velocity = _mantleExitVelocity;
            return false;
        }

        if (!_isMantling) {
            if (!touched || IsGrounded || _isWallClinging) return false;
            if (Vector3.Dot(_moveDirection, -_wallNormal) < MantleInputDot) return false;
            if (!TryFindLedge(out _mantleTarget)) return false;

            _isMantling = true;
            _isSliding = false;
            _mantleTimer = 0f;
            _mantleStart = _motor.TransientPosition;
            var horizontalSpeed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
            _mantleExitVelocity = -_wallNormal * Mathf.Max(horizontalSpeed, _mantleExitSpeed * ActionSpeed);
            FaceFor(-_wallNormal, _mantleDuration / ActionSpeed);
        }

        _mantleTimer += deltaTime * ActionSpeed;
        var t = Mathf.Clamp01(_mantleTimer / _mantleDuration);
        velocity = (MantlePoint(t) - _motor.TransientPosition) / deltaTime;
        if (t >= 1f) _mantleExitPending = true;
        return true;
    }

    private bool TryFindLedge(out Vector3 standPoint) {
        standPoint = default;
        var probe = _motor.TransientPosition
            - _wallNormal * (2f * _motor.Capsule.radius + LedgeProbeMargin)
            + Vector3.up * (_mantleMaxHeight + LedgeProbeMargin);
        var probeDistance = _mantleMaxHeight + LedgeProbeMargin - _mantleMinHeight;
        // A wall taller than our reach puts the probe inside it, so nothing is found.
        if (!Physics.Raycast(probe, Vector3.down, out var hit, probeDistance, _mantleLayers, QueryTriggerInteraction.Ignore)) return false;
        if (hit.normal.y < MinLedgeNormalY) return false;

        standPoint = hit.point + Vector3.up * StandLift;
        return _motor.CharacterOverlap(standPoint, _motor.TransientRotation, _overlapBuffer, _mantleLayers, QueryTriggerInteraction.Ignore) == 0;
    }

    // Rise beside the wall, then pull forward over the ledge.
    private Vector3 MantlePoint(float t) {
        var rise = Mathf.SmoothStep(0f, 1f, t / MantleRisePortion);
        var forward = Mathf.SmoothStep(0f, 1f, (t - MantleRisePortion) / (1f - MantleRisePortion));
        return new Vector3(
            Mathf.Lerp(_mantleStart.x, _mantleTarget.x, forward),
            Mathf.Lerp(_mantleStart.y, _mantleTarget.y, rise),
            Mathf.Lerp(_mantleStart.z, _mantleTarget.z, forward));
    }

    private bool UpdateWallCling(ref Vector3 velocity, float deltaTime) {
        var touched = _kickWallTouched;
        _kickWallTouched = false;

        if (IsGrounded) {
            _isWallClinging = false;
            _hasWallKicked = false;
            return false;
        }

        if (_isWallClinging && !touched) _isWallClinging = false;
        if (!_isWallClinging) {
            if (!touched) return false;
            _isWallClinging = true;
            _wallClingTimer = 0f;
            _isSliding = false;
        }
        FaceFor(-_kickWallNormal, _wallKickFaceTime);

        if (_jumpBufferTimer > 0f) {
            _jumpBufferTimer = 0f;
            _isWallClinging = false;
            _hasWallKicked = true;
            velocity = _kickWallNormal * (_wallKickAwaySpeed * ActionSpeed) + Vector3.up * GetJumpSpeed(_wallKickHeight);
            WallKicked?.Invoke();
            return true;
        }

        _wallClingTimer += deltaTime;
        var slideSpeed = _wallClingTimer < _wallClingTime ? _wallClingSlideSpeed : _wallSlideSpeed;
        velocity = Vector3.down * (slideSpeed * ActionSpeed) - _kickWallNormal * WallStickSpeed;
        return true;
    }

    private void TrySlide(ref Vector3 horizontalVelocity) {
        if (!IsCrouchHeld) return;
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

        // Landing into a slide follows the same speed rule as starting one.
        if (horizontalVelocity.magnitude < _slideMinSpeed) {
            _isSliding = false;
            return;
        }
        horizontalVelocity += horizontalVelocity.normalized * (_slideBoost * ActionSpeed);
    }

    private void UpdateSkid(Vector3 horizontalVelocity) {
        var speed = horizontalVelocity.magnitude;
        var isReversing = HasMoveInput && speed > SkidEndSpeed
            && Vector3.Angle(horizontalVelocity, _moveDirection) >= _skidInputAngle;

        if (_isSkidding) {
            if (!IsGrounded || !isReversing || _isSliding) _isSkidding = false;
            return;
        }
        _isSkidding = IsGrounded && !_isSliding && isReversing && speed >= _skidMinSpeed;
    }

    private void TryJump(ref float verticalSpeed, ref Vector3 horizontalVelocity, float deltaTime) {
        if (IsGrounded) {
            _airKicksUsed = 0;
            _coyoteTimer = _coyoteTime;
        } else {
            _coyoteTimer -= deltaTime;
        }

        if (_jumpBufferTimer <= 0f) return;
        _jumpBufferTimer -= deltaTime;

        if (_coyoteTimer > 0f) {
            _motor.ForceUnground();
            verticalSpeed = GetJumpSpeed(_jumpHeight * JumpHeightMultiplier);
            if (IsInHopWindow) horizontalVelocity *= 1f - _hopSpeedLoss;
            if (_isSliding) horizontalVelocity += horizontalVelocity.normalized * (_slideJumpBoost * ActionSpeed);
        } else if (_airKicksUsed < _airKicksPerJump) {
            // Stay buffered so it becomes a wall kick on contact.
            if (IsKickableWallAhead(horizontalVelocity)) return;

            verticalSpeed = GetJumpSpeed(_airKickHeight * JumpHeightMultiplier);
            _airKicksUsed++;
            var bodyForward = _motor.TransientRotation * Vector3.forward;
            var isBackflip = HasMoveInput && Vector3.Angle(bodyForward, _moveDirection) >= _backflipInputAngle;
            if (isBackflip) FaceFor(bodyForward, _backflipFaceTime);
            AirKicked?.Invoke(isBackflip);
        } else {
            return;
        }

        _jumpBufferTimer = 0f;
        _coyoteTimer = 0f;
    }

    // Reachable before the jump buffer runs out.
    private bool IsKickableWallAhead(Vector3 horizontalVelocity) {
        var direction = horizontalVelocity.sqrMagnitude > 0.01f ? horizontalVelocity.normalized : _moveDirection.normalized;
        if (direction.sqrMagnitude < 0.01f) return false;
        var center = _motor.TransientPosition + _motor.TransientRotation * _motor.Capsule.center;
        var reach = _motor.Capsule.radius + horizontalVelocity.magnitude * _jumpBufferTime;
        return Physics.Raycast(center, direction, reach, _wallKickLayers, QueryTriggerInteraction.Ignore);
    }

    private Vector3 GetHorizontalVelocity(Vector3 horizontalVelocity, float deltaTime) {
        var currentSpeed = horizontalVelocity.magnitude;
        if (!IsCrouchHeld || (IsGrounded && currentSpeed <= _crouchSpeed)) _isSliding = false;

        if (!IsGrounded) return ApplyAirAccel(horizontalVelocity, deltaTime);

        if (_isSliding) {
            var steered = HasMoveInput
                ? Vector3.RotateTowards(horizontalVelocity, _moveDirection, _slideSteerSpeed * Mathf.Deg2Rad * ActionSpeed * deltaTime, 0f)
                : horizontalVelocity;
            var slowdownPerSecond = _slideBoost / _slideBoostDecayTime * ActionSpeed * ActionSpeed;
            return Vector3.MoveTowards(steered, Vector3.zero, slowdownPerSecond * deltaTime);
        }

        var target = _moveDirection * GetMoveSpeed();
        var targetSpeed = target.magnitude;

        // Above target speed and still heading forward: steer, but let the extra speed drain slowly.
        var isKeepingMomentum = currentSpeed > targetSpeed && Vector3.Dot(horizontalVelocity, _moveDirection) > 0f;
        if (isKeepingMomentum) {
            var steered = Vector3.MoveTowards(horizontalVelocity, _moveDirection.normalized * currentSpeed, _groundAccel * ActionSpeed * ActionSpeed * deltaTime);
            var drain = IsInHopWindow ? 0f : _overSpeedDrain;
            return steered.normalized * Mathf.MoveTowards(currentSpeed, targetSpeed, drain * ActionSpeed * ActionSpeed * deltaTime);
        }

        var rate = targetSpeed < currentSpeed ? _groundFriction : _groundAccel;
        return Vector3.MoveTowards(horizontalVelocity, target, rate * ActionSpeed * ActionSpeed * deltaTime);
    }

    private Vector3 ApplyAirAccel(Vector3 horizontalVelocity, float deltaTime) {
        var speedAlongInput = Vector3.Dot(horizontalVelocity, _moveDirection);
        var add = Mathf.Clamp(GetMoveSpeed() - speedAlongInput, 0f, _airAccel * ActionSpeed * ActionSpeed * deltaTime);
        return horizontalVelocity + _moveDirection * add;
    }

    private float GetMoveSpeed() {
        if (IsCrouchHeld && IsGrounded) return _crouchSpeed * ActionSpeed;
        return (_isSprinting ? _sprintSpeed : _runSpeed) * ActionSpeed;
    }

    private float GetJumpSpeed(float height) => Mathf.Sqrt(2f * _gravity * height) * ActionSpeed;

    private float GetVerticalSpeed(float currentVerticalSpeed, float deltaTime) {
        if (IsGrounded) return 0f;
        return currentVerticalSpeed - _gravity * ActionSpeed * ActionSpeed * GetGravityMultiplier(currentVerticalSpeed) * deltaTime;
    }

    private float GetGravityMultiplier(float verticalSpeed) {
        if (Mathf.Abs(verticalSpeed) < _apexThreshold * ActionSpeed) return _apexGravityMultiplier;
        return verticalSpeed < 0f ? _fallGravityMultiplier : 1f;
    }

    private void SetCapsuleHeight(float height) {
        _motor.SetCapsuleDimensions(_motor.Capsule.radius, height, height * 0.5f);
    }

    private void FaceFor(Vector3 direction, float seconds) {
        _faceDirection = direction;
        _faceTimer = seconds;
    }

    // Off while mantling so the ledge corner can't snag the capsule.
    public bool IsColliderValidForCollisions(Collider coll) => !_isMantling;

    public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) {
        if (Mathf.Abs(hitNormal.y) > MaxWallNormalY) return;
        var normal = Vector3.ProjectOnPlane(hitNormal, Vector3.up).normalized;
        if (_dashRemaining > 0f && Vector3.Dot(_dashDirection, normal) < -0.5f) _dashRemaining = 0f;
        _wallTouched = true;
        _wallNormal = normal;
        if ((_wallKickLayers.value & (1 << hitCollider.gameObject.layer)) == 0) return;
        _kickWallTouched = true;
        _kickWallNormal = normal;
    }

    public void PostGroundingUpdate(float deltaTime) { }
    public void AfterCharacterUpdate(float deltaTime) { }
    public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) { }
    public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport) { }
    public void OnDiscreteCollisionDetected(Collider hitCollider) { }
}
