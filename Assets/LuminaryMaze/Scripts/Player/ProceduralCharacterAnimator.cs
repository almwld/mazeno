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
        }

        void Update()
        {
            bool playerActive = runner && GameManager.Instance &&
                GameManager.Instance.State == RunState.Playing;
            bool guardianActive = guardian && GameManager.Instance &&
                GameManager.Instance.State == RunState.Playing;
            float movement = playerActive ? Mathf.Clamp01(runner.IsDodging ? 1f : runner.moveSpeed / 7f) :
                guardianActive ? Mathf.Clamp01(guardian.speed / 5f) : 0f;
            bool moving = movement > .05f;
            phase += Time.deltaTime * (moving ? strideSpeed * (1f + movement) : 2f);

            float swing = moving ? Mathf.Sin(phase) * strideAngle * movement : 0f;
            float idle = Mathf.Sin(phase * .55f) * 2.2f;
            if (leftLeg) SetBone(leftLeg, Quaternion.Euler(swing, 0f, 0f));
            if (rightLeg) SetBone(rightLeg, Quaternion.Euler(-swing, 0f, 0f));
            if (leftArm) SetBone(leftArm, Quaternion.Euler(-swing * .8f, 0f, -idle));
            if (rightArm) SetBone(rightArm, Quaternion.Euler(swing * .8f, 0f, idle));
            if (torso)
            {
                float lean = playerActive && runner.IsDodging ? -13f : moving ? 4f : 0f;
                torso.localRotation = Quaternion.Slerp(torso.localRotation,
                    torsoRotation * Quaternion.Euler(lean, 0f, Mathf.Sin(phase) * (moving ? 2.5f : 0f)),
                    1f - Mathf.Exp(-12f * Time.deltaTime));
            }
            if (head)
                head.localRotation = Quaternion.Slerp(head.localRotation,
                    headRotation * Quaternion.Euler(idle * .45f, Mathf.Sin(phase * .35f) * 3f, 0f),
                    1f - Mathf.Exp(-7f * Time.deltaTime));
            if (root)
            {
                float lift = moving ? Mathf.Abs(Mathf.Sin(phase)) * bounce : Mathf.Sin(phase) * .012f;
                root.localPosition = Vector3.Lerp(root.localPosition, rootPosition + Vector3.up * lift,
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
