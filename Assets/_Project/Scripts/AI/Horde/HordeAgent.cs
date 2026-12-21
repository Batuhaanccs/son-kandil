using System;
using SonKandil.Combat;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.AI.Horde
{
    /// <summary>
    /// Data holder for one swarm creature. It has no Update of its own: <see cref="HordeManager"/>
    /// moves every agent in a single loop, which is what keeps hundreds of them cheap.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PooledObject))]
    public sealed class HordeAgent : MonoBehaviour, IShovable
    {
        public enum AgentState { Moving, Attacking, Dying }

        [SerializeField] private Renderer spriteRenderer;
        [SerializeField] private Collider bodyCollider;
        [SerializeField] private ParticleSystem breath;
        private Material _trueForm;
        public bool Disguised { get; private set; }
        [Tooltip("Extra hit regions (head) toggled together with the body.")]
        [SerializeField] private Collider[] extraColliders = Array.Empty<Collider>();

        public event Action<HordeAgent, DamageInfo> Killed;

        public float AimHeight => bodyCollider != null ? bodyCollider.bounds.center.y - transform.position.y : 1f;
        public EnemyData Data { get; private set; }
        public Health Health { get; private set; }
        public PooledObject Pooled { get; private set; }
        public AgentState State { get; set; }
        public Vector3 Velocity { get; set; }
        public float Speed { get; private set; }
        public bool ChasingPlayer { get; set; }
        public float StateTimer { get; set; }
        public float AttackCooldown { get; set; }
        public bool AttackLanded { get; set; }
        /// <summary>Holds one of the target's attack slots (front row) while in range.</summary>
        public bool HasAttackSlot { get; set; }
        /// <summary>Which target the held slot belongs to.</summary>
        public bool AttackingPlayer { get; set; }
        public float AnimTime { get; set; }
        /// <summary>Smoothed speed the agent really moved at (m/s); drives the walk cycle.</summary>
        public float MovedSpeed { get; set; }
        public float FlashTimer { get; set; }
        /// <summary>Seconds left of a shove stagger: no steering, no attacking.</summary>
        public float StunTimer { get; set; }
        /// <summary>Seconds left of a movement slow (e.g. boiling pitch pool).</summary>
        public float SlowTimer { get; set; }
        private float _slowFactor = 1f;
        public float SlowFactor => SlowTimer > 0f ? _slowFactor : 1f;
        /// <summary>True when killed by dawn sunlight (burns into bright embers immediately).</summary>
        public bool BurnedBySunlight { get; private set; }

        private static readonly int FrameId = Shader.PropertyToID("_Frame");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
        private static readonly int EyeBoostId = Shader.PropertyToID("_EyeBoost");
        private MaterialPropertyBlock _block;
        private float _lastFrame = -1f, _lastFlash = -1f, _lastDissolve = -1f, _lastEyeBoost = -1f;

        private void Awake()
        {
            Health = GetComponent<Health>();
            Pooled = GetComponent<PooledObject>();
            _block = new MaterialPropertyBlock();
            if (spriteRenderer != null) _trueForm = spriteRenderer.sharedMaterial;
        }

        private void OnEnable()
        {
            Health.Died += OnDied;
            Health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            Health.Died -= OnDied;
            Health.Damaged -= OnDamaged;
        }

        public void Initialise(EnemyData data)
        {
            Data = data;
            Health.BulletResistance = data.bodyBulletResistance;
            Health.SetMax(data.maxHealth);
            Disguised = data.disguise != null && spriteRenderer != null;
            // Always assign: a pooled agent may come back still wearing its previous disguise.
            if (spriteRenderer != null) spriteRenderer.sharedMaterial = Disguised ? data.disguise : _trueForm;
            if (breath != null) breath.Clear();
            Speed = data.moveSpeed * (1f + UnityEngine.Random.Range(-data.speedVariance, data.speedVariance));
            State = AgentState.Moving;
            Velocity = Vector3.zero;
            MovedSpeed = 0f;
            ChasingPlayer = false;
            HasAttackSlot = false;
            AttackingPlayer = false;
            StateTimer = 0f;
            AttackCooldown = UnityEngine.Random.Range(0f, data.attackCooldown);
            AnimTime = UnityEngine.Random.value;
            FlashTimer = 0f;
            StunTimer = 0f;
            SlowTimer = 0f;
            _slowFactor = 1f;
            BurnedBySunlight = false;
            _lastDissolve = -1f;
            _lastEyeBoost = -1f;
            SetVisuals(0f, 0f, 0f, 1f);
            SetCollidersEnabled(true);
            transform.localScale = Vector3.one * Mathf.Max(0.2f, data.scale);
        }

        public void Reveal()
        {
            if (!Disguised) return;
            Disguised = false;
            spriteRenderer.sharedMaterial = _trueForm;
        }

        public void BreatheFire(Vector3 offset)
        {
            if (breath == null) return;
            Vector3 origin = breath.transform.position;
            Vector3 direction = offset / Data.breathDuration;
            for (int i = 0; i < Data.breathParticles; i++)
            {
                var spark = new ParticleSystem.EmitParams
                {
                    position = origin,
                    velocity = direction + UnityEngine.Random.insideUnitSphere * (direction.magnitude * Data.breathSpread),
                    startLifetime = Data.breathDuration * UnityEngine.Random.Range(.55f, 1f)
                };
                breath.Emit(spark, 1);
            }
        }

        private void OnDamaged(DamageInfo info)
        {
            FlashTimer = .08f;
            if (info.Type == DamageType.Fire) Health.BulletResistance = 0f;
        }

        private void OnDied(DamageInfo info)
        {
            Reveal();
            State = AgentState.Dying;
            BurnedBySunlight = info.Type == DamageType.Sunlight;
            HasAttackSlot = false;
            StateTimer = 0f;
            SetCollidersEnabled(false);
            Killed?.Invoke(this, info);
        }

        public void Shove(Vector3 direction, float speed, float stunSeconds)
        {
            if (State == AgentState.Dying) return;
            float factor = Data != null ? 1f - Mathf.Clamp01(Data.shoveResistance) : 1f;
            if (factor <= 0.01f) return;
            Velocity = direction * (speed * factor);
            StunTimer = Mathf.Max(StunTimer, stunSeconds * factor);
            if (State == AgentState.Attacking) State = AgentState.Moving; // interrupted
            HasAttackSlot = false;
        }

        public void ApplySlow(float factor, float duration)
        {
            if (State == AgentState.Dying) return;
            float clamped = Mathf.Clamp(factor, 0.25f, 1f);
            if (SlowTimer <= 0f || clamped < _slowFactor) _slowFactor = clamped;
            SlowTimer = Mathf.Max(SlowTimer, duration);
        }

        private void SetCollidersEnabled(bool on)
        {
            if (bodyCollider != null) bodyCollider.enabled = on;
            foreach (Collider c in extraColliders) if (c != null) c.enabled = on;
        }

        /// <summary>Pushes animation frame, hit flash, dissolve and eye boost to the GPU only when they change.</summary>
        public void SetVisuals(float frame, float flash, float dissolve = 0f, float eyeBoost = 1f)
        {
            if (spriteRenderer == null) return;
            if (frame == _lastFrame && flash == _lastFlash &&
                Mathf.Abs(dissolve - _lastDissolve) < 0.004f &&
                Mathf.Abs(eyeBoost - _lastEyeBoost) < 0.01f) return;
            _lastFrame = frame;
            _lastFlash = flash;
            _lastDissolve = dissolve;
            _lastEyeBoost = eyeBoost;
            spriteRenderer.GetPropertyBlock(_block);
            _block.SetFloat(FrameId, frame);
            _block.SetFloat(FlashId, flash);
            _block.SetFloat(DissolveId, dissolve);
            _block.SetFloat(EyeBoostId, eyeBoost);
            spriteRenderer.SetPropertyBlock(_block);
        }
    }
}
