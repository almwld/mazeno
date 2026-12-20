using UnityEngine;

namespace LuminaryMaze
{
    public sealed class ProceduralCharacterAnimator : MonoBehaviour
    {
        public Transform root;
        public Transform torso;
        public Transform head;
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;
        public RunnerController runner;
        public GuardianChase guardian;
        [Range(1f, 14f)] public float strideSpeed = 8f;
        [Range(5f, 55f)] public float strideAngle = 28f;
        [Range(0f, .18f)] public float bounce = .055f;

        Vector3 rootPosition;
        Quaternion torsoRotation;
        Quaternion headRotation;
        float phase;
        bool wasGrounded;
        float landingPulse;

        void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            if (!root) root = transform;
            if (!runner) runner = GetComponentInParent<RunnerController>();
            if (!guardian) guardian = GetComponentInParent<GuardianChase>();
            rootPosition = root.localPosition;
            if (torso) torsoRotation = torso.localRotation;
            if (head) headRotation = head.localRotation;
            wasGrounded = !runner || runner.IsGrounded;
        }

        void Update()
        {
            bool playing = GameManager.Instance && GameManager.Instance.State == RunState.Playing;
            bool playerActive = runner && playing;
            bool guardianActive = guardian && playing;
            float movement = playerActive ? Mathf.Clamp01(runner.IsDodging ? 1f : runner.MotionAmount) :
                guardianActive ? (guardian.IsChasing ? 1f : .08f) : 0f;
            bool moving = movement > .05f;
            bool grounded = !playerActive || runner.IsGrounded;
            bool airborne = playerActive && !grounded;
            bool dodging = playerActive && runner.IsDodging;
            bool guardianAttack = guardianActive && guardian.IsAttacking;
            bool guardianSearching = guardianActive && guardian.IsSearching;
            float attackProgress = guardianAttack ? guardian.AttackProgress : 0f;

            if (playerActive && grounded && !wasGrounded)
                landingPulse = 1f;
            landingPulse = Mathf.MoveTowards(landingPulse, 0f, Time.deltaTime * 4.5f);
            wasGrounded = grounded;

            phase += Time.deltaTime * (moving ? strideSpeed * (1f + movement) : 2f);
            float swing = moving ? Mathf.Sin(phase) * strideAngle * movement : 0f;
            float idle = Mathf.Sin(phase * .55f) * 2.2f;
            float jumpTuck = airborne ? Mathf.Clamp01(Mathf.Abs(runner.VerticalSpeed) / 8f) : 0f;
            float landingBend = landingPulse * 17f;

            if (leftLeg)
                SetBone(leftLeg, Quaternion.Euler(airborne ? -24f * jumpTuck : swing, 0f, 0f));
            if (rightLeg)
                SetBone(rightLeg, Quaternion.Euler(airborne ? -24f * jumpTuck : -swing, 0f, 0f));
            if (leftArm)
                SetBone(leftArm, Quaternion.Euler(
                    airborne ? -42f * jumpTuck : dodging ? -18f : guardianAttack ? Mathf.Lerp(-72f, 58f, attackProgress) : guardianSearching ? -swing * .45f - 12f : -swing * .8f,
                    0f, dodging ? -24f : guardianAttack ? -12f : guardianSearching ? -18f : -idle));
            if (rightArm)
                SetBone(rightArm, Quaternion.Euler(
                    airborne ? -42f * jumpTuck : dodging ? -18f : guardianAttack ? Mathf.Lerp(-72f, 58f, attackProgress) : guardianSearching ? swing * .45f - 12f : swing * .8f,
                    0f, dodging ? 24f : guardianAttack ? 12f : guardianSearching ? 18f : idle));

            if (torso)
            {
                float pitch = airborne ? -8f * jumpTuck : landingBend;
                if (guardianAttack) pitch = Mathf.Lerp(-16f, 24f, attackProgress);
                if (dodging) pitch = -13f;
                else if (moving && !airborne) pitch += 4f;
                float roll = dodging ? -10f : guardianAttack ? Mathf.Lerp(0f, 5f, attackProgress) : guardianSearching ? Mathf.Sin(phase * .7f) * 5f : Mathf.Sin(phase) * (moving ? 2.5f : 0f);
                torso.localRotation = Quaternion.Slerp(torso.localRotation,
                    torsoRotation * Quaternion.Euler(pitch, 0f, roll),
                    1f - Mathf.Exp(-12f * Time.deltaTime));
            }
            if (head)
            {
                float lookDown = airborne && runner.VerticalSpeed < 0f ? 5f : 0f;
                float searchScan = guardianSearching ? Mathf.Sin(phase * .8f) * 22f : 0f;
                head.localRotation = Quaternion.Slerp(head.localRotation,
                    headRotation * Quaternion.Euler(idle * .45f + lookDown,
                        searchScan + Mathf.Sin(phase * .35f) * 3f, 0f),
                    1f - Mathf.Exp(-7f * Time.deltaTime));
            }
            if (root)
            {
                float lift = playerActive
                    ? grounded && moving ? Mathf.Abs(Mathf.Sin(phase)) * bounce : 0f
                    : moving ? Mathf.Abs(Mathf.Sin(phase)) * bounce : Mathf.Sin(phase) * .012f;
                float compression = landingPulse * .045f;
                Vector3 target = rootPosition + Vector3.up * (lift - compression);
                root.localPosition = Vector3.Lerp(root.localPosition, target,
                    1f - Mathf.Exp(-14f * Time.deltaTime));
            }
        }

        static void SetBone(Transform bone, Quaternion target)
        {
            if (!bone) return;
            bone.localRotation = Quaternion.Slerp(bone.localRotation, target,
                1f - Mathf.Exp(-14f * Time.deltaTime));
        }
    }
}