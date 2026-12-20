using SonKandil.AI.Agents.AlKarisi;
using SonKandil.AI.Agents.Gulyabani;
using SonKandil.AI.Agents.Tepegoz;
using SonKandil.AI.Core;
using SonKandil.AI.Horde;
using SonKandil.Combat;
using SonKandil.Core.Noise;
using SonKandil.Core.Omens;
using UnityEngine;

namespace SonKandil.AI.Agents.Guard
{
    /// <summary>
    /// A hired village musketeer, the ally NPC. Holds a post behind the gate and shoots through the
    /// portcullis at the swarm and at elite hunters; repairs the gate when there is nothing to shoot;
    /// reacts to danger (a hunter close by, or heavy wounds) by retreating to the kandil to heal.
    /// States: Post, Engage, Repair, Retreat (+ dying). Billboard sprite (front / back view) animated by an
    /// Animator: walk / run blend tree driven by the NavMeshAgent's real speed, plus aim, shoot, work,
    /// hit and death (see <see cref="GuardSpriteView"/>).
    /// </summary>
    [RequireComponent(typeof(NavAgentMotor), typeof(Health))]
    public sealed class GuardBrain : MonoBehaviour
    {
        [SerializeField] private GuardData data;
        [SerializeField] private NoiseEventChannel noise;
        [Tooltip("The night's omen shortens how far the guard can pick out a target (fog, eclipse). Optional.")]
        [SerializeField] private OmenEventChannel omenChannel;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform eye;
        [SerializeField] private Collider bodyCollider;
        [Tooltip("What blocks its line of sight (walls; not the portcullis, which it shoots through).")]
        [SerializeField] private LayerMask occluders;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int AimingId = Animator.StringToHash("Aiming");
        private static readonly int WorkingId = Animator.StringToHash("Working");
        private static readonly int ShootId = Animator.StringToHash("Shoot");
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int DeadId = Animator.StringToHash("Dead");

        public GuardData Data => data;
        public NavAgentMotor Motor { get; private set; }
        public Health Health { get; private set; }
        public StateMachine Machine { get; } = new();
        public GuardRoster Roster { get; private set; }
        public Transform Post { get; private set; }
        public Transform SafeSpot => Roster != null ? Roster.SafeSpot : null;
        public Transform RepairSpot => Roster != null ? Roster.RepairSpot : null;
        public Health GateHealth => Roster != null ? Roster.GateHealth : null;
        public string StateName => _dying ? "Dying" : Machine.Current != null ? Machine.Current.Name : "-";

        /// <summary>Current target (swarm creature or elite) in range and in sight, or null.</summary>
        public Transform Target { get; private set; }
        public bool InDanger { get; private set; }
        /// <summary>No danger for the calm-down time: safe to go back to work.</summary>
        public bool Calm => !InDanger && Time.time - _lastDanger >= data.calmDownTime;
        /// <summary>Only at night: by day the gate is repaired with gold, so free repairs would make that pointless.</summary>
        public bool GateNeedsRepair => Roster != null && Roster.IsNight && GateHealth != null && GateHealth.IsAlive && GateHealth.Normalized < data.repairBelow;

        public GuardPostState PostState { get; private set; }
        public GuardEngageState Engage { get; private set; }
        public GuardRepairState Repair { get; private set; }
        public GuardRetreatState Retreat { get; private set; }

        private Health _targetHealth;
        private float _targetAimHeight = 1f;
        private float _nextScan;
        private bool _dying;
        private float _lastDanger = float.NegativeInfinity;

        private void Awake()
        {
            Motor = GetComponent<NavAgentMotor>();
            Health = GetComponent<Health>();
            PostState = new GuardPostState(this);
            Engage = new GuardEngageState(this);
            Repair = new GuardRepairState(this);
            Retreat = new GuardRetreatState(this);
        }

        private void OnEnable()
        {
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            if (noise != null) noise.Raised += OnNoise;
        }

        private void OnDisable()
        {
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
            if (noise != null) noise.Raised -= OnNoise;
        }

        public void Initialise(GuardRoster roster, Transform post)
        {
            Roster = roster;
            Post = post;
            Health.SetMax(data.maxHealth * roster.HealthMultiplier);
            Machine.ChangeState(PostState);
        }

        /// <summary>Picks up a roster upgrade: the extra max health is added (and healed) at once.</summary>
        public void ApplyUpgrades()
        {
            float max = data.maxHealth * Roster.HealthMultiplier;
            float gained = max - Health.Max;
            Health.SetMax(max, refill: false);
            if (gained > 0f) Health.Heal(gained);
        }

        private void Update()
        {
            if (_dying || Roster == null) return;
            float dt = Time.deltaTime;

            // --- Sense (a few times a second, not every frame)
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + data.scanInterval;
                InDanger = HunterNearby();
                if (InDanger) _lastDanger = Time.time;
                PickTarget();
            }
            else if (_targetHealth != null && !_targetHealth.IsAlive) { Target = null; _targetHealth = null; }

            // --- Global rule: danger beats everything
            bool hurt = Health.Normalized <= data.retreatHealthFraction;
            if (!Machine.IsIn(Retreat) && (InDanger || hurt)) Machine.ChangeState(Retreat);

            // --- Act
            Machine.Tick(dt);

            // Blend tree follows the agent's real speed (rubric: animation tracks NavMeshAgent velocity).
            if (animator != null) animator.SetFloat(SpeedId, Motor.Velocity.magnitude, 0.1f, dt);
        }

        private bool HunterNearby()
        {
            float r2 = data.dangerRadius * data.dangerRadius;
            foreach (IEliteAgent e in EliteRegistry.All)
            {
                if (e is not GulyabaniBrain g || !g.Health.IsAlive || g.StateName == "Away") continue;
                if ((g.transform.position - transform.position).sqrMagnitude <= r2) return true;
            }
            return false;
        }

        /// <summary>Nearest living enemy in range and in sight: swarm creatures and visible elites.</summary>
        private void PickTarget()
        {
            Target = null;
            _targetHealth = null;
            float range = data.engageRange * (omenChannel != null ? omenChannel.VisionMultiplier : 1f);
            float best = range * range;
            HordeManager horde = Roster.Horde;
            if (horde != null)
            {
                foreach (HordeAgent a in horde.Agents)
                {
                    if (a == null || !a.isActiveAndEnabled || a.State == HordeAgent.AgentState.Dying || !a.Health.IsAlive) continue;
                    Consider(a.transform, a.Health, ref best, a.AimHeight);
                }
            }
            foreach (IEliteAgent e in EliteRegistry.All)
            {
                if (e.Health == null || !e.Health.IsAlive || e.StateName == "Away") continue;
                if (e is TepegozBrain) Consider(e.transform, e.Health, ref best, 3.2f);
                else if (e is GulyabaniBrain || e is AlKarisiBrain) Consider(e.transform, e.Health, ref best, 1.2f);
            }
        }

        private void Consider(Transform t, Health h, ref float best, float aimHeight = 1f)
        {
            float d2 = (t.position - transform.position).sqrMagnitude;
            if (d2 >= best || !CanSee(t, aimHeight)) return;
            best = d2;
            Target = t;
            _targetHealth = h;
            _targetAimHeight = aimHeight;
        }

        private bool CanSee(Transform t, float aimHeight = 1f)
        {
            Vector3 from = EyePosition;
            Vector3 to = t.position + Vector3.up * aimHeight;
            Vector3 d = to - from;
            return !Physics.Raycast(from, d.normalized, d.magnitude - 0.3f, occluders, QueryTriggerInteraction.Ignore);
        }

        private Vector3 EyePosition => eye != null ? eye.position : transform.position + Vector3.up * 1.5f;

        /// <summary>Shoots one musket ball at the current target with a little aim error (shared hitscan, like the player).</summary>
        public void FireAtTarget()
        {
            if (Target == null || data.weapon == null) return;
            Vector3 from = EyePosition;
            Vector3 dir = (Target.position + Vector3.up * _targetAimHeight - from).normalized;
            dir = Quaternion.Euler(Random.Range(-data.aimError, data.aimError), Random.Range(-data.aimError, data.aimError), 0f) * dir;
            ShotResult shot = HitscanResolver.Fire(from, dir, data.weapon, gameObject);
            Roster.ShowTracer(data.weapon, from, shot.EndPoint);
        }

        public void Regenerate(float dt)
        {
            if (data.regenPerSecond > 0f && Health.Normalized < 1f) Health.Heal(data.regenPerSecond * dt);
        }

        public void SetAiming(bool on) { if (animator != null) animator.SetBool(AimingId, on); }
        public void SetWorking(bool on) { if (animator != null) animator.SetBool(WorkingId, on); }
        public void PlayShoot() { if (animator != null) animator.SetTrigger(ShootId); }

        private void OnNoise(NoiseEvent alarm)
        {
            if (_dying || Roster == null || alarm.Type != NoiseType.Scream) return;
            if ((alarm.Position - transform.position).sqrMagnitude > alarm.Radius * alarm.Radius) return;
            _nextScan = 0f;
            if (Target == null && Machine.IsIn(PostState))
            {
                Vector3 direction = alarm.Position - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        private void OnDamaged(DamageInfo info)
        {
            if (animator != null && Health.IsAlive) animator.SetTrigger(HitId);
        }

        private void OnDied(DamageInfo info)
        {
            _dying = true;
            Machine.ChangeState(null);
            Motor.DisableNavigation();
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (animator != null) animator.SetBool(DeadId, true);
            if (Roster != null) Roster.Remove(this);
            Destroy(gameObject, 6f);
        }
    }
}
