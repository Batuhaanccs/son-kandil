using SonKandil.AI.Core;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.AI.Agents.Tepegoz
{
    /// <summary>
    /// The Tepegöz, boss of the final night: a one-eyed giant that walks in from the steppe and smashes
    /// the gate with its fists, hurling boulders at the player whenever they are in range. It cannot
    /// be held back by the walls, only killed. Its eye is the weak point (head hitbox, critical hits):
    /// enough damage through the eye in a short window drops it to its knees for a few seconds.
    /// FSM: Approach → (Throw) → Smash ↺, with Stagger interrupting from anywhere. Values in <see cref="TepegozData"/>.
    /// </summary>
    [RequireComponent(typeof(NavAgentMotor), typeof(Health))]
    public sealed class TepegozBrain : MonoBehaviour, IEliteAgent
    {
        [SerializeField] private TepegozData data;
        [SerializeField] private BillboardSpriteAnimator spriteAnimator;
        [SerializeField] private Collider bodyCollider;
        [SerializeField] private Collider eyeCollider;
        [SerializeField] private Transform hand;
        [SerializeField] private TepegozRock rockPrefab;
        [SerializeField] private SoundEventChannel soundChannel;
        [SerializeField] private SoundCue rockImpactCue;
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [Tooltip("Raised on spawn so the boss health bar can show this Health.")]
        [SerializeField] private HealthEventChannel bossAnnounced;
        [SerializeField, Min(0.5f)] private float gateArriveDistance = 2.5f;
        [Tooltip("Walls block the throw: the player can take cover behind them.")]
        [SerializeField] private LayerMask occluders = 1 << 6;

        public TepegozData Data => data;
        public NavAgentMotor Motor { get; private set; }
        public Health Health { get; private set; }
        public int GoldReward => data.goldReward;
        public BillboardSpriteAnimator Sprite => spriteAnimator;
        public EliteSceneContext Context { get; private set; }
        public StateMachine Machine { get; } = new();

        public TepegozApproachState Approach { get; private set; }
        public TepegozThrowState Throw { get; private set; }
        public TepegozSmashState Smash { get; private set; }
        public TepegozStaggerState Stagger { get; private set; }

        public static event System.Action<TepegozBrain> AnyEnraged;
        public static event System.Action<TepegozBrain> AnyRockIntercepted;

        public string StateName => _dying ? "Dying" : Machine.Current != null ? Machine.Current.Name : "-";
        public bool IsEnraged => _enraged;
        public bool IsStaggered => !_dying && Stagger != null && Machine.IsIn(Stagger);
        public float StaggerNormalized
        {
            get
            {
                if (_dying || data == null || data.staggerDamage <= 0.01f) return 0f;
                if (IsStaggered) return 1f;
                float drain = (Time.time - _eyeLastTime) * data.staggerDamage / Mathf.Max(0.1f, data.staggerWindow);
                return Mathf.Clamp01((_eyeDamage - drain) / data.staggerDamage);
            }
        }
        public float MoveSpeedMultiplier => _enraged ? data.enrageSpeedMultiplier : 1f;
        public float AttackSpeedMultiplier => _enraged ? data.enrageSmashSpeedMultiplier : 1f;
        public Transform Player => Context != null && Context.player != null ? Context.player.Value : null;
        private Vector3 _gateOffset;
        public void SetGateOffset(Vector3 offset) => _gateOffset = offset;
        public Vector3 GateFront => Context != null && Context.gateFront != null ? Context.gateFront.position + _gateOffset : transform.position;
        public Vector3 GateCentre => Context != null && Context.gate != null ? Context.gate.transform.position : GateFront;
        public bool GateStanding => Context != null && Context.gate != null && Context.gate.IsAlive;
        public bool AtGate
        {
            get
            {
                if (!GateStanding || Context.gateFront == null) return false;
                Vector3 d = GateFront - transform.position; d.y = 0f;
                return d.sqrMagnitude <= gateArriveDistance * gateArriveDistance;
            }
        }

        private bool _dying;
        private bool _enraged;
        private float _dyingTime;
        private float _nextThrow;
        private float _stepTimer;
        private float _eyeDamage;
        private float _eyeLastTime;
        private float _nextStaggerAllowed;
        private CharacterController _playerBody;
        private TepegozRock _airborne;

        private void Awake()
        {
            Motor = GetComponent<NavAgentMotor>();
            Health = GetComponent<Health>();
            Approach = new TepegozApproachState(this);
            Throw = new TepegozThrowState(this);
            Smash = new TepegozSmashState(this);
            Stagger = new TepegozStaggerState(this);
        }

        private void OnEnable()
        {
            EliteRegistry.Add(this);
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
        }

        private void OnDisable()
        {
            EliteRegistry.Remove(this);
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
        }

        public void Initialise(EliteSceneContext context)
        {
            Context = context;
            Health.SetMax(data.maxHealth);
            Transform spawn = context.bossSpawn != null ? context.bossSpawn : context.RandomEntry();
            Motor.Warp(spawn.position, 8f);
            if (Player != null) Player.TryGetComponent(out _playerBody);
            _nextThrow = Time.time + data.throwCooldown * 0.5f;
            Machine.ChangeState(Approach);
            PlaySound(data.roarCue, 1f);
            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(transform.position, 0.6f, global: true));
            if (bossAnnounced != null) bossAnnounced.Raise(Health);
        }

        public void BurnAtDawn()
        {
            if (_dying || !Health.IsAlive) return;
            Health.Invulnerable = false;
            Health.TakeDamage(new DamageInfo(Health.Current, DamageType.Sunlight, transform.position, Vector3.up, null));
        }

        private void Update()
        {
            if (_dying) { UpdateDying(); return; }
            if (Context == null) return;
            Machine.Tick(Time.deltaTime);
        }

        // ---------------- actions used by the states ----------------

        public bool CanThrow()
        {
            if (Player == null || rockPrefab == null || Time.time < _nextThrow) return false;
            Vector3 d = Player.position - transform.position; d.y = 0f;
            float dist = d.magnitude;
            if (dist < data.throwRange.x || dist > data.throwRange.y) return false;
            Vector3 from = hand != null ? hand.position : transform.position + Vector3.up * 5f;
            return !Physics.Linecast(from, Player.position + Vector3.up * 1.5f, occluders, QueryTriggerInteraction.Ignore);
        }

        public void ThrowRock()
        {
            float cdMult = _enraged ? data.enrageThrowCooldownMultiplier : 1f;
            _nextThrow = Time.time + data.throwCooldown * cdMult;
            if (Player == null) return;
            Vector3 target = Player.position;
            if (_playerBody != null)
            {
                Vector3 v = _playerBody.velocity; v.y = 0f;
                target += v * (data.rockFlightTime * data.throwLead);
            }
            if (Physics.Raycast(target + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore)) target = hit.point;
            Vector3 from = hand != null ? hand.position : transform.position + Vector3.up * 5f;
            TepegozRock rock = Instantiate(rockPrefab, from, Random.rotation);
            _airborne = rock;
            rock.Launch(from, target, data.rockFlightTime, data.rockDamage, data.rockRadius, Player, gameObject, soundChannel, rockImpactCue, data.rockHitRadius, OnRockIntercepted);
            PlaySound(data.throwCue, 1f);
        }

        private void OnRockIntercepted(TepegozRock rock)
        {
            if (_dying || !Health.IsAlive) return;
            spriteAnimator.Flash(0.18f);
            AnyRockIntercepted?.Invoke(this);
            AddStaggerBuildup(data.rockInterceptStagger);
        }

        public void Slam()
        {
            if (GateStanding)
            {
                Vector3 point = GateCentre + (transform.position - GateCentre).normalized * 0.5f + Vector3.up * 1.5f;
                Context.gate.TakeDamage(new DamageInfo(data.gateDamage, DamageType.Melee, point, (GateCentre - transform.position).normalized, gameObject));
            }
            PlaySound(data.slamCue, 1f);
            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(transform.position, data.slamShake, global: false));

            // Shockwave: only the ground in front of the gate, not up on the wall walk.
            Transform p = Player;
            if (p == null) return;
            Vector3 d = p.position - transform.position;
            if (Mathf.Abs(d.y) > 2f) return;
            d.y = 0f;
            if (d.sqrMagnitude <= data.shockRadius * data.shockRadius && p.TryGetComponent(out IDamageable target) && target.CanTakeDamage)
                target.TakeDamage(new DamageInfo(data.shockDamage, DamageType.Melee, p.position + Vector3.up, d.normalized, gameObject));
        }

        public void TickFootsteps(float dt)
        {
            if (Motor.SpeedFraction < 0.2f) return;
            _stepTimer -= dt;
            if (_stepTimer > 0f) return;
            _stepTimer = data.stepInterval;
            PlaySound(data.stepCue, 1f);
            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(transform.position, 0.25f, global: false));
        }

        public void PlaySound(SoundCue cue, float volume)
        {
            if (soundChannel != null) soundChannel.Play(cue, transform.position + Vector3.up * 4f, volume);
        }

        // ---------------- damage, stagger, death ----------------

        private void OnDamaged(DamageInfo info)
        {
            spriteAnimator.Flash();
            if (_dying || !Health.IsAlive) return;
            if (!_enraged && Health.Normalized <= data.enrageThreshold) EnterEnrage();
            if (!info.IsCritical || Machine.IsIn(Stagger)) return;
            AddStaggerBuildup(info.Amount);
        }

        private void EnterEnrage()
        {
            _enraged = true;
            if (spriteAnimator != null) spriteAnimator.SetEyeBoost(data.enrageEyeBoost);
            PlaySound(data.roarCue, 1.25f);
            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(transform.position, 1.15f, global: true));
            // Immediate roar shockwave on ground-level player if very close.
            Transform p = Player;
            if (p != null)
            {
                Vector3 d = p.position - transform.position;
                if (Mathf.Abs(d.y) <= 2.5f && d.sqrMagnitude <= data.shockRadius * data.shockRadius &&
                    p.TryGetComponent(out IDamageable target) && target.CanTakeDamage)
                    target.TakeDamage(new DamageInfo(data.shockDamage * 0.6f, DamageType.Melee, p.position + Vector3.up, d.normalized, gameObject));
            }
            AnyEnraged?.Invoke(this);
        }

        private void AddStaggerBuildup(float amount)
        {
            if (amount <= 0f || Machine.IsIn(Stagger)) return;
            // Leaky bucket: eye damage drains at threshold/window per second, so any burst of
            // `staggerDamage` within roughly `staggerWindow` seconds counts, wherever it starts.
            float drain = (Time.time - _eyeLastTime) * data.staggerDamage / data.staggerWindow;
            _eyeDamage = Mathf.Max(0f, _eyeDamage - drain) + amount;
            _eyeLastTime = Time.time;
            if (_eyeDamage >= data.staggerDamage && Time.time >= _nextStaggerAllowed)
            {
                _eyeDamage = 0f;
                _nextStaggerAllowed = Time.time + data.staggerDuration + data.staggerCooldown;
                Machine.ChangeState(Stagger);
            }
        }

        private void OnDied(DamageInfo info)
        {
            _dying = true;
            if (_airborne != null) Destroy(_airborne.gameObject);
            _dyingTime = 0f;
            Motor.DisableNavigation();
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (eyeCollider != null) eyeCollider.enabled = false;
            spriteAnimator.SpeedFactor = 1f;
            spriteAnimator.Play(data.deathFrames, data.deathFrames.Length / data.deathDuration, loop: false);
            if (info.Type != DamageType.Sunlight) PlaySound(data.deathCue, 1f);
            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(transform.position, 1f, global: true));
        }

        private void UpdateDying()
        {
            _dyingTime += Time.deltaTime;
            if (_dyingTime > data.deathDuration + 2f) transform.position += Vector3.down * (Time.deltaTime * 1.5f);
            if (_dyingTime > data.deathDuration + 6f) Destroy(gameObject);
        }
    }
}
