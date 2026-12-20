using UnityEngine;

namespace LuminaryMaze
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class RunnerController : MonoBehaviour
    {
        public float moveSpeed = 5.5f;
        public float turnSpeed = 10f;
        public float jumpHeight = 1.5f;
        public float gravity = -22f;
        public float dodgeSpeed = 10f;
        public float dodgeDuration = .22f;
        public float dodgeCooldown = .75f;
        public Transform lantern;

        CharacterController cc;
        Vector3 vertical;
        Vector3 dodgeDirection;
        bool jumpQueued;
        float dodgeTimer;
        float dodgeReadyAt;

        void Awake() { cc = GetComponent<CharacterController>(); }

        void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != RunState.Playing) return;

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            bool dodgeRequested = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
            if (TouchInput.Instance != null)
            {
                h += TouchInput.Instance.Move.x;
                v += TouchInput.Instance.Move.y;
                jumpQueued |= TouchInput.Instance.ConsumeJump();
                dodgeRequested |= TouchInput.Instance.ConsumeDodge();
            }

            Vector3 move = transform.forward * Mathf.Max(0f, v) + transform.right * h;
            if (move.sqrMagnitude > 1f) move.Normalize();
            if (move.sqrMagnitude > .01f)
            {
                Quaternion target = Quaternion.LookRotation(move.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
            }

            if (dodgeRequested && Time.time >= dodgeReadyAt)
            {
                float side = Mathf.Abs(h) > .1f ? Mathf.Sign(h) : 1f;
                dodgeDirection = transform.right * side;
                dodgeTimer = dodgeDuration;
                dodgeReadyAt = Time.time + dodgeCooldown;
            }

            if (cc.isGrounded && vertical.y < 0f) vertical.y = -2f;
            if (jumpQueued && cc.isGrounded) vertical.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpQueued = false;
            vertical.y += gravity * Time.deltaTime;

            Vector3 horizontal = move.normalized * moveSpeed;
            if (dodgeTimer > 0f)
            {
                horizontal = dodgeDirection * dodgeSpeed;
                dodgeTimer -= Time.deltaTime;
            }
            cc.Move((horizontal + vertical) * Time.deltaTime);
        }

        public void QueueJump() { jumpQueued = true; }
        public void QueueDodge()
        {
            if (Time.time < dodgeReadyAt) return;
            dodgeDirection = transform.right;
            dodgeTimer = dodgeDuration;
            dodgeReadyAt = Time.time + dodgeCooldown;
        }
    }
}
