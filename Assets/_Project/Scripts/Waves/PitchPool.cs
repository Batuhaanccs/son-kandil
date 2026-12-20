using System.Collections.Generic;
using SonKandil.AI.Agents;
using SonKandil.AI.Horde;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Events;
using SonKandil.Core.Noise;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>
    /// Burning pitch pool poured from the gatehouse cauldron directly in front of the main gate.
    /// Continuously scorches (Fire damage) and slows swarm enemies, damages elites including Tepegöz,
    /// chain-detonates powder kegs, and lights the gate threshold with roaring orange flames.
    /// </summary>
    public sealed class PitchPool : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HordeManager horde;
        [SerializeField] private GameObject trackedPlayer;
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [SerializeField] private NoiseEventChannel noiseChannel;
        [SerializeField] private SoundEventChannel soundChannel;
        [SerializeField] private SoundCue burnCue;
        [SerializeField] private Material puddleMaterial;
        [SerializeField] private Material flameParticleMaterial;
        [SerializeField] private LayerMask barrelMask = ~0;

        [Header("Tuning")]
        [SerializeField, Min(1f)] private float radius = 4.6f;
        [SerializeField, Min(1f)] private float duration = 10f;
        [SerializeField, Min(0.1f)] private float tickInterval = 0.45f;
        [SerializeField, Min(0f)] private float swarmTickDamage = 18f;
        [SerializeField, Min(0f)] private float eliteTickDamage = 26f;
        [SerializeField, Range(0.25f, 1f)] private float slowFactor = 0.55f;
        [SerializeField, Min(0.2f)] private float slowDuration = 0.9f;

        private float _remaining;
        private float _nextTick;
        private GameObject _puddleDisc;
        private Renderer _puddleRenderer;
        private MaterialPropertyBlock _puddleBlock;
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private Light _poolLight;
        private ParticleSystem _flames;
        private readonly Collider[] _overlap = new Collider[24];
        private readonly HashSet<ExplosiveBarrel> _barrels = new();

        public bool IsBurning => _remaining > 0f;

        private void Awake() => BuildVisuals();

        public void Ignite(float customDuration = -1f)
        {
            _remaining = customDuration > 0f ? customDuration : duration;
            _nextTick = 0f;
            if (_puddleDisc != null) _puddleDisc.SetActive(true);
            if (_poolLight != null) _poolLight.enabled = true;
            if (_flames != null) _flames.Play(true);
            if (screenShakeChannel != null)
                screenShakeChannel.Raise(new ScreenShakeRequest(transform.position, 0.42f, global: false));
            if (noiseChannel != null)
                noiseChannel.Raise(new NoiseEvent(transform.position, 28f, NoiseType.Explosion, trackedPlayer != null ? trackedPlayer : gameObject));
            if (soundChannel != null && burnCue != null)
                soundChannel.Play(burnCue, transform.position, 0.95f);
        }

        public void Extinguish()
        {
            _remaining = 0f;
            if (_puddleDisc != null) _puddleDisc.SetActive(false);
            if (_poolLight != null) _poolLight.enabled = false;
            if (_flames != null) _flames.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                Extinguish();
                return;
            }

            float fade = Mathf.Clamp01(_remaining / 2f);
            if (_poolLight != null)
            {
                float flicker = 0.85f + 0.15f * Mathf.Sin(Time.time * 17f) * Mathf.Cos(Time.time * 11f);
                _poolLight.intensity = 14f * fade * flicker;
            }
            if (_puddleDisc != null)
            {
                float s = radius * 2.1f * Mathf.Lerp(0.82f, 1f, fade);
                _puddleDisc.transform.localScale = new Vector3(s, s, 1f);
                if (_puddleRenderer != null)
                {
                    _puddleRenderer.GetPropertyBlock(_puddleBlock);
                    _puddleBlock.SetFloat(FadeId, fade);
                    _puddleRenderer.SetPropertyBlock(_puddleBlock);
                }
            }

            _nextTick -= Time.deltaTime;
            if (_nextTick <= 0f)
            {
                _nextTick = tickInterval;
                ApplyBurnTick();
            }
        }

        private void ApplyBurnTick()
        {
            Vector3 center = transform.position;
            float rSq = radius * radius;
            GameObject source = trackedPlayer != null ? trackedPlayer : gameObject;

            if (horde != null && horde.Agents != null)
            {
                var agents = horde.Agents;
                for (int i = agents.Count - 1; i >= 0; i--)
                {
                    HordeAgent a = agents[i];
                    if (a == null || !a.isActiveAndEnabled || a.State == HordeAgent.AgentState.Dying) continue;
                    Vector3 d = a.transform.position - center;
                    d.y = 0f;
                    if (d.sqrMagnitude > rSq) continue;
                    a.ApplySlow(slowFactor, slowDuration);
                    if (a.Health != null && a.Health.CanTakeDamage)
                    {
                        a.Health.TakeDamage(new DamageInfo(swarmTickDamage, DamageType.Fire,
                            a.transform.position + Vector3.up * 0.6f, Vector3.up, source));
                    }
                }
            }

            var elites = EliteRegistry.All;
            for (int i = elites.Count - 1; i >= 0; i--)
            {
                IEliteAgent e = elites[i];
                if (e is not MonoBehaviour mb || mb == null || e.Health == null || !e.Health.IsAlive) continue;
                Vector3 d = mb.transform.position - center;
                d.y = 0f;
                if (d.sqrMagnitude > rSq) continue;
                if (e.Health.CanTakeDamage)
                {
                    e.Health.TakeDamage(new DamageInfo(eliteTickDamage, DamageType.Fire,
                        mb.transform.position + Vector3.up * 1.1f, Vector3.up, source));
                }
            }

            // Ignite powder kegs sitting in the burning pitch.
            _barrels.Clear();
            int n = Physics.OverlapSphereNonAlloc(center + Vector3.up * 0.5f, radius, _overlap, barrelMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = _overlap[i];
                if (c == null) continue;
                ExplosiveBarrel b = c.GetComponentInParent<ExplosiveBarrel>();
                if (b != null) _barrels.Add(b);
            }
            foreach (var b in _barrels)
                if (b != null) b.Explode(source);
        }

        private void BuildVisuals()
        {
            _puddleBlock = new MaterialPropertyBlock();
            _puddleDisc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _puddleDisc.name = "PitchPuddleVisual";
            _puddleDisc.transform.SetParent(transform, false);
            _puddleDisc.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            _puddleDisc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _puddleDisc.transform.localScale = new Vector3(radius * 2.1f, radius * 2.1f, 1f);
            Destroy(_puddleDisc.GetComponent<Collider>());
            _puddleRenderer = _puddleDisc.GetComponent<Renderer>();
            if (puddleMaterial != null)
            {
                _puddleRenderer.sharedMaterial = puddleMaterial;
            }
            else
            {
                Shader poolShader = Shader.Find("SonKandil/PitchPool");
                if (poolShader != null) _puddleRenderer.sharedMaterial = new Material(poolShader);
            }
            _puddleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _puddleRenderer.receiveShadows = false;
            _puddleDisc.SetActive(false);

            var lGo = new GameObject("PitchPoolLight");
            lGo.transform.SetParent(transform, false);
            lGo.transform.localPosition = Vector3.up * 1.1f;
            _poolLight = lGo.AddComponent<Light>();
            _poolLight.type = LightType.Point;
            _poolLight.color = new Color(1f, 0.44f, 0.1f);
            _poolLight.intensity = 14f;
            _poolLight.range = 14f;
            _poolLight.enabled = false;

            var psGo = new GameObject("PitchPoolFlames");
            psGo.transform.SetParent(transform, false);
            psGo.transform.localPosition = Vector3.up * 0.12f;
            _flames = psGo.AddComponent<ParticleSystem>();
            _flames.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _flames.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.18f), new Color(0.95f, 0.24f, 0.04f));
            main.maxParticles = 160;
            var em = _flames.emission;
            em.rateOverTime = 72f;
            var sh = _flames.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius * 0.88f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var pr = psGo.GetComponent<ParticleSystemRenderer>();
            if (flameParticleMaterial != null)
            {
                pr.sharedMaterial = flameParticleMaterial;
            }
            else
            {
                Shader pSh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (pSh != null)
                {
                    var pMat = new Material(pSh);
                    pMat.SetFloat("_Surface", 1f);
                    pMat.SetColor("_BaseColor", new Color(1f, 0.54f, 0.12f, 0.9f));
                    pr.sharedMaterial = pMat;
                }
            }
        }
    }
}
