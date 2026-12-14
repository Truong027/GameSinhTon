using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public enum ImpactVfxKind
    {
        WoodChips = 0,
        StoneSparks = 1,
        FoliageBurst = 2,
        HitBlood = 3,
        TreeFallDust = 4
    }

    public sealed class ImpactVfxManager : MonoBehaviour
    {
        private struct ActiveBurst
        {
            public ParticleSystem ps;
            public float releaseAt;
        }

        private ComponentPool<ParticleSystem> _pool;
        private readonly List<ActiveBurst> _active = new List<ActiveBurst>(16);

        private void Awake()
        {
            var templateGo = new GameObject("PooledImpactVfx");
            templateGo.transform.SetParent(transform, false);
            ParticleSystem ps = templateGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = 0.45f;
            main.startSpeed = 4.2f;
            main.startSize = 0.08f;
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.08f;

            var rend = templateGo.GetComponent<ParticleSystemRenderer>();
            Shader lit = Shader.Find("Universal Render Pipeline/Particles/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (lit != null) rend.sharedMaterial = new Material(lit);

            templateGo.SetActive(false);
            _pool = new ComponentPool<ParticleSystem>(ps, transform, 10);
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (now >= _active[i].releaseAt)
                {
                    _pool.Return(_active[i].ps);
                    _active.RemoveAt(i);
                }
            }
        }

        public void PlayImpact(ImpactVfxKind kind, Vector3 position, Vector3 normal)
        {
            if (_pool == null) return;
            ParticleSystem ps = _pool.Rent();
            ps.transform.position = position;
            ps.transform.rotation = Quaternion.LookRotation(normal.sqrMagnitude > 0.001f ? normal : Vector3.up);

            var main = ps.main;
            int burstCount = 14;

            switch (kind)
            {
                case ImpactVfxKind.WoodChips:
                    main.startColor = new Color(0.62f, 0.42f, 0.24f, 1f);
                    main.startSpeed = 4.4f;
                    main.startSize = 0.09f;
                    main.gravityModifier = 1.4f;
                    burstCount = 16;
                    break;
                case ImpactVfxKind.StoneSparks:
                    main.startColor = new Color(1.0f, 0.72f, 0.30f, 1f);
                    main.startSpeed = 5.6f;
                    main.startSize = 0.06f;
                    main.gravityModifier = 0.9f;
                    burstCount = 18;
                    break;
                case ImpactVfxKind.FoliageBurst:
                    main.startColor = new Color(0.24f, 0.48f, 0.20f, 1f);
                    main.startSpeed = 3.2f;
                    main.startSize = 0.11f;
                    main.gravityModifier = 0.6f;
                    burstCount = 14;
                    break;
                case ImpactVfxKind.HitBlood:
                    main.startColor = new Color(0.62f, 0.08f, 0.09f, 1f);
                    main.startSpeed = 3.8f;
                    main.startSize = 0.09f;
                    main.gravityModifier = 1.5f;
                    burstCount = 15;
                    break;
                case ImpactVfxKind.TreeFallDust:
                    main.startColor = new Color(0.58f, 0.52f, 0.42f, 0.85f);
                    main.startSpeed = 3.0f;
                    main.startSize = 0.32f;
                    main.gravityModifier = 0.15f;
                    burstCount = 24;
                    break;
            }

            ps.Clear();
            ps.Play();
            ps.Emit(burstCount);
            _active.Add(new ActiveBurst { ps = ps, releaseAt = Time.unscaledTime + 0.85f });
        }
    }
}
