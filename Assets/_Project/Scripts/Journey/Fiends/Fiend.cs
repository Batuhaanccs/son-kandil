using System;
using SonKandil.AI.Core;
using SonKandil.AI.Perception;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Noise;
using SonKandil.Core.Pooling;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.Journey
{
    /// <summary>
    /// A creature of the journey: a NavMesh agent with sight (range, cone, line of sight), hearing and
    /// an alert call, driven by a state machine (patrol, search, chase, attack, flinch, reel, dead).
    /// One class serves every ordinary creature; <see cref="FiendData"/> decides how it fights.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Health))]
    public sealed class Fiend : MonoBehaviour, IShovable
    {
        [SerializeField] private FiendView view;
        [SerializeField] private VisionSensor vision;
        [SerializeField] private HearingSensor hearing;
        [SerializeField] private Collider[] bodies = Array.Empty<Collider>();
        [SerializeField] private Transform muzzle;
        [SerializeField] private PooledObject slamEffect;
        [SerializeField] private PooledObject deathEffect;
        [SerializeField] private PooledObject shards;
        [SerializeField] private SoundCue tearCue;

        public FiendData Data { get; private set; }
        /// <summary>The attack it is about to use: its own, or one a lord has chosen.</summary>
        public FiendData Move { get; private set; }
        public JourneyContext Context { get; private set; }
        public FiendView View => view;
        public Health Health { get; private set; }
        public StateMachine Machine { get; } = new();

        public FiendPatrolState Patrol { get; private set; }
        public FiendSearchState Search { get; private set; }
        public FiendChaseState Chase { get; private set; }
        public FiendAttackState Attack { get; private set; }
        public FiendFlinchState Flinch { get; private set; }
        public FiendReelState Reel { get; private set; }
        public FiendDeadState Dead { get; private set; }

        public Vector3 Home { get; private set; }
        public Vector3 LastKnown { get; private set; }
        public bool SeesPlayer { get; private set; }
        public float SecondsSinceSeen { get; private set; }
        public float PlayerDistance { get; private set; }
        public bool AttackReady => Time.time >= _nextAttack;
        public bool IsReeling => Machine.IsIn(Reel);
        public bool IsAlive => Health.IsAlive;
        /// <summary>Has noticed somebody: neither dozing nor searching.</summary>
        public bool IsAlert => IsAlive && !Machine.IsIn(Patrol) && !Machine.IsIn(Search);
        public bool IsBurning => Time.time < _burnUntil;
        /// <summary>1 = normal; a shaman's drum raises it for a while.</summary>
        public float Fervor => Time.time < _fervorUntil ? 1.35f : 1f;
        public Vector3 Muzzle => muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.3f;
        public bool HasArrived => !_agent.isOnNavMesh || (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + .4f);

        private NavMeshAgent _agent;
        private float _nextAttack, _nextLook, _burnUntil, _burnTick, _fervorUntil, _pain, _blow, _blowAt;
        private bool _reeled, _executed;
        private Vector3 _shove;
        private IMoveChooser _chooser;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            Health = GetComponent<Health>();
            TryGetComponent(out _chooser);
        }

        public void Initialise(JourneyContext context, FiendData data, bool alerted)
        {
            Context = context;
            Data = Move = data;
            Home = LastKnown = transform.position;
            Health.SetMax(data.maxHealth);
            vision.Range = data.sightRange;
            vision.FieldOfView = data.sightAngle;
            hearing.Sensitivity = data.hearing;
            _agent.acceleration = data.acceleration;
            _agent.baseOffset = 0f;
            _agent.updateRotation = true;
            _agent.angularSpeed = 540f;
            _agent.avoidancePriority = UnityEngine.Random.Range(30, 70);
            view.Initialise(this);

            Patrol = new FiendPatrolState(this);
            Search = new FiendSearchState(this);
            Chase = new FiendChaseState(this);
            Attack = new FiendAttackState(this);
            Flinch = new FiendFlinchState(this);
            Reel = new FiendReelState(this);
            Dead = new FiendDeadState(this);

            hearing.Heard += OnHeard;
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            _nextAttack = Time.time + UnityEngine.Random.Range(.3f, 1f);
            _chooser?.Begin(this);
            ChooseMove();
            if (alerted)
            {
                Remember();
                Machine.ChangeState(Chase);
            }
            else Machine.ChangeState(Patrol);
        }

        private void OnDestroy()
        {
            if (Context == null) return;
            hearing.Heard -= OnHeard;
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
        }

        private void Update()
        {
            if (Context == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (IsAlive)
            {
                PlayerDistance = Vector3.Distance(transform.position, Context.Player.position);
                SecondsSinceSeen += dt;
                _pain = Mathf.MoveTowards(_pain, 0f, Data.flinchDamage * dt);
                if (Time.time >= _nextLook)
                {
                    // Staggered senses: a dozen looks a second is plenty, and far creatures look less often.
                    _nextLook = Time.time + (PlayerDistance > 30f ? .3f : .08f);
                    bool aware = Machine.Current != Patrol;
                    vision.FieldOfView = aware ? 360f : Data.sightAngle;
                    SeesPlayer = Context.PlayerHealth.IsAlive && vision.CanSee(Context.Player, out _);
                }
                if (IsBurning && Time.time >= _burnTick)
                {
                    _burnTick = Time.time + .5f;
                    Health.TakeDamage(new DamageInfo(4f, DamageType.Fire, Muzzle, Vector3.up, Context.Player.gameObject));
                }
                if (_shove.sqrMagnitude > .01f)
                {
                    Slide(_shove * dt);
                    _shove = Vector3.MoveTowards(_shove, Vector3.zero, 26f * dt);
                }
            }
            Machine.Tick(dt);
        }

        // ---- Senses --------------------------------------------------------------------------

        public void Remember()
        {
            LastKnown = Context.Player.position;
            SecondsSinceSeen = 0f;
        }

        public void NoticePlayer()
        {
            Remember();
            Voice(Data.alertCue);
            Machine.ChangeState(Chase);
            // Call the others: they learn the place, not the player, unless they can see for themselves.
            foreach (Fiend other in Context.Fiends)
                if (other != this && (other.transform.position - transform.position).sqrMagnitude < Data.alertRadius * Data.alertRadius)
                    other.HearCall(LastKnown);
        }

        private void HearCall(Vector3 place)
        {
            if (!IsAlive || Machine.Current != Patrol) return;
            LastKnown = place;
            Machine.ChangeState(Search);
        }

        private void OnHeard(NoiseEvent noise)
        {
            if (!IsAlive || (Machine.Current != Patrol && Machine.Current != Search)) return;
            LastKnown = noise.Position;
            if (Machine.IsIn(Search)) MoveTo(LastKnown, Data.chaseSpeed * .6f);
            else Machine.ChangeState(Search);
        }

        public float Facing(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            return Vector3.Dot(transform.forward, d.normalized);
        }

        // ---- Movement ------------------------------------------------------------------------

        public bool MoveTo(Vector3 point, float speed)
        {
            if (!_agent.isOnNavMesh) return false;
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 2.5f, NavMesh.AllAreas)) return false;
            _agent.isStopped = false;
            _agent.speed = speed;
            return _agent.SetDestination(hit.position);
        }

        public void Stop()
        {
            if (!_agent.isOnNavMesh) return;
            _agent.isStopped = true;
            _agent.ResetPath();
            _agent.velocity = Vector3.zero;
        }

        public Vector3 GroundVelocity => _agent.enabled ? _agent.velocity : Vector3.zero;

        public void Face(Vector3 point, float degreesPerSecond)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < .001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degreesPerSecond * Time.deltaTime);
        }

        /// <summary>Moves along the NavMesh without a path (charge, knock-back). Never leaves the level.</summary>
        public void Slide(Vector3 delta)
        {
            if (_agent.enabled && _agent.isOnNavMesh) _agent.Move(delta);
        }

        /// <summary>Leaping: the agent lets go of the ground until it lands.</summary>
        public void SetFlight(bool flying)
        {
            if (_agent.enabled == !flying) return;
            if (flying) { _agent.enabled = false; return; }
            if (!IsAlive) return;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 6f, NavMesh.AllAreas)) transform.position = hit.position;
            _agent.enabled = true;
        }

        public Vector3 GroundNear(Vector3 wish, Vector3 fallback)
        {
            if (!NavMesh.SamplePosition(wish, out NavMeshHit hit, 3f, NavMesh.AllAreas)) return fallback;
            // Only leap where it could also have walked.
            return NavMesh.Raycast(fallback, hit.position, out NavMeshHit edge, NavMesh.AllAreas) ? edge.position : hit.position;
        }

        // ---- Fighting ------------------------------------------------------------------------

        public void StartCooldown() => _nextAttack = Time.time + Move.cooldown * UnityEngine.Random.Range(.8f, 1.25f) * Context.Hardship.Current.attackPause / Fervor;
        public void ChooseMove() { if (_chooser != null) Move = _chooser.Next(); }
        public void EndStrikeEarly() => Machine.ChangeState(Chase);

        public void HitPlayer(float damage, DamageType type, float push = 0f)
        {
            Vector3 dir = (Context.PlayerChest - transform.position).normalized;
            Context.PlayerHealth.TakeDamage(new DamageInfo(damage, type, Context.PlayerChest, dir, gameObject));
            if (push > 0f && Context.Player.TryGetComponent(out SonKandil.Player.PlayerMotor motor))
                motor.AddImpulse(new Vector3(dir.x, .35f, dir.z) * push);
        }

        public void Slam(float radius, float damage)
        {
            Context.Effect(slamEffect, transform.position + Vector3.up * .1f, Quaternion.identity);
            Context.Shake(transform.position, 1.4f);
            Vector3 d = Context.Player.position - transform.position;
            // Jumping over the shock is a valid answer.
            if (new Vector2(d.x, d.z).magnitude <= radius && d.y < 1.1f && d.y > -2f) HitPlayer(damage, DamageType.Melee, 8f);
        }

        /// <summary>The shaman's drum: fires up everyone nearby and calls new creatures out of the ground.</summary>
        public void BeatDrum()
        {
            Context.Shake(transform.position, .5f);
            foreach (Fiend f in Context.Fiends)
                if (f != this && (f.transform.position - transform.position).sqrMagnitude < 18f * 18f) f._fervorUntil = Time.time + 6f;
            Call(Move.summon, Move.summonCount, Move.summonLimit);
        }

        public void Call(FiendData kind, int count, int limit)
        {
            if (kind == null) return;
            for (int i = 0; i < count && Context.Alive < limit; i++)
            {
                Vector2 r = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(2.5f, 5f);
                Vector3 at = GroundNear(transform.position + new Vector3(r.x, 0f, r.y), transform.position);
                Context.Effect(slamEffect, at, Quaternion.identity);
                Context.Spawn(kind, at, transform.rotation, true);
            }
        }

        public void Ignite(float seconds)
        {
            _burnUntil = Mathf.Max(_burnUntil, Time.time + seconds);
            _burnTick = Time.time + .25f;
            view.Burn(seconds);
        }

        /// <summary>Yatagan on a reeling creature. Returns true if this blow was an execution.</summary>
        public bool TryExecute(Vector3 direction)
        {
            if (!IsAlive || !IsReeling) return false;
            _executed = true;
            Health.TakeDamage(new DamageInfo(Health.Max * 4f, DamageType.Melee, Muzzle, direction, Context.Player.gameObject, true));
            return true;
        }

        public void Shove(Vector3 direction, float speed, float stunSeconds)
        {
            if (!IsAlive) return;
            float weight = Mathf.Clamp(Data.maxHealth / 60f, .6f, 6f);
            _shove = direction * (speed / weight);
            if (stunSeconds > 0f && weight < 3f && Machine.Current != Reel) Machine.ChangeState(Flinch);
        }

        private void OnDamaged(DamageInfo info)
        {
            view.Flash();
            // The pellets of one shot arrive together and count as one blow.
            if (Time.time - _blowAt > .06f) _blow = 0f;
            _blowAt = Time.time;
            _blow += info.Amount;
            if (!IsAlive) return;
            Remember();
            _pain += info.Amount;
            if (Machine.Current == Patrol || Machine.Current == Search) NoticePlayer();
            if (!_reeled && Data.reelAt > 0f && Health.Normalized <= Data.reelAt && Machine.Current != Attack)
            {
                _reeled = true;
                Voice(Data.hurtCue);
                Machine.ChangeState(Reel);
            }
            else if (_pain >= Data.flinchDamage && Machine.Current != Reel && _agent.enabled)
            {
                _pain = 0f;
                Voice(Data.hurtCue);
                Machine.ChangeState(Flinch);
            }
        }

        private void OnDied(DamageInfo info)
        {
            Machine.ChangeState(Dead);
            Stop();
            _agent.enabled = false;
            if (Data.hover <= 0f && !Physics.Raycast(transform.position + Vector3.up * .2f, Vector3.down, .6f, 1 << 6) &&
                Physics.Raycast(transform.position + Vector3.up * .5f, Vector3.down, out RaycastHit floor, 20f, 1 << 6))
                transform.position = floor.point;
            foreach (Collider c in bodies) if (c != null) c.enabled = false;
            Voice(Data.deathCue);
            Context.Effect(deathEffect, Muzzle, Quaternion.identity);
            if (Data.tearAt > 0f && (_executed || _blow >= Data.tearAt * Health.Max)) Tear(info.Direction);
            Context.DropEmbers(Muzzle, IsBurning ? Data.embers * 2 : Data.embers, Data.emberFlame);
            if (_executed) Context.DropItem(PickupKind.Vigor, Muzzle);
            else if (Context.TryGetNeed(out PickupKind need)) Context.DropItem(need, Muzzle);
            else if (UnityEngine.Random.value < Data.dropChance) Context.DropItem(Data.drop, Muzzle);
            Context.ReportDeath(this);
        }

        private void Tear(Vector3 blow)
        {
            PooledObject torn = Context.Effect(shards, transform.position, Quaternion.identity);
            if (torn == null || !torn.TryGetComponent(out FiendShards pieces)) return;
            pieces.Break(view.Drawing, Data.hurtFrame, blow, Context.PlayerChest);
            view.Vanish();
            Context.Play(tearCue, Muzzle);
            Context.Shake(transform.position, .45f);
        }

        public void Voice(SoundCue cue) => Context.Play(cue, Muzzle, Data.voiceVolume);

        /// <summary>Frontal armour: bullets from the front lose part of their force.</summary>
        public float ArmorAgainst(Vector3 shotDirection)
        {
            if (Data.frontArmor <= 0f || IsBurning || IsReeling) return 0f;
            return Data.armorAllAround || Vector3.Dot(transform.forward, -shotDirection) > .25f ? Data.frontArmor : 0f;
        }
    }
}
