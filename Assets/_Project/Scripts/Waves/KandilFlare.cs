using System;
using System.Collections.Generic;
using SonKandil.AI.Agents;
using SonKandil.AI.Agents.Tepegoz;
using SonKandil.AI.Agents.Traveler;
using SonKandil.AI.Horde;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Events;
using SonKandil.Input;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>
    /// Signature climax ability ([V] Kandil Parlaması): when Kandil Har reaches 100%, pressing V
    /// unleashes a sacred golden shockwave from the courtyard kandil. It relights every wind-snuffed
    /// wall torch, sears and shoves back the swarm, illuminates hidden elites through fog/darkness
    /// for several seconds, and rallies panicking outdoor travelers toward the gate.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KandilFlare : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private InputReader input;
        [SerializeField] private Kandil kandil;
        [SerializeField] private KandilHar kandilHar;
        [SerializeField] private HordeManager horde;
        [SerializeField] private WallTorchSet wallTorches;
        [SerializeField] private GameObject trackedPlayer;
        [SerializeField] private VoidEventChannel ignitedChannel;
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [SerializeField] private SoundEventChannel soundChannel;
        [SerializeField] private SoundCue flareCue;
        [SerializeField] private Material shockwaveMaterial;
        [SerializeField] private Material emberParticleMaterial;

        [Header("Tuning")]
        [SerializeField, Min(5f)] private float radius = 48f;
        [SerializeField, Min(0.2f)] private float expandSeconds = 1.15f;
        [SerializeField, Min(0f)] private float swarmDamage = 44f;
        [SerializeField, Min(0f)] private float swarmShoveSpeed = 11.5f;
        [SerializeField, Min(0f)] private float swarmStunSeconds = 1.25f;
        [SerializeField, Min(0f)] private float eliteDamage = 55f;
        [SerializeField, Min(1f)] private float eliteRevealSeconds = 8f;
        [SerializeField, Min(1f)] private float travelerRallySeconds = 7.5f;
        [SerializeField, Min(0f)] private float screenShake = 0.95f;

        /// <summary>Raised when the player unleashes Kandil Parlaması (origin position, hit count).</summary>
        public static event Action<Vector3, int> AnyFlareUnleashed;

        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private GameObject _ringObj;
        private Renderer _ringRenderer;
        private MaterialPropertyBlock _ringBlock;
        private Light _flareLight;
        private ParticleSystem _emberPillar;
        private AudioSource _fallbackAudio;
        private static AudioClip _synthFlareClip;

        private float _waveTimer = -1f;
        private readonly List<(Transform target, GameObject marker, float expiresAt)> _revealMarkers = new();
        private Material _markerMat;

        private void Awake()
        {
            _ringBlock = new MaterialPropertyBlock();
            BuildVisuals();
        }

        private void OnEnable()
        {
            if (input != null) input.FlarePressed += OnFlarePressed;
        }

        private void OnDisable()
        {
            if (input != null) input.FlarePressed -= OnFlarePressed;
            ClearMarkers();
            if (_ringObj != null) _ringObj.SetActive(false);
            if (_flareLight != null) _flareLight.enabled = false;
            _waveTimer = -1f;
        }

        private void OnFlarePressed()
        {
            if (Time.timeScale <= 0f || kandilHar == null) return;
            TriggerFlare();
        }

        /// <summary>Consumes full Kandil Har and fires the sacred flame shockwave.</summary>
        public bool TriggerFlare()
        {
            if (kandilHar == null || !kandilHar.TryConsumeFullHar()) return false;

            Vector3 origin = kandil != null ? kandil.FocusPoint : transform.position + Vector3.up * 1.8f;
            int hits = 0;

            // 1. Relight every wind-snuffed wall torch & cascade the courtyard ignition wave.
            if (wallTorches != null) wallTorches.RelightAllByFlare();
            if (ignitedChannel != null) ignitedChannel.Raise();

            // 2. Sear & shove back the swarm.
            GameObject source = trackedPlayer != null ? trackedPlayer : gameObject;
            float rSq = radius * radius;
            if (horde != null && horde.Agents != null)
            {
                var agents = horde.Agents;
                for (int i = agents.Count - 1; i >= 0; i--)
                {
                    HordeAgent a = agents[i];
                    if (a == null || !a.isActiveAndEnabled || a.State == HordeAgent.AgentState.Dying) continue;
                    Vector3 delta = a.transform.position - origin;
                    delta.y = 0f;
                    float dSq = delta.sqrMagnitude;
                    if (dSq > rSq) continue;
                    float dist = Mathf.Sqrt(dSq);
                    float falloff = Mathf.Lerp(0.55f, 1f, 1f - dist / radius);
                    Vector3 dir = dist > 0.01f ? delta / dist : Vector3.back;
                    a.Shove(dir, swarmShoveSpeed * falloff, swarmStunSeconds * falloff);
                    if (a.Health != null && a.Health.CanTakeDamage)
                    {
                        a.Health.TakeDamage(new DamageInfo(swarmDamage * falloff, DamageType.Fire,
                            a.transform.position + Vector3.up * 0.9f, dir, source));
                    }
                    hits++;
                }
            }

            // 3. Burn & illuminate elites (revealing Al Karısı / Gulyabani right through fog & eclipse).
            var elites = EliteRegistry.All;
            for (int i = elites.Count - 1; i >= 0; i--)
            {
                IEliteAgent e = elites[i];
                if (e is not MonoBehaviour mb || mb == null || e.Health == null || !e.Health.IsAlive) continue;
                Vector3 delta = mb.transform.position - origin;
                delta.y = 0f;
                if (delta.sqrMagnitude > rSq) continue;
                Vector3 dir = delta.sqrMagnitude > 0.01f ? delta.normalized : Vector3.back;
                if (e.Health.CanTakeDamage)
                {
                    e.Health.TakeDamage(new DamageInfo(eliteDamage, DamageType.Fire,
                        mb.transform.position + Vector3.up * 1.6f, dir, source));
                }
                if (e is not TepegozBrain) AttachRevealBeacon(mb.transform);
                hits++;
            }

            // 4. Rally panicking / cowering outdoor travelers so they sprint toward the kervansaray.
            var travelers = TravelerRegistry.All;
            for (int i = 0; i < travelers.Count; i++)
            {
                TravelerBrain t = travelers[i];
                if (t != null && t.isActiveAndEnabled) t.Rally(travelerRallySeconds);
            }

            // 5. Visuals, shake and booming sacred-flame audio.
            _waveTimer = 0f;
            if (_ringObj != null)
            {
                _ringObj.transform.position = new Vector3(origin.x, origin.y - 0.8f, origin.z);
                _ringObj.transform.localScale = Vector3.one * 2f;
                _ringObj.SetActive(true);
            }
            if (_flareLight != null)
            {
                _flareLight.transform.position = origin + Vector3.up * 1.2f;
                _flareLight.intensity = 28f;
                _flareLight.range = 42f;
                _flareLight.enabled = true;
            }
            if (_emberPillar != null)
            {
                _emberPillar.transform.position = origin;
                _emberPillar.Play(true);
            }
            if (screenShakeChannel != null && screenShake > 0f)
                screenShakeChannel.Raise(new ScreenShakeRequest(origin, screenShake, global: true));
            if (soundChannel != null && flareCue != null)
                soundChannel.Play(flareCue, origin, 1.15f);
            else if (_fallbackAudio != null)
                _fallbackAudio.PlayOneShot(GetSynthFlareClip(), 0.78f);

            AnyFlareUnleashed?.Invoke(origin, hits);
            return true;
        }

        private void Update()
        {
            if (_waveTimer >= 0f)
            {
                _waveTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_waveTimer / Mathf.Max(0.1f, expandSeconds));
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                float diam = Mathf.Lerp(2f, radius * 2f, eased);
                if (_ringObj != null)
                {
                    _ringObj.transform.localScale = new Vector3(diam, diam, 1f);
                    if (_ringRenderer != null)
                    {
                        float alpha = (1f - t) * (1f - t * 0.35f);
                        _ringRenderer.GetPropertyBlock(_ringBlock);
                        _ringBlock.SetFloat(AlphaId, alpha);
                        _ringRenderer.SetPropertyBlock(_ringBlock);
                    }
                }
                if (_flareLight != null)
                    _flareLight.intensity = Mathf.Lerp(28f, 0f, t * t);

                if (t >= 1f)
                {
                    _waveTimer = -1f;
                    if (_ringObj != null) _ringObj.SetActive(false);
                    if (_flareLight != null) _flareLight.enabled = false;
                }
            }

            // Update revealed elite beacons
            for (int i = _revealMarkers.Count - 1; i >= 0; i--)
            {
                var entry = _revealMarkers[i];
                if (entry.target == null || !entry.target.gameObject.activeInHierarchy || Time.time >= entry.expiresAt)
                {
                    if (entry.marker != null) Destroy(entry.marker);
                    _revealMarkers.RemoveAt(i);
                    continue;
                }
                if (entry.marker != null)
                {
                    float bob = Mathf.Sin(Time.time * 6f) * 0.16f;
                    entry.marker.transform.position = entry.target.position + Vector3.up * (2.65f + bob);
                    entry.marker.transform.Rotate(0f, 110f * Time.deltaTime, 0f, Space.World);
                }
            }
        }

        private void AttachRevealBeacon(Transform target)
        {
            for (int i = 0; i < _revealMarkers.Count; i++)
            {
                if (_revealMarkers[i].target == target)
                {
                    _revealMarkers[i] = (target, _revealMarkers[i].marker, Time.time + eliteRevealSeconds);
                    return;
                }
            }
            var marker = GameObject.CreatePrimitive(PrimitiveType.Quad);
            marker.name = "KandilRevealBeacon";
            Destroy(marker.GetComponent<Collider>());
            marker.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            marker.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            if (_markerMat == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit");
                if (s != null)
                {
                    _markerMat = new Material(s);
                    _markerMat.SetColor(BaseColorId, new Color(1f, 0.82f, 0.25f, 1f));
                }
            }
            if (_markerMat != null && marker.TryGetComponent(out Renderer r))
            {
                r.sharedMaterial = _markerMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var lgt = marker.AddComponent<Light>();
            lgt.type = LightType.Point;
            lgt.color = new Color(1f, 0.72f, 0.24f);
            lgt.intensity = 4.5f;
            lgt.range = 6.5f;
            _revealMarkers.Add((target, marker, Time.time + eliteRevealSeconds));
        }

        private void ClearMarkers()
        {
            for (int i = 0; i < _revealMarkers.Count; i++)
                if (_revealMarkers[i].marker != null) Destroy(_revealMarkers[i].marker);
            _revealMarkers.Clear();
        }

        private void BuildVisuals()
        {
            // Horizontal shockwave quad
            _ringObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _ringObj.name = "KandilShockwaveRing";
            _ringObj.transform.SetParent(transform, false);
            _ringObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Destroy(_ringObj.GetComponent<Collider>());
            _ringRenderer = _ringObj.GetComponent<Renderer>();
            if (shockwaveMaterial != null) _ringRenderer.sharedMaterial = shockwaveMaterial;
            else
            {
                Shader sh = Shader.Find("SonKandil/KandilShockwave");
                if (sh != null) _ringRenderer.sharedMaterial = new Material(sh);
            }
            _ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ringRenderer.receiveShadows = false;
            _ringObj.SetActive(false);

            // Surge light
            var lightGo = new GameObject("KandilFlareLight");
            lightGo.transform.SetParent(transform, false);
            _flareLight = lightGo.AddComponent<Light>();
            _flareLight.type = LightType.Point;
            _flareLight.color = new Color(1f, 0.74f, 0.28f);
            _flareLight.intensity = 0f;
            _flareLight.range = 42f;
            _flareLight.enabled = false;

            // Golden ember pillar burst
            var psGo = new GameObject("KandilFlareEmbers");
            psGo.transform.SetParent(transform, false);
            _emberPillar = psGo.AddComponent<ParticleSystem>();
            _emberPillar.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _emberPillar.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.35f), new Color(1f, 0.45f, 0.12f));
            main.gravityModifier = -0.15f;
            main.maxParticles = 140;
            var emission = _emberPillar.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 110) });
            var shape = _emberPillar.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 65f;
            shape.radius = 0.8f;
            var pr = psGo.GetComponent<ParticleSystemRenderer>();
            if (emberParticleMaterial != null)
            {
                pr.sharedMaterial = emberParticleMaterial;
            }
            else
            {
                Shader pSh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (pSh != null)
                {
                    var mat = new Material(pSh);
                    mat.SetFloat("_Surface", 1f);
                    mat.SetColor(BaseColorId, new Color(1f, 0.78f, 0.26f, 0.9f));
                    pr.sharedMaterial = mat;
                }
            }

            _fallbackAudio = gameObject.AddComponent<AudioSource>();
            _fallbackAudio.playOnAwake = false;
            _fallbackAudio.spatialBlend = 0f;
        }

        private static AudioClip GetSynthFlareClip()
        {
            if (_synthFlareClip != null) return _synthFlareClip;
            const int sr = 22050;
            int len = (int)(sr * 1.15f);
            float[] samples = new float[len];
            uint seed = 0x13579BDF;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed >> 16) / 32768f) - 1f;
                float whooshEnv = Mathf.Sin(Mathf.Clamp01(t / 0.14f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 2.4f);
                float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 44f, Mathf.Clamp01(t * 2.2f)) * t) * Mathf.Exp(-t * 4.5f) * 0.65f;
                float chime = (Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.22f + Mathf.Sin(2f * Mathf.PI * 660f * t) * 0.16f) * Mathf.Exp(-t * 3.2f);
                samples[i] = Mathf.Clamp(boom + noise * whooshEnv * 0.45f + chime, -1f, 1f);
            }
            _synthFlareClip = AudioClip.Create("KandilFlareSynth", len, 1, sr, false);
            _synthFlareClip.SetData(samples, 0);
            return _synthFlareClip;
        }
    }
}
