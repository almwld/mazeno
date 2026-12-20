using UnityEngine;

namespace LuminaryMaze
{
    public sealed class GemPickup : MonoBehaviour
    {
        public int points = 10;
        public float spin = 90f;
        public float bob = .2f;
        public float pulseAmount = .08f;
        public float pulseSpeed = 3f;
        public AudioClip pickupSound;

        Vector3 origin;
        Vector3 baseScale;
        bool collected;

        void Start()
        {
            origin = transform.position;
            baseScale = transform.localScale;
        }

        void Update()
        {
            if (collected) return;
            float phase = Time.time * pulseSpeed;
            transform.Rotate(Vector3.up, spin * Time.deltaTime, Space.World);
            transform.position = origin + Vector3.up * (Mathf.Sin(phase * .7f) * bob);
            float pulse = 1f + Mathf.Sin(phase) * pulseAmount;
            transform.localScale = baseScale * pulse;
        }

        void OnTriggerEnter(Collider other)
        {
            if (collected || !other.GetComponentInParent<RunnerController>()) return;
            var game = GameManager.Instance;
            if (game == null || game.State != RunState.Playing) return;

            collected = true;
            game.AddGem(points);
            if (pickupSound) AudioSource.PlayClipAtPoint(pickupSound, transform.position, .65f);
            Destroy(gameObject);
        }
    }
}