using System;
using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.AI.Agents.Tepegoz
{
    /// <summary>
    /// A boulder thrown by the Tepegöz: flies along a fixed ballistic arc to a target point (so it can
    /// be read and dodged), spins, whistles through the air, and can be shot down mid-flight to stagger
    /// the giant and earn gold. Reticle UI is drawn in uGUI by <c>RockReticleView</c>.
    /// </summary>
    public sealed class TepegozRock : MonoBehaviour, IShotInterceptor
    {
        public static readonly List<TepegozRock> ActiveRocks = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearActive() => ActiveRocks.Clear();

        [SerializeField] private ParticleSystem debris;
        [SerializeField] private Vector3 spin = new Vector3(240f, 90f, 0f);
        [SerializeField, Range(0f, 1f)] private float whistleVolume = 0.42f;

        private Vector3 _from, _to;
        private float _flight, _t, _arcHeight, _damage, _radius;
        private Transform _player;
        private GameObject _owner;
        private SoundEventChannel _sounds;
        private SoundCue _impactCue;
        private Action<TepegozRock> _onIntercepted;
        private bool _done;
        private float _hitRadius;
        private AudioSource _whistleSource;
        private static AudioClip _whistleClip;

        public float HitRadius => _hitRadius;
        public float FlightProgress => Mathf.Clamp01(_t);
        public bool IsActive => !_done && gameObject.activeInHierarchy;

        public void Launch(Vector3 from, Vector3 to, float flightTime, float damage, float radius,
            Transform player, GameObject owner, SoundEventChannel sounds, SoundCue impactCue,
            float hitRadius = 1.1f, Action<TepegozRock> onIntercepted = null)
        {
            _from = from; _to = to; _flight = Mathf.Max(0.2f, flightTime);
            _damage = damage; _radius = radius; _player = player; _owner = owner;
            _sounds = sounds; _impactCue = impactCue;
            _onIntercepted = onIntercepted;
            // Higher arc for longer throws so it always reads as a lob.
            _arcHeight = Mathf.Clamp(Vector3.Distance(from, to) * 0.35f, 4f, 16f);
            transform.position = from;
            _hitRadius = hitRadius;
            HitscanResolver.Register(this);
            if (!ActiveRocks.Contains(this)) ActiveRocks.Add(this);
            StartWhistle();
        }

        private void OnDisable()
        {
            HitscanResolver.Unregister(this);
            ActiveRocks.Remove(this);
            if (_whistleSource != null) _whistleSource.Stop();
        }

        public bool TryGetSphere(Transform shooter, out Vector3 center, out float radius)
        {
            center = transform.position;
            radius = _hitRadius;
            return !_done && _player != null && shooter == _player.root;
        }

        public void Intercept()
        {
            if (_done) return;
            _done = true;
            HitscanResolver.Unregister(this);
            ActiveRocks.Remove(this);
            _onIntercepted?.Invoke(this);
            Burst(transform.position, true);
        }

        // Resolve fire against the last rendered position before advancing the arc.
        private void LateUpdate()
        {
            if (_done) return;
            _t += Time.deltaTime / _flight;
            float k = Mathf.Min(_t, 1f);
            Vector3 p = Vector3.Lerp(_from, _to, k);
            p.y += 4f * _arcHeight * k * (1f - k);
            transform.position = p;
            transform.Rotate(spin * Time.deltaTime, Space.Self);
            if (_whistleSource != null)
            {
                _whistleSource.pitch = Mathf.Lerp(0.75f, 1.38f, k);
                _whistleSource.volume = whistleVolume * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
            }
            if (_t >= 1f) Impact();
        }

        private void Impact()
        {
            _done = true;
            HitscanResolver.Unregister(this);
            ActiveRocks.Remove(this);
            if (_player != null && (_player.position - _to).sqrMagnitude <= _radius * _radius && _player.TryGetComponent(out IDamageable target) && target.CanTakeDamage)
                target.TakeDamage(new DamageInfo(_damage, DamageType.Explosion, _player.position + Vector3.up, (_player.position - _from).normalized, _owner));
            Burst(_to + Vector3.up * 0.3f, false);
        }

        private void Burst(Vector3 point, bool shattered)
        {
            if (_whistleSource != null) _whistleSource.Stop();
            if (_sounds != null) _sounds.Play(_impactCue, point);
            if (debris != null)
            {
                debris.transform.SetParent(null, true);
                debris.transform.position = point;
                debris.Play();
                if (shattered)
                {
                    var spark = new ParticleSystem.EmitParams
                    {
                        startColor = new Color32(255, 194, 67, 255),
                        startSize = 0.14f,
                        startLifetime = 0.55f
                    };
                    for (int i = 0; i < 30; i++)
                    {
                        spark.velocity = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(3f, 9f);
                        debris.Emit(spark, 1);
                    }
                }
                Destroy(debris.gameObject, 3f);
            }
            Destroy(gameObject);
        }

        private void StartWhistle()
        {
            if (_whistleClip == null) _whistleClip = BuildWhistleClip();
            _whistleSource = gameObject.AddComponent<AudioSource>();
            _whistleSource.clip = _whistleClip;
            _whistleSource.loop = true;
            _whistleSource.spatialBlend = 0.85f;
            _whistleSource.minDistance = 4f;
            _whistleSource.maxDistance = 45f;
            _whistleSource.volume = whistleVolume * 0.3f;
            _whistleSource.pitch = 0.78f;
            _whistleSource.Play();
        }

        private static AudioClip BuildWhistleClip()
        {
            const int sr = 22050;
            int len = sr; // 1 second seamless wind whistle
            float[] data = new float[len];
            uint rng = 2463534242u;
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float white = (rng & 0xFFFF) / 32767.5f - 1f;
                lp = lp * 0.86f + white * 0.14f;
                float whistle = Mathf.Sin(2f * Mathf.PI * 360f * t) * 0.25f
                              + Mathf.Sin(2f * Mathf.PI * 540f * t) * 0.12f;
                data[i] = Mathf.Clamp(lp * 0.65f + whistle, -1f, 1f);
            }
            var clip = AudioClip.Create("RockWhistle", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
