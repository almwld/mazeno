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
            SpawnPickupBurst();
            foreach (var item in glowRenderers) if (item) item.enabled = false;
            var colliders = GetComponentsInChildren<Collider>(true);
            foreach (var item in colliders) item.enabled = false;
            Destroy(gameObject, .12f);
        }
        void SpawnPickupBurst()
        {
            var burstObject = new GameObject("GemPickupBurst");
            burstObject.transform.position = transform.position;
            var particles = burstObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.duration = .45f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.28f, .62f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(.045f, .11f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.25f, .95f, 1f), new Color(.8f, .55f, 1f));
            main.gravityModifier = -.12f;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .18f;
            var renderer = burstObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            particles.Play();
            Destroy(burstObject, 1.2f);
        }
    }
}