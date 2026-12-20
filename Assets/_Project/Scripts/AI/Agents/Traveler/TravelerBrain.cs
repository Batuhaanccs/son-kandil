using SonKandil.AI.Core;
using SonKandil.AI.Horde;
using SonKandil.AI.Perception;
using SonKandil.Combat;
using SonKandil.Core.Noise;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    [RequireComponent(typeof(NavAgentMotor), typeof(Health))]
    [RequireComponent(typeof(VisionSensor), typeof(HearingSensor))]
    public sealed class TravelerBrain : MonoBehaviour, IInteractable
    {
        [SerializeField] private TravelerData data;
        [SerializeField] private GameObject waitingMarker;

        public TravelerData Data => data;
        public TravelerProfile Profile { get; private set; }
        public TravelerSceneContext Context { get; private set; }
        public NavAgentMotor Motor { get; private set; }
        public Health Health { get; private set; }
        public Transform Shelter { get; internal set; }
        public Transform WaitPoint { get; internal set; }
        public bool IsAnonymous { get; private set; }
        public bool IsCarried { get; private set; }
        public bool IsFleeing => !IsCarried && Machine.Current is TravelerFleeState;
        public bool IsAvailablePrey => isActiveAndEnabled && Context != null && !_finished &&
            !IsCarried && Health.IsAlive && !IsInside && !Motor.IsClimbing;
        public string StateName => IsCarried ? "Carried" : Machine.Current != null ? Machine.Current.Name : "-";
        public bool IsSheltered => Machine.Current is TravelerShelteredState;
        public bool IsCowering => IsCarried || Machine.Current is TravelerCowerState;
        public bool IsInside => Context != null && (Context.Inside(transform.position) ||
            (Context.wicketInside != null && Vector3.Distance(transform.position, Context.wicketInside.position) <= data.shelterReachDistance) ||
            Machine.Current is TravelerSeekShelterState || IsSheltered);
        public bool IsWaiting => !IsCarried && Machine.Current is TravelerWaitAtGateState;
        public string DisplayName => Profile != null ? Profile.displayName : "Yolcu";
        public event System.Action<TravelerBrain, bool> Finished;

        internal StateMachine Machine { get; } = new();
        internal TravelerRoute Route { get; private set; }
        internal Vector3 Threat { get; private set; }
        internal bool Panicking => Time.time < _panicUntil;
        internal bool Escort { get; private set; }

        /// <summary>Escorted with the player close by: fear makes it stick to the player instead of running off.</summary>
        internal bool Brave
        {
            get
            {
                if (!Escort || !Machine.IsIn(Follow) || Context.player == null || Context.player.Value == null) return false;
                return (Context.player.Value.position - transform.position).sqrMagnitude <= data.escortLeash * data.escortLeash;
            }
        }
        internal bool Hold { get; private set; }
        internal TravelerApproachState Approach { get; private set; }
        internal TravelerWaitAtGateState Wait { get; private set; }
        internal TravelerFollowState Follow { get; private set; }
        internal TravelerFleeState Flee { get; private set; }
        internal TravelerCowerState Cower { get; private set; }
        internal TravelerSeekShelterState Seek { get; private set; }
        internal TravelerShelteredState Safe { get; private set; }
        private TravelerLostState _lost;
        private HearingSensor _ears;
        private VisionSensor _eyes;
        private float _panicUntil, _nextScan, _lastScan, _ignoreUntil;
        private bool _finished;
        private Transform _home;

        public void WalkHome()
        {
            Detach();
            _home = Context.FreeSlot(this, Context.spawnPoints, null, false);
            if (_home == null) { gameObject.SetActive(false); return; }
            _finished = true;
            Health.Invulnerable = true;
            WaitPoint = null;
            Mark(false);
            Machine.ChangeState(Approach);
            Route.Stop();
        }

        private void Awake()
        {
            TryGetComponent(out NavAgentMotor motor);
            TryGetComponent(out Health health);
            TryGetComponent(out _ears);
            TryGetComponent(out _eyes);
            Motor = motor;
            Health = health;
            Route = new TravelerRoute(this);
            Approach = new TravelerApproachState(this);
            Wait = new TravelerWaitAtGateState(this);
            Follow = new TravelerFollowState(this);
            Flee = new TravelerFleeState(this);
            Cower = new TravelerCowerState(this);
            Seek = new TravelerSeekShelterState(this);
            Safe = new TravelerShelteredState(this);
            _lost = new TravelerLostState(this);
        }

        public void Initialise(TravelerSceneContext context, TravelerProfile profile, bool anonymous = false)
        {
            Context = context;
            Profile = profile;
            IsAnonymous = anonymous || profile == null;
            Health.SetMax(data.maxHealth);
            _eyes.Range = data.threatVisionRange;
            _eyes.FieldOfView = data.fov;
            _ears.Sensitivity = data.hearingSensitivity;
            _lastScan = Time.time;
            Bind();
            Mark(false);
            Machine.ChangeState(Approach);
        }

        private bool _bound;

        private void OnEnable()
        {
            if (Context != null && !_finished && Health.IsAlive) Bind();
        }

        private void OnDisable()
        {
            Detach();
            Unbind();
        }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            Motor.Stuck += Route.OnStuck;
            Health.Died += OnDeath;
            _ears.Heard += Hear;
            TravelerRegistry.Add(this);
        }

        private void Unbind()
        {
            if (!_bound) return;
            _bound = false;
            Motor.Stuck -= Route.OnStuck;
            Health.Died -= OnDeath;
            _ears.Heard -= Hear;
            TravelerRegistry.Remove(this);
        }

        public bool CanInteract => !IsCarried && !_finished && Context != null && !IsInside &&
            (IsWaiting || IsCowering || IsFleeing || Machine.IsIn(Approach) || Machine.IsIn(Follow));
        public string Prompt => (Machine.IsIn(Follow) ? "Burada bekle\n" : "Yanıma gel\n") + DisplayName;
        public float HoldDuration => 0f;
        public bool RepeatHold => false;
        public void CompleteHold() { }

        public void Interact()
        {
            if (!CanInteract) return;
            Hold = Machine.IsIn(Follow);
            Escort = !Hold;
            _panicUntil = 0f;
            _ignoreUntil = Time.time + data.calmDownTime;
            Machine.ChangeState(Hold ? Wait : Follow);
        }

        internal void Mark(bool visible)
        {
            if (waitingMarker != null) waitingMarker.SetActive(visible);
        }

        internal void Call(bool scream)
        {
            Vector3 p = transform.position;
            if (Context.sound != null) Context.sound.Play(scream ? data.screamCue : data.callCue, p);
            if (Context.noise != null)
                Context.noise.Raise(new NoiseEvent(p, scream ? data.screamNoiseRadius : data.callNoiseRadius,
                    scream ? NoiseType.Scream : NoiseType.Footstep, gameObject));
        }

        private void Hear(NoiseEvent noise)
        {
            if (Context == null || _finished || IsInside || Panicking) return;
            if (noise.Type is NoiseType.Scream or NoiseType.Explosion or NoiseType.Gunshot)
                Alarm(noise.Position, data.panicDuration);
        }

        private void Alarm(Vector3 p, float duration)
        {
            if (Time.time < _ignoreUntil) return;
            Threat = p;
            _panicUntil = Mathf.Max(_panicUntil, Time.time + duration);
        }

        private Transform _carrier;
        private Vector3 _pickup;

        /// <summary>
        /// A creature grabs this traveler: navigation is switched off and the body follows
        /// <paramref name="taker"/> until <see cref="EndCarry"/>, <see cref="TryAbduct"/>, death or dawn.
        /// </summary>
        public bool BeginCarry(Transform taker)
        {
            if (taker == null || !IsAvailablePrey || !Motor.Agent.isOnNavMesh || Motor.Agent.isOnOffMeshLink) return false;
            Route.Stop();
            Mark(false);
            Hold = Escort = false;
            _pickup = transform.position;
            _carrier = taker;
            IsCarried = true;
            Motor.DisableNavigation();
            if (Context.sound != null)
                Context.sound.Play(data.abductCue != null ? data.abductCue : data.screamCue, _pickup);
            if (Context.noise != null)
                Context.noise.Raise(new NoiseEvent(_pickup, data.screamNoiseRadius, NoiseType.Scream, gameObject));
            return true;
        }

        private void LateUpdate()
        {
            if (!IsCarried) return;
            if (_carrier == null || !_carrier.gameObject.activeInHierarchy) { EndCarry(); return; }
            transform.SetPositionAndRotation(_carrier.position - _carrier.forward * data.carryOffset, _carrier.rotation);
        }

        /// <summary>Back on the ground near where the taker stood, on the NavMesh, navigation on again.</summary>
        private void Detach()
        {
            if (!IsCarried) return;
            IsCarried = false;
            Threat = _carrier != null ? _carrier.position : transform.position;
            _carrier = null;
            var agent = Motor.Agent;
            var filter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            transform.position = UnityEngine.AI.NavMesh.SamplePosition(transform.position, out var hit, data.sampleRadius, filter)
                ? hit.position : _pickup;
            agent.enabled = true;
            _lastScan = _nextScan = Time.time;
        }

        /// <summary>Dropped alive (the taker was hurt, scared off or died): panic and run for the gate.</summary>
        public void EndCarry()
        {
            if (!IsCarried) return;
            Detach();
            if (_finished || !isActiveAndEnabled) return;
            _panicUntil = Time.time + data.panicDuration;
            Machine.ChangeState(Flee);
            Flee.RunToGate();
        }

        /// <summary>Calmed and emboldened by the courtyard Kandil Flare: shakes off panic and runs for the gate.</summary>
        public void Rally(float calmSeconds)
        {
            if (_finished || !isActiveAndEnabled || IsCarried || IsInside || !Health.IsAlive) return;
            _panicUntil = 0f;
            _ignoreUntil = Mathf.Max(_ignoreUntil, Time.time + calmSeconds);
            if (Machine.IsIn(Flee) || Machine.IsIn(Cower))
                Machine.ChangeState(Approach);
        }

        private void Update()
        {
            if (IsCarried) return;
            if (Context == null || Time.deltaTime <= 0f || Motor.IsClimbing) return;
            if (_home != null && Time.time >= _nextScan)
            {
                _nextScan = Time.time + data.scanInterval;
                if (Vector3.Distance(transform.position, _home.position) <= data.shelterReachDistance ||
                    !Route.Move(_home.position, data.walkSpeed)) gameObject.SetActive(false);
                return;
            }
            if (_finished) return;
            if (IsInside && !Machine.IsIn(Seek))
            {
                Escort = Hold = false;
                Machine.ChangeState(Seek);
                _nextScan = Time.time;
            }
            if (Time.time < _nextScan) return;
            float dt = Time.time - _lastScan;
            _lastScan = Time.time;
            _nextScan = Time.time + data.scanInterval;
            if (!Motor.Agent.isOnNavMesh && !Motor.Warp(transform.position, data.sampleRadius)) return;
            Scan(dt);
            if (_finished) return;
            // The escort may open the wicket from outside or leave the traveler waiting at the threshold.
            // Commit to the crossing even if the player stays outside or turns back to fight.
            if (!IsInside && (Escort || Hold))
            {
                bool crossing = Machine.IsIn(Approach);
                bool near = Context.wicketOutside != null && (Context.wicketOutside.position - transform.position).sqrMagnitude
                    <= data.wicketEntryRange * data.wicketEntryRange;
                if (Context.IsOpen && Context.wicketInside != null && (crossing || near) &&
                    Route.Move(Context.wicketInside.position, data.runSpeed))
                {
                    WaitPoint = null;
                    Machine.ChangeState(Approach);
                    return;
                }
                if (crossing)
                {
                    Route.Stop();
                    Machine.ChangeState(Hold ? Wait : Follow);
                    return;
                }
            }
            if (!IsInside && Panicking && !IsCowering && !Machine.IsIn(Flee) && !Brave) Machine.ChangeState(Flee);
            Machine.Tick(dt);
        }

        private void Scan(float dt)
        {
            float best = data.threatRadius * data.threatRadius;
            float touch = data.attackTouchRadius * data.attackTouchRadius;
            Transform attacker = null;
            if (Context.horde != null)
                foreach (HordeAgent a in Context.horde.Agents)
                {
                    if (a == null || !a.isActiveAndEnabled || a.State == HordeAgent.AgentState.Dying || !a.Health.IsAlive) continue;
                    float d = (a.transform.position - transform.position).sqrMagnitude;
                    if (d <= touch && Motor.Agent.isOnNavMesh && !Motor.Agent.Raycast(a.transform.position, out _))
                    {
                        touch = d;
                        attacker = a.transform;
                    }
                    Consider(a.transform, d, ref best);
                }
            foreach (IEliteAgent e in EliteRegistry.All)
            {
                if (e is not MonoBehaviour actor || actor == null || !actor.isActiveAndEnabled ||
                    e.Health == null || !e.Health.IsAlive || e.StateName == "Away") continue;
                Consider(e.transform, (e.transform.position - transform.position).sqrMagnitude, ref best);
            }
            if (attacker == null) return;
            Alarm(attacker.position, data.panicDuration);
            Health.TakeDamage(new DamageInfo(data.damagePerSecondFromHorde * dt, DamageType.Melee,
                transform.position, (transform.position - attacker.position).normalized, attacker.gameObject));
        }

        private void Consider(Transform target, float distance, ref float best)
        {
            if (distance > best || !_eyes.CanSee(target, out Vector3 p)) return;
            best = distance;
            Alarm(p, Mathf.Max(data.panicDuration, data.calmDownTime));
        }

        private void OnDeath(DamageInfo hit) => Machine.ChangeState(_lost);

        /// <summary>Sunrise: the creatures burn, so a traveler still alive outside simply walks in. It counts as rescued.</summary>
        public void ArriveAtDawn()
        {
            if (_finished || !Health.IsAlive) return;
            Finish(true);
            gameObject.SetActive(false);
        }

        public bool TryAbduct()
        {
            if (Context == null || _finished || (!IsCarried && IsInside) || !isActiveAndEnabled) return false;
            Machine.ChangeState(_lost);
            return true;
        }

        internal void Finish(bool rescued)
        {
            if (_finished) return;
            _finished = true;
            Health.Invulnerable = true;
            Detach();
            Route.Stop();
            Finished?.Invoke(this, rescued);
            if (!rescued) gameObject.SetActive(false);
        }
    }
}
