using UnityEngine;

namespace Game.Movement {
    public class PlayerAnimator : MonoBehaviour {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int VerticalSpeedId = Animator.StringToHash("VerticalSpeed");
        private static readonly int GroundedId = Animator.StringToHash("Grounded");
        private static readonly int SlidingId = Animator.StringToHash("Sliding");
        private static readonly int CrouchingId = Animator.StringToHash("Crouching");
        private static readonly int HasMoveInputId = Animator.StringToHash("HasMoveInput");
        private static readonly int SkiddingId = Animator.StringToHash("Skidding");
        private static readonly int AirJumpedId = Animator.StringToHash("AirJumped");
        private static readonly int DoubleJumpId = Animator.StringToHash("DoubleJump");

        [SerializeField] private PlayerController _controller;
        [SerializeField] private Animator _animator;

        private void OnEnable() => _controller.DoubleJumped += OnDoubleJumped;
        private void OnDisable() => _controller.DoubleJumped -= OnDoubleJumped;

        private void OnDoubleJumped() => _animator.SetTrigger(DoubleJumpId);

        private void Update() {
            var velocity = _controller.Velocity;
            _animator.SetFloat(SpeedId, new Vector3(velocity.x, 0f, velocity.z).magnitude);
            _animator.SetFloat(VerticalSpeedId, velocity.y);
            _animator.SetBool(GroundedId, _controller.IsGrounded);
            _animator.SetBool(SlidingId, _controller.IsSliding);
            _animator.SetBool(CrouchingId, _controller.IsCrouching);
            _animator.SetBool(HasMoveInputId, _controller.HasMoveInput);
            _animator.SetBool(SkiddingId, _controller.IsSkidding);
            _animator.SetBool(AirJumpedId, _controller.HasDoubleJumped);
        }
    }
}
