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
        [Range(.02f,.3f)] public float inputSmoothing = .075f;
        [Range(.05f,.3f)] public float jumpBufferDuration = .14f;
        [Range(.05f,.25f)] public float coyoteTime = .12f;
        public Transform lantern;

        CharacterController cc;
        Vector3 vertical;
        Vector3 dodgeDirection;
        bool jumpQueued;
        Vector2 smoothedMove;
        Vector2 moveVelocity;
        float jumpBufferUntil = -1f;
        float lastGroundedAt = -10f;
        float dodgeTimer;
        float dodgeReadyAt;

        public bool IsDodging => dodgeTimer > 0f;

        void Awake() { cc = GetComponent<CharacterController>(); }

        void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != RunState.Playing) return;

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            bool dodgeRequested = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
            float touchDodgeSide = 1f;
            bool touchDodgeActive = false;
            if (TouchInput.Instance != null)
            {
                h += TouchInput.Instance.Move.x;
                v += TouchInput.Instance.Move.y;
                jumpQueued |= TouchInput.Instance.ConsumeJump();
                bool touchDodge = TouchInput.Instance.ConsumeDodge();
                dodgeRequested |= touchDodge;
                touchDodgeActive = touchDodge;
                if (touchDodge) touchDodgeSide = TouchInput.Instance.ConsumeDodgeSide();
            }

            Vector2 targetMove = Vector2.ClampMagnitude(new Vector2(h, v), 1f);
            smoothedMove = Vector2.SmoothDamp(smoothedMove, targetMove, ref moveVelocity, inputSmoothing);
            Vector3 move = transform.right * smoothedMove.x + transform.forward * smoothedMove.y;
            if (move.sqrMagnitude > .01f)
            {
                Quaternion target = Quaternion.LookRotation(move.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
            }

            if (dodgeRequested && Time.time >= dodgeReadyAt)
            {
                float side = touchDodgeActive
                    ? touchDodgeSide
                    : Mathf.Abs(h) > .1f ? Mathf.Sign(h) : 1f;
                dodgeDirection = transform.right * side;
                dodgeTimer = dodgeDuration;
                dodgeReadyAt = Time.time + dodgeCooldown;
            }

            if (jumpQueued)
            {
                jumpBufferUntil = Time.time + jumpBufferDuration;
                jumpQueued = false;
            }
            if (cc.isGrounded)
            {
                lastGroundedAt = Time.time;
                if (vertical.y < 0f) vertical.y = -2f;
            }
            bool jumpBuffered = Time.time <= jumpBufferUntil;
            bool canCoyoteJump = Time.time - lastGroundedAt <= coyoteTime;
            if (jumpBuffered && (cc.isGrounded || canCoyoteJump))
            {
                vertical.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                jumpBufferUntil = -1f;
                lastGroundedAt = -10f;
            }
            vertical.y += gravity * Time.deltaTime;

            Vector3 horizontal = move.normalized * moveSpeed;
            if (IsDodging)
            {
                horizontal = dodgeDirection * dodgeSpeed;
                dodgeTimer = Mathf.Max(0f, dodgeTimer - Time.deltaTime);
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