using UnityEngine;

namespace LuminaryMaze
{
    public sealed class FollowCamera : MonoBehaviour
    {
        public Transform target;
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

            float movement = runner ? runner.moveSpeed : 0f;
            bool dodging = runner && runner.IsDodging;
            float intensity = dodging ? 1.6f : 1f;
            phase += Time.deltaTime * (dodging ? 13f : 5f);
            Vector3 sway = Vector3.up * (Mathf.Sin(phase) * movementSway * intensity);
            desired += sway;
            float followSmooth = dodging ? smooth * .72f : smooth;
            transform.position = Vector3.SmoothDamp(transform.position, desired,
                ref followVelocity, 1f / Mathf.Max(1f, followSmooth));

            Vector3 lookTarget = target.position + Vector3.up * 1.2f;
            Quaternion targetRotation = Quaternion.LookRotation(lookTarget - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation,
                1f - Mathf.Exp(-smooth * Time.deltaTime));

            if (viewCamera)
            {
                float targetFov = baseFov + (dodging ? speedFov : 0f);
                viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, targetFov,
                    1f - Mathf.Exp(-5f * Time.deltaTime));
            }
        }
    }
}
