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
        [Tooltip("Extra hit regions (head) toggled together with the body.")]
        [SerializeField] private Collider[] extraColliders = Array.Empty<Collider>();

        public event Action<HordeAgent, DamageInfo> Killed;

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

        private static readonly int FrameId = Shader.PropertyToID("_Frame");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private MaterialPropertyBlock _block;
        private float _lastFrame = -1f, _lastFlash = -1f;

        private void Awake()
        {
            Health = GetComponent<Health>();
            Pooled = GetComponent<PooledObject>();
            _block = new MaterialPropertyBlock();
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
            Health.SetMax(data.maxHealth);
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
            SetCollidersEnabled(true);
            transform.localScale = Vector3.one;
        }

        private void OnDamaged(DamageInfo info) => FlashTimer = 0.08f;

        private void OnDied(DamageInfo info)
        {
            State = AgentState.Dying;
            HasAttackSlot = false;
            StateTimer = 0f;
            SetCollidersEnabled(false);
            Killed?.Invoke(this, info);
        }

        public void Shove(Vector3 direction, float speed, float stunSeconds)
        {
            if (State == AgentState.Dying) return;
            Velocity = direction * speed;
            StunTimer = Mathf.Max(StunTimer, stunSeconds);
            if (State == AgentState.Attacking) State = AgentState.Moving; // interrupted
            HasAttackSlot = false;
        }

        private void SetCollidersEnabled(bool on)
        {
            if (bodyCollider != null) bodyCollider.enabled = on;
            foreach (Collider c in extraColliders) if (c != null) c.enabled = on;
        }

        /// <summary>Pushes animation frame and hit flash to the GPU only when they change.</summary>
        public void SetVisuals(float frame, float flash)
        {
            if (spriteRenderer == null || (frame == _lastFrame && flash == _lastFlash)) return;
            _lastFrame = frame;
            _lastFlash = flash;
            spriteRenderer.GetPropertyBlock(_block);
            _block.SetFloat(FrameId, frame);
            _block.SetFloat(FlashId, flash);
            spriteRenderer.SetPropertyBlock(_block);
        }
    }
}
