using System.Collections.Generic;
using UnityEngine;

namespace LuminaryMaze
{
    public sealed class TransientParticleBurst : MonoBehaviour
    {
        static readonly Queue<ParticleSystem> Pool = new Queue<ParticleSystem>(12);
        const int MaxPoolSize = 12;
        static readonly ParticleSystem.Burst[] SingleBurst = { new ParticleSystem.Burst(0f, 1) };
        ParticleSystem particles;
        bool isPooled;

        void Awake()
        {
            particles = GetComponent<ParticleSystem>();
        }

        public static void Spawn(Vector3 position, Color first, Color second, int count,
            float duration, Vector2 lifetime, Vector2 speed, Vector2 size,
            float gravity, ParticleSystemShapeType shapeType, float radius, Vector3 shapeRotation)
        {
            ParticleSystem system = null;
            while (Pool.Count > 0 && !system) system = Pool.Dequeue();
            if (!system) system = Create();
            if (!system) return;
            system.gameObject.SetActive(true);
            var pooledBurst = system.GetComponent<TransientParticleBurst>();
            if (pooledBurst) pooledBurst.isPooled = false;
            system.transform.position = position;
            system.transform.rotation = Quaternion.identity;
            system.Clear(true);

            var main = system.main;
            main.duration = duration;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(first, second);
            main.gravityModifier = gravity;
            main.stopAction = ParticleSystemStopAction.Callback;

            var emission = system.emission;
            emission.rateOverTime = 0f;
            SingleBurst[0].count = (short)Mathf.Clamp(count, 1, short.MaxValue);
            emission.SetBursts(SingleBurst);

            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = shapeType;
            shape.radius = radius;
            shape.rotation = shapeRotation;

            var renderer = system.GetComponent<ParticleSystemRenderer>();
            if (renderer) renderer.renderMode = ParticleSystemRenderMode.Billboard;
            system.Play(true);
        }

        static ParticleSystem Create()
        {
            var go = new GameObject("PooledTransientParticles");
            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.stopAction = ParticleSystemStopAction.Callback;
            go.AddComponent<TransientParticleBurst>();
            return system;
        }

        void OnParticleSystemStopped()
        {
            if (isPooled) return;
            if (!particles) particles = GetComponent<ParticleSystem>();
            if (!particles) return;
            if (Pool.Count >= MaxPoolSize)
            {
                Destroy(gameObject);
                return;
            }
            isPooled = true;
            gameObject.SetActive(false);
            Pool.Enqueue(particles);
        }
    }
}