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
        Renderer[] glowRenderers;
        MaterialPropertyBlock glowProperties;
        Color baseEmission = Color.white;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            glowRenderers = GetComponentsInChildren<Renderer>(true);
            glowProperties = new MaterialPropertyBlock();
            foreach (var item in glowRenderers)
            {
                if (item && item.sharedMaterial && item.sharedMaterial.HasProperty(EmissionColor))
                {
                    baseEmission = item.sharedMaterial.GetColor(EmissionColor);
                    break;
                }
            }
        }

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
            float glow = .82f + .32f * Mathf.Sin(phase * .85f);
            foreach (var item in glowRenderers)
            {
                if (!item) continue;
                item.GetPropertyBlock(glowProperties);
                glowProperties.SetColor(EmissionColor, baseEmission * glow);
                item.SetPropertyBlock(glowProperties);
            }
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