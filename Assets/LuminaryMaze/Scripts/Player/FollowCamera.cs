using UnityEngine;

namespace LuminaryMaze
{
    public sealed class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public GuardianChase guardian;
        public Vector3 offset = new Vector3(0f, 4.2f, -6.5f);
        public float smooth = 8f;
        public LayerMask obstructionMask = ~0;
        public float radius = .22f;
        [Range(0f, 8f)] public float speedFov = 2.2f;
        [Range(0f, .15f)] public float movementSway = .025f;

        Vector3 followVelocity;
        RunnerController runner;
        Camera viewCamera;
        float baseFov;
        float phase;

        void Awake()
        {
            viewCamera = GetComponent<Camera>();
            if (viewCamera) baseFov = viewCamera.fieldOfView;
            if (target) runner = target.GetComponent<RunnerController>();
            if (!guardian) guardian = FindFirstObjectByType<GuardianChase>();
        }

        void LateUpdate()
        {
            if (!target) return;
            if (!runner) runner = target.GetComponent<RunnerController>();

            Vector3 desired = target.TransformPoint(offset);
            Vector3 direction = desired - target.position;
            float distance = direction.magnitude;
            if (distance > .001f && Physics.SphereCast(target.position + Vector3.up * 1.4f,
                radius, direction.normalized, out RaycastHit hit, distance,
                obstructionMask, QueryTriggerInteraction.Ignore))
                desired = hit.point - direction.normalized * .25f;

            float movement = runner ? runner.MotionAmount : 0f;
            bool dodging = runner && runner.IsDodging;
            float threat = guardian && guardian.IsChasing
                ? 1f - Mathf.Clamp01(Vector3.Distance(target.position, guardian.transform.position) /
                    Mathf.Max(.1f, guardian.detectRange * 1.6f))
                : 0f;
            float intensity = dodging ? 1.6f : Mathf.Lerp(.25f, 1f, movement);
            phase += Time.deltaTime * (dodging ? 13f : 5f + threat * 2f);
            Vector3 sway = Vector3.up * (Mathf.Sin(phase) * movementSway * intensity);
            sway += target.right * (Mathf.Sin(phase * 1.7f) * .018f * threat);
            desired += sway;
            float followSmooth = dodging ? smooth * .72f : smooth * (1f + threat * .12f);
            transform.position = Vector3.SmoothDamp(transform.position, desired,
                ref followVelocity, 1f / Mathf.Max(1f, followSmooth));

            Vector3 lookTarget = target.position + Vector3.up * 1.2f;
            Quaternion targetRotation = Quaternion.LookRotation(lookTarget - transform.position);
            targetRotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(phase * 1.3f) * threat * .35f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation,
                1f - Mathf.Exp(-smooth * Time.deltaTime));

            if (viewCamera)
            {
                float targetFov = baseFov + (dodging ? speedFov : 0f) + threat * .9f;
                viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, targetFov,
                    1f - Mathf.Exp(-5f * Time.deltaTime));
            }
        }
    }
}
