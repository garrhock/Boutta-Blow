using UnityEngine;

namespace Game.Movement {
    public class PlayerAnimator : MonoBehaviour {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int VerticalSpeedId = Animator.StringToHash("VerticalSpeed");
        private static readonly int GroundedId = Animator.StringToHash("Grounded");
        private static readonly int HasMoveInputId = Animator.StringToHash("HasMoveInput");
        private static readonly int CrouchingId = Animator.StringToHash("Crouching");
        private static readonly int SlidingId = Animator.StringToHash("Sliding");
        private static readonly int SkiddingId = Animator.StringToHash("Skidding");
        private static readonly int AirJumpedId = Animator.StringToHash("AirJumped");
        private static readonly int WallClingingId = Animator.StringToHash("WallClinging");
        private static readonly int MantlingId = Animator.StringToHash("Mantling");
        private static readonly int DoubleJumpId = Animator.StringToHash("DoubleJump");
        private static readonly int BackFlipId = Animator.StringToHash("BackFlip");
        private static readonly int WallKickId = Animator.StringToHash("WallKick");

        [SerializeField] private PlayerController _controller;
        [SerializeField] private Animator _animator;

        private Vector3 _modelBasePosition;
        private HumanoidRagdoll _ragdoll;

        internal Vector3 RagdollCameraAnchor => _ragdoll.InterpolatedHipsPosition;

        private void Awake() => _modelBasePosition = _animator.transform.localPosition;

        public bool TryStartRagdoll(Collider playerCollider, Vector3 velocity) {
            if (!_animator.isHuman || _animator.GetBoneTransform(HumanBodyBones.Hips) == null) return false;

            _ragdoll = new HumanoidRagdoll(_animator, playerCollider, velocity, transform.forward);
            return true;
        }

        public Vector3 StopRagdoll() {
            var hipsPosition = _ragdoll.HipsPosition;
            _ragdoll.Stop();
            _ragdoll = null;
            return hipsPosition;
        }

        private void OnEnable() {
            _controller.AirKicked += OnAirKicked;
            _controller.WallKicked += OnWallKicked;
        }

        private void OnDisable() {
            _controller.AirKicked -= OnAirKicked;
            _controller.WallKicked -= OnWallKicked;
        }

        private void OnAirKicked(bool isBackflip) => _animator.SetTrigger(isBackflip ? BackFlipId : DoubleJumpId);
        private void OnWallKicked() => _animator.SetTrigger(WallKickId);

        private void Update() {
            if (_ragdoll != null) return;

            _animator.speed = _controller.ActionSpeed;
            var velocity = _controller.Velocity;
            _animator.SetFloat(SpeedId, new Vector3(velocity.x, 0f, velocity.z).magnitude);
            _animator.SetFloat(VerticalSpeedId, velocity.y);
            _animator.SetBool(GroundedId, _controller.IsGrounded);
            _animator.SetBool(HasMoveInputId, _controller.HasMoveInput);
            _animator.SetBool(CrouchingId, _controller.IsCrouching);
            _animator.SetBool(SlidingId, _controller.IsSliding);
            _animator.SetBool(SkiddingId, _controller.IsSkidding);
            _animator.SetBool(AirJumpedId, _controller.HasUsedAirMove);
            _animator.SetBool(WallClingingId, _controller.IsWallClinging);
            _animator.SetBool(MantlingId, _controller.IsMantling);
        }

        // The climb clip's origin is its ledge; lift the model so that sits on the real ledge.
        private void LateUpdate() {
            if (_ragdoll != null) {
                _ragdoll.ApplyPose();
                return;
            }

            var lift = _controller.IsMantling ? Mathf.Max(0f, _controller.MantleLedgeY - transform.position.y) : 0f;
            _animator.transform.localPosition = _modelBasePosition + Vector3.up * lift;
        }
    }
}
