using System;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Pooling;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The last kandil, carried in the left hand. Its flame is the journey's heart: it lights the way,
    /// burns down slowly, grows with the embers of slain creatures and can be spent on a burst that
    /// sets everything nearby alight. When it dies the dark itself begins to bite.
    /// </summary>
    public sealed class HandLamp : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private JourneyContext context;
        [SerializeField] private Health owner;
        [SerializeField] private Light glow;
        [SerializeField] private Transform flameVisual;

        [Header("Flame")]
        [SerializeField, Min(1)] private float maxFlame = 100f;
        [SerializeField, Min(0)] private float startFlame = 70f;
        [SerializeField, Min(0)] private float drainPerSecond = .55f;
        [SerializeField, Min(0)] private float darkDamagePerSecond = 3f;
        [SerializeField] private Vector2 range = new(9f, 24f);
        [SerializeField] private Vector2 intensity = new(5f, 26f);
        [Tooltip("Closer to a wall than this the watchman shades the lamp, so stone never turns white.")]
        [SerializeField, Min(.1f)] private float shadeWithin = 3.2f;
        [SerializeField, Range(0, 1)] private float shadedShare = .1f;

        [Header("Burst")]
        [SerializeField, Min(0)] private float burstCost = 25f;
        [SerializeField, Min(0)] private float burstRadius = 10f;
        [SerializeField, Min(0)] private float burstDamage = 18f;
        [SerializeField, Min(0)] private float burnSeconds = 5f;
        [SerializeField, Min(0)] private float burstCooldown = .8f;
        [SerializeField, Min(0)] private float shoveSpeed = 11f;
        [SerializeField] private LayerMask affected = (1 << 8) | (1 << 10);
        [SerializeField] private LayerMask walls = 1 << 6;
        [SerializeField] private PooledObject burstEffect;
        [SerializeField] private SoundCue burstCue, emptyCue, emberCue;

        private static readonly Collider[] Hits = new Collider[96];
        private float _flame, _ready, _flash, _darkTick, _open = 1f;

        public event Action<float> FlameChanged;
        public event Action Burst;

        public float Flame => _flame;
        public float Normalized => _flame / maxFlame;
        public float MaxFlame => maxFlame;
        public float BurstCost => burstCost * context.Boons.BurstCost;
        public bool CanBurst => _flame >= BurstCost && Time.time >= _ready;
        /// <summary>Safe rooms and cinematics stop the slow burn.</summary>
        public bool Sheltered { get; set; }

        private void Awake() => _flame = startFlame;
        private void OnEnable() => input.AltFirePressed += TryBurst;
        private void OnDisable() => input.AltFirePressed -= TryBurst;
        private void Start() => FlameChanged?.Invoke(Normalized);

        public void SetFlame(float value)
        {
            float next = Mathf.Clamp(value, 0f, maxFlame);
            if (Mathf.Approximately(next, _flame)) return;
            _flame = next;
            FlameChanged?.Invoke(Normalized);
        }

        public void Feed(float amount)
        {
            SetFlame(_flame + amount);
            _flash = Mathf.Max(_flash, .25f);
            context.Play(emberCue, transform.position, .6f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!owner.IsAlive) return;
            if (!Sheltered) SetFlame(_flame - drainPerSecond * context.Boons.FlameDrain * dt);
            if (_flame <= 0f && Time.time >= _darkTick)
            {
                _darkTick = Time.time + 1f;
                owner.TakeDamage(new DamageInfo(darkDamagePerSecond, DamageType.Fire, transform.position, Vector3.down, gameObject));
            }
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 2.2f);
            // Square root keeps the lamp useful until the last quarter, then it visibly fails.
            float k = Mathf.Sqrt(Normalized);
            float flicker = 1f + (Mathf.PerlinNoise(Time.time * 7f, .3f) - .5f) * Mathf.Lerp(.5f, .14f, k);
            glow.range = Mathf.Lerp(range.x, range.y, k) * (1f + _flash * .6f);
            _open = Mathf.Lerp(_open, Openness(), 1f - Mathf.Exp(-10f * dt));
            glow.intensity = Mathf.Lerp(intensity.x, intensity.y, k) * flicker * (1f + _flash * 4f) * _open;
            if (flameVisual != null) flameVisual.localScale = Vector3.one * (Mathf.Lerp(.35f, 1.1f, k) * flicker + _flash);
        }

        private float Openness()
        {
            Vector3 from = owner.transform.position + Vector3.up * 1.5f, ahead = transform.parent.forward, side = transform.parent.right;
            float near = shadeWithin;
            for (int i = -1; i <= 1; i++)
                if (Physics.Raycast(from, ahead + side * (i * .8f), out RaycastHit hit, near, walls, QueryTriggerInteraction.Ignore)) near = hit.distance;
            float t = Mathf.InverseLerp(.4f, shadeWithin, near);
            return Mathf.Lerp(shadedShare, 1f, t * t);
        }

        private void TryBurst()
        {
            if (!owner.IsAlive || Time.time < _ready) return;
            if (_flame < BurstCost)
            {
                _ready = Time.time + .25f;
                context.Play(emptyCue, transform.position);
                return;
            }
            _ready = Time.time + burstCooldown;
            SetFlame(_flame - BurstCost);
            _flash = 1f;
            Vector3 center = owner.transform.position + Vector3.up;
            context.Effect(burstEffect, center, Quaternion.identity);
            context.Play(burstCue, center);
            context.Shake(center, .9f, true);
            int n = Physics.OverlapSphereNonAlloc(center, burstRadius * context.Boons.BurstRadius, Hits, affected, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                Vector3 at = Hits[i].bounds.center;
                // Fire does not pass through walls.
                if (Physics.Linecast(center, at, walls, QueryTriggerInteraction.Ignore)) continue;
                if (Hits[i].TryGetComponent(out ILampReactive reactive)) reactive.OnLampBurst(center);
                Fiend fiend = Hits[i].GetComponentInParent<Fiend>();
                if (fiend == null || !fiend.IsAlive || fiend.IsBurning) continue;
                Vector3 away = fiend.transform.position - owner.transform.position;
                away.y = 0f;
                fiend.Shove(away.normalized, shoveSpeed, .8f);
                fiend.Ignite(burnSeconds);
                fiend.Health.TakeDamage(new DamageInfo(burstDamage, DamageType.Fire, at, away.normalized, owner.gameObject));
            }
            Burst?.Invoke();
        }
    }
}
