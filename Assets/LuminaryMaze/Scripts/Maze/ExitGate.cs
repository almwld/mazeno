using UnityEngine;

namespace LuminaryMaze
{
    public sealed class ExitGate : MonoBehaviour
    {
        [Header("Gate animation")]
        public float pulseSpeed = 2.2f;
        public float openSpeed = 2.8f;
        public float slideDistance = 1.35f;
        public float archLift = 2.1f;

        Transform leftPillar;
        Transform rightPillar;
        Transform arch;
        Vector3 leftClosed;
        Vector3 rightClosed;
        Vector3 archClosed;
        Renderer[] gateRenderers;
        MaterialPropertyBlock properties;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        bool opened;
        bool unlockBurstPlayed;

        void Awake()
        {
            leftPillar = transform.Find("LeftPillar");
            rightPillar = transform.Find("RightPillar");
            arch = transform.Find("Arch");
            if (leftPillar) leftClosed = leftPillar.localPosition;
            if (rightPillar) rightClosed = rightPillar.localPosition;
            if (arch) archClosed = arch.localPosition;
            gateRenderers = GetComponentsInChildren<Renderer>(true);
            properties = new MaterialPropertyBlock();
        }

        void Update()
        {
            var game = GameManager.Instance;
            bool unlocked = game != null && game.ExitUnlocked;
            if (unlocked)
            {
                if (!unlockBurstPlayed)
                {
                    unlockBurstPlayed = true;
                    SpawnUnlockBurst();
                }
                opened = true;
                float amount = 1f - Mathf.Exp(-openSpeed * Time.deltaTime);
                if (leftPillar) leftPillar.localPosition = Vector3.Lerp(leftPillar.localPosition, leftClosed + Vector3.left * slideDistance, amount);
                if (rightPillar) rightPillar.localPosition = Vector3.Lerp(rightPillar.localPosition, rightClosed + Vector3.right * slideDistance, amount);
                if (arch) arch.localPosition = Vector3.Lerp(arch.localPosition, archClosed + Vector3.up * archLift, amount);
                SetGlow(Color.cyan * 2.4f);
            }
            else if (!opened)
            {
                float pulse = .75f + .35f * Mathf.Sin(Time.time * pulseSpeed);
                SetGlow(new Color(.55f, .18f, 1f) * pulse * 1.8f);
            }
        }

        void SpawnUnlockBurst()
        {
            var burstObject = new GameObject("PortalUnlockBurst");
            burstObject.transform.position = transform.position + Vector3.up * 1.2f;
            var particles = burstObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.duration = .8f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.45f, .95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(.06f, .16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.25f, 1f, .9f), new Color(.45f, .7f, 1f));
            main.gravityModifier = -.25f;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 42) });
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = .8f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            particles.Play();
            Destroy(burstObject, 2f);
        }

        void SetGlow(Color color)
        {
            if (gateRenderers == null) return;
            foreach (var renderer in gateRenderers)
            {
                if (!renderer) continue;
                renderer.GetPropertyBlock(properties);
                properties.SetColor(EmissionColor, color);
                renderer.SetPropertyBlock(properties);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.GetComponentInParent<RunnerController>()) return;
            var game = GameManager.Instance;
            if (game == null || game.State != RunState.Playing || !game.ExitUnlocked) return;
            game.End(true);
        }
    }
}