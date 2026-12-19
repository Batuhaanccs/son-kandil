using SonKandil.AI.Agents.Traveler;
using SonKandil.AI.Core;
using SonKandil.AI.Perception;
using SonKandil.Combat;
using SonKandil.Core.Noise;
using UnityEngine;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>
    /// The Gulyabani: a hunter that lurks in the graveyard or the ruins, then stalks the player wherever
    /// they are (round the outside, or over the wall), getting behind them before it pounces. It
    /// investigates noises, chases and strikes, and flees over the wall when badly hurt, returning later.
    /// Sense → think → act: senses feed <see cref="Awareness"/>, global rules pick urgent transitions
    /// (flee, alert), the current state does the rest. Every value comes from <see cref="GulyabaniData"/>.
    /// </summary>
    [RequireComponent(typeof(NavAgentMotor), typeof(Health))]
    public sealed class GulyabaniBrain : MonoBehaviour, IEliteAgent, IShovable
    {
        [SerializeField] private GulyabaniData data;
        [SerializeField] private VisionSensor vision;
        [SerializeField] private HearingSensor hearing;
        [SerializeField] private BillboardSpriteAnimator spriteAnimator;
        [SerializeField] private Collider bodyCollider;
        [SerializeField] private SonKandil.Core.Audio.SoundEventChannel soundChannel;

        public GulyabaniData Data => data;
        public VisionSensor Vision => vision;
        public NavAgentMotor Motor { get; private set; }
        public Health Health { get; private set; }
        public int GoldReward => data.goldReward;
        public BillboardSpriteAnimator Sprite => spriteAnimator;
        public Awareness Awareness { get; } = new();
        public EliteSceneContext Context { get; private set; }
        public StateMachine Machine { get; } = new();
        /// <summary>True when it can see its current prey (the player, a guard or a traveler).</summary>
        public bool CanSeePrey { get; private set; }
        public bool CanSeePlayer => CanSeePrey && _prey == null;
        /// <summary>What it is hunting: the player, or an exposed guard or traveler while the player is far.</summary>
        public Transform Prey => _prey != null ? _prey : Player;
        public bool HuntingGuard => _prey != null && _traveler == null;
        public bool FledThisVisit { get; set; }
        public float NextAttackTime { get; set; }

        public GulyabaniStalkState Stalk { get; private set; }
        public GulyabaniPatrolState Patrol { get; private set; }
        public GulyabaniInvestigateState Investigate { get; private set; }
        public GulyabaniChaseState Chase { get; private set; }
        public GulyabaniAttackState Attack { get; private set; }
        public GulyabaniFleeState Flee { get; private set; }
        public GulyabaniAwayState Away { get; private set; }

        public string StateName => _dying ? "Dying" : Machine.Current != null ? Machine.Current.Name : "-";

        private bool _dying;
        private float _dyingTime;
        private Transform _prey;      // null selects the player
        private TravelerBrain _traveler;
        private Health _preyHealth;
        private float _preyCheck;

        public Transform Player => Context != null && Context.player != null ? Context.player.Value : null;

        private void Awake()
        {
            Motor = GetComponent<NavAgentMotor>();
            Health = GetComponent<Health>();
            Stalk = new GulyabaniStalkState(this);
            Patrol = new GulyabaniPatrolState(this);
            Investigate = new GulyabaniInvestigateState(this);
            Chase = new GulyabaniChaseState(this);
            Attack = new GulyabaniAttackState(this);
            Flee = new GulyabaniFleeState(this);
            Away = new GulyabaniAwayState(this);
        }

        private void OnEnable()
        {
            EliteRegistry.Add(this);
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            if (hearing != null) hearing.Heard += OnHeard;
            Motor.Stuck += OnStuck;
        }

        private void OnDisable()
        {
            EliteRegistry.Remove(this);
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
            if (hearing != null) hearing.Heard -= OnHeard;
            Motor.Stuck -= OnStuck;
        }

        public void Initialise(EliteSceneContext context)
        {
            Context = context;
            Health.SetMax(data.maxHealth);
            vision.Range = data.visionRange;
            vision.FieldOfView = data.fieldOfView;
            hearing.Sensitivity = data.hearingSensitivity;
            Awareness.SightGainPerSecond = data.sightGainPerSecond;
            Awareness.DecayPerSecond = data.suspicionDecayPerSecond;
            Awareness.SuspiciousThreshold = data.suspiciousThreshold;
            Awareness.HeardSuspicion = data.heardSuspicion;
            EnterFromOutside();
        }

        /// <summary>Appear at a lurking spot outside (graveyard, ruins) and start the hunt.</summary>
        public void EnterFromOutside()
        {
            Transform entry = Context.RandomLurk();
            Motor.Warp(entry.position);
            FledThisVisit = false;
            Awareness.Reset();
            spriteAnimator.SetVisible(true);
            if (bodyCollider != null) bodyCollider.enabled = true;
            Machine.ChangeState(Stalk);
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
            float dt = Time.deltaTime;

            // --- Choose the prey, then sense it
            bool active = !Machine.IsIn(Away);
            UpdatePrey(dt);
            Transform prey = Prey;
            Vector3 seenAt = default;
            CanSeePrey = active && vision.CanSee(prey, out seenAt);
            float dist01 = prey != null ? Mathf.Clamp01(Vector3.Distance(transform.position, prey.position) / data.visionRange) : 1f;
            Awareness.Tick(dt, CanSeePrey, CanSeePrey ? seenAt : default, dist01);

            // --- Global transitions (priority order)
            if (active)
            {
                bool calm = Machine.IsIn(Patrol) || Machine.IsIn(Investigate);
                if (!FledThisVisit && !Machine.IsIn(Flee) && Health.Normalized <= data.fleeHealthFraction)
                    Machine.ChangeState(Flee);
                else if (calm && Awareness.Level == AwarenessLevel.Alerted)
                    Machine.ChangeState(Chase);
                else if (Machine.IsIn(Patrol) && Awareness.Level == AwarenessLevel.Suspicious && Awareness.HasLastKnown)
                    Machine.ChangeState(Investigate);
            }

            // --- Act
            Machine.Tick(dt);

            // Animation follows the agent's real speed (rubric: animation tracks NavMeshAgent velocity)
            if (!Machine.IsIn(Attack)) spriteAnimator.SpeedFactor = Mathf.Max(0.15f, Motor.SpeedFraction);
        }

        /// <summary>
        /// Usually the player. While stalking, an exposed target standing much closer than the player (and in
        /// range) becomes the prey; the player takes over again when they come close, shoot it, or the
        /// Al karısı screams. Drop invalid targets immediately.
        /// </summary>
        private void UpdatePrey(float dt)
        {
            if (_prey != null && (_preyHealth == null || !_preyHealth.IsAlive || !_prey.gameObject.activeInHierarchy ||
                (_traveler != null && !_traveler.IsAvailablePrey))) SetPrey(null);
            _preyCheck -= dt;
            if (_preyCheck > 0f || Machine.IsIn(Attack)) return;
            _preyCheck = 0.5f;

            Transform player = Player;
            float playerDist = player != null ? Vector3.Distance(transform.position, player.position) : float.MaxValue;
            if (_prey != null)
            {
                float preyDist = Vector3.Distance(transform.position, _prey.position);
                if (playerDist < preyDist * 0.5f || playerDist < data.cornerDistance * 2f) SetPrey(null);
                return;
            }
            if (!Machine.IsIn(Stalk) || playerDist < data.cornerDistance * 2f) return;

            Transform best = null;
            float bestDist = Mathf.Min(data.guardHuntRange, playerDist * data.guardPreferFactor);
            if (Context.guards != null)
            {
                foreach (var g in Context.guards.Guards)
                {
                    if (g == null || !g.isActiveAndEnabled || !g.Health.IsAlive) continue;
                    float d = Vector3.Distance(transform.position, g.transform.position);
                    if (d < bestDist) { best = g.transform; bestDist = d; }
                }
            }
            var travelers = TravelerRegistry.All;
            for (int i = 0; i < travelers.Count; i++)
            {
                TravelerBrain t = travelers[i];
                if (t == null || !t.IsAvailablePrey) continue;
                float d = Vector3.Distance(transform.position, t.transform.position);
                if (d < bestDist) { best = t.transform; bestDist = d; }
            }
            if (best != null) SetPrey(best);
        }

        private void SetPrey(Transform target)
        {
            if (target == _prey) return;
            _prey = target;
            _preyHealth = null;
            _traveler = null;
            if (target == null) return;
            target.TryGetComponent(out _preyHealth);
            target.TryGetComponent(out _traveler);
            Awareness.Alert(target.position);
        }

        public void PlayWalk() => spriteAnimator.Play(data.walkFrames, data.walkFps, loop: true, restart: false);

        private void OnHeard(NoiseEvent noise)
        {
            if (_dying || Machine.IsIn(Away) || Machine.IsIn(Flee)) return;
            // The Al karısı's shriek is an alarm: it gives away the player, wherever this hunter is.
            if (noise.Type == NoiseType.Scream && (noise.Source == null || !noise.Source.TryGetComponent<Traveler.TravelerBrain>(out _)) && Player != null && !Machine.IsIn(Attack))
            {
                SetPrey(null);
                Awareness.Alert(Player.position);
                if (!Machine.IsIn(Chase)) Machine.ChangeState(Chase);
                return;
            }
            Awareness.OnHeard(noise.Position);
            if (Machine.IsIn(Investigate)) Investigate.Retarget(noise.Position);
        }

        private void OnDamaged(DamageInfo info)
        {
            spriteAnimator.Flash();
            if (info.Type == DamageType.Sunlight) return;
            // Being shot gives away the shooter, and makes them the prey (the player or a guard).
            if (info.Source != null && !Machine.IsIn(Attack))
            {
                if (Player != null && info.Source.transform.root == Player.root) SetPrey(null);
                else if (info.Source.TryGetComponent(out SonKandil.AI.Agents.Guard.GuardBrain guard) && guard.Health.IsAlive) SetPrey(guard.transform);
            }
            Vector3 from = info.Source != null ? info.Source.transform.position : transform.position - info.Direction * 5f;
            Awareness.Alert(from);
            if (Machine.IsIn(Patrol) || Machine.IsIn(Investigate) || Machine.IsIn(Stalk)) Machine.ChangeState(Chase);
        }

        private void OnStuck()
        {
            // Never stand still against geometry: the current state picks a fresh goal.
            if (Machine.IsIn(Patrol)) Patrol.PickNext();
            else if (Machine.IsIn(Stalk)) Stalk.Enter(); // pick a fresh flank side and repath
            else if (Machine.IsIn(Investigate)) Machine.ChangeState(Patrol);
        }

        private void OnDied(DamageInfo info)
        {
            _dying = true;
            _dyingTime = 0f;
            Motor.DisableNavigation();
            if (bodyCollider != null) bodyCollider.enabled = false;
            spriteAnimator.SetVisible(true);
            spriteAnimator.Play(data.deathFrames, data.deathFrames.Length / data.deathDuration, loop: false);
        }

        private void UpdateDying()
        {
            _dyingTime += Time.deltaTime;
            if (_dyingTime > data.deathDuration) transform.position += Vector3.down * (Time.deltaTime * 1.2f);
            if (_dyingTime > data.deathDuration + 2f) Destroy(gameObject);
        }

        /// <summary>A shove interrupts its strike and pushes it back a little (it is big: half the knock-back).</summary>
        public void Shove(Vector3 direction, float speed, float stunSeconds)
        {
            if (_dying || Machine.IsIn(Away) || !Motor.Agent.isOnNavMesh) return;
            Motor.Agent.velocity = direction * (speed * 0.5f);
            NextAttackTime = Mathf.Max(NextAttackTime, Time.time + stunSeconds);
            if (Machine.IsIn(Attack)) Machine.ChangeState(Chase);
        }

        /// <summary>Hide outside the walls (after a successful escape).</summary>
        public void SetHidden(bool hidden)
        {
            spriteAnimator.SetVisible(!hidden);
            if (bodyCollider != null) bodyCollider.enabled = !hidden;
        }

        /// <summary>Plays a voice cue at the creature (no-op when no channel or cue is set).</summary>
        public void PlaySound(SonKandil.Core.Audio.SoundCue cue)
        {
            if (soundChannel != null) soundChannel.Play(cue, transform.position + Vector3.up * 1.5f);
        }
    }
}
