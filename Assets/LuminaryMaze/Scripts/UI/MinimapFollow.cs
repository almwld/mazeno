using UnityEngine;

namespace LuminaryMaze
{
    public sealed class MinimapFollow : MonoBehaviour
    {
        public Transform target;
        public float height = 48f;
        public float followSharpness = 12f;

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = new Vector3(target.position.x, height, target.position.z);
            transform.position = Vector3.Lerp(transform.position, desired, followSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }
}
