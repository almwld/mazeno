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
        public Transform visualRoot;
        [Range(0f, .2f)] public float runBob = .055f;
        [Range(0f, 15f)] public float runLean = 7f;

        CharacterController cc;
        Vector3 visualBasePosition;
        Quaternion visualBaseRotation;
        float motionPhase;
        Vector3 vertical;
        Vector3 dodgeDirection;
        bool jumpQueued;
        Vector2 smoothedMove;
        Vector2 moveVelocity;
        bool hasProceduralRig;
        float jumpBufferUntil = -1f;
        float lastGroundedAt = -10f;
        float dodgeTimer;
        float dodgeReadyAt;

        public bool IsDodging => dodgeTimer > 0f;
        public float MotionAmount => Mathf.Clamp01(smoothedMove.magnitude);
        public bool IsGrounded => cc != null && cc.isGrounded;
        public float VerticalSpeed => vertical.y;
        public Vector3 CurrentHeading => IsDodging ? dodgeDirection.normalized :
            smoothedMove.sqrMagnitude > .01f
                ? (transform.right * smoothedMove.x + transform.forward * smoothedMove.y).normalized
                : transform.forward;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            hasProceduralRig = GetComponent<ProceduralCharacterAnimator>() != null;
            if (!visualRoot)
            {
                var renderers = GetComponentsInChildren<Renderer>(true);
                foreach (var item in renderers)
                    if (item && item.transform != transform) { visualRoot = item.transform; break; }
            }
            if (visualRoot)
            {
                visualBasePosition = visualRoot.localPosition;
                visualBaseRotation = visualRoot.localRotation;
            }
        }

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
            if (!hasProceduralRig)
                UpdateVisualMotion(smoothedMove.magnitude, cc.isGrounded && !IsDodging);
        }

        void UpdateVisualMotion(float movement, bool grounded)
        {
            if (!visualRoot) return;
            float speedFactor = Mathf.Clamp01(movement + (IsDodging ? .8f : 0f));
            motionPhase += Time.deltaTime * Mathf.Lerp(3f, 13f, speedFactor);
            float bob = grounded ? Mathf.Abs(Mathf.Sin(motionPhase)) * runBob * speedFactor : 0f;
            float lean = -smoothedMove.x * runLean - (IsDodging ? 12f : 0f);
            Vector3 targetPosition = visualBasePosition + Vector3.up * bob;
            Quaternion targetRotation = visualBaseRotation * Quaternion.Euler(0f, 0f, lean);
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, targetPosition, Time.deltaTime * 12f);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRotation, Time.deltaTime * 10f);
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