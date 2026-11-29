using UnityEngine;
using UnityEngine.InputSystem;

namespace LevelPrototype
{
    public class PlayerController : MonoBehaviour
    {
        public float moveSpeed = 5f;
        public float turnSpeed = 12f;

        private Rigidbody rb;
        private Transform cam;

        void Start()
        {
            rb = GetComponent<Rigidbody>();
            rb.freezeRotation = true;
            cam = Camera.main.transform;
        }

        void FixedUpdate()
        {
            Vector2 input = Vector2.zero;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1;
            }
            input = Vector2.ClampMagnitude(input, 1f);

            // Move relative to where the camera is facing
            Vector3 forward = cam.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = cam.right;
            right.y = 0f;
            right.Normalize();

            Vector3 move = right * input.x + forward * input.y;

            // Walk, keeping gravity's vertical speed
            Vector3 vel = move * moveSpeed;
            vel.y = rb.linearVelocity.y;
            rb.linearVelocity = vel;

            // Turn to face the direction of travel
            if (move.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(move);
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, turnSpeed * Time.fixedDeltaTime));
            }
        }
    }
}
