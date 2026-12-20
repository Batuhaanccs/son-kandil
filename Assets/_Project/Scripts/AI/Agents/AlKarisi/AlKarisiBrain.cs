using SonKandil.AI.Core;
using SonKandil.AI.Agents.Traveler;
using SonKandil.Combat;
using SonKandil.Core.Noise;
using SonKandil.Core.Runtime;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.AI.Agents.AlKarisi
{
    /// <summary>
    /// The Al karısı: a saboteur, not a fighter. It climbs in where it is dark, creeps to the kandil
    /// along the darkest route (lit NavMesh areas cost more), and blows the flame out: while the
    /// kandil is out, kills pay half. If the player looks straight at it, shoots or shoves it, it
    /// shrieks (alarming the other hunters) and flees over the wall, returning later. On some visits
    /// it first goes for a traveler left outside and drags them into the dark (Abduct).
    /// States: Sneak → Snuff → Flee → Away, Sneak → Abduct → Flee, and Scream whenever it is caught.
    /// </summary>
    [RequireComponent(typeof(NavAgentMotor), typeof(Health))]
    public sealed class AlKarisiBrain : MonoBehaviour, IEliteAgent, IShovable, ITravelerTaker
    {
        [SerializeField] private AlKarisiData data;
        [SerializeField] private BillboardSpriteAnimator spriteAnimator;
        [SerializeField] private Collider bodyCollider;
        [SerializeField] private SonKandil.Core.Audio.SoundEventChannel soundChannel;
        [Tooltip("Raised when it screams (other hunters hear it).")]
        [SerializeField] private NoiseEventChannel noiseChannel;
        [Tooltip("What blocks the player's view of it.")]
        [SerializeField] private LayerMask occluders;
        [Tooltip("NavMesh area names priced by the light costs in the data.")]
        [SerializeField] private string kandilLightArea = "LitKandil";
        [SerializeField] private string lanternLightArea = "LitLantern";

        public AlKarisiData Data => data;
        public NavAgentMotor Motor { get; private set; }
        public Health Health { get; private set; }
        public int GoldReward => data.goldReward;
        public BillboardSpriteAnimator Sprite => spriteAnimator;
        public EliteSceneContext Context { get; private set; }
        public StateMachine Machine { get; } = new();
        public ISnuffableLight Kandil => Context != null ? Context.Kandil : null;
        public Transform Player => Context != null && Context.player != null ? Context.player.Value : null;

        /// <summary>0..1: how close the player is to spotting it (debug overlay).</summary>
        public float SpotProgress => data.spotTime > 0f ? Mathf.Clamp01(_spotTimer / data.spotTime) : 0f;
        public string StateName => _dying ? "Dying" : Machine.Current != null ? Machine.Current.Name : "-";

        public AlKarisiSneakState Sneak { get; private set; }
        public AlKarisiSnuffState Snuff { get; private set; }
        public AlKarisiScreamState Scream { get; private set; }
        public AlKarisiFleeState Flee { get; private set; }
        public AlKarisiAwayState Away { get; private set; }
        public AlKarisiAbductState Abduct { get; private set; }

        private int _kandilArea = -1, _lanternArea = -1;
        private float _spotTimer;
        private float _nextScan;
        private bool _hunt;
        private bool _dying;
        private float _dyingTime;

        private void Awake()
        {
            Motor = GetComponent<NavAgentMotor>();
            Health = GetComponent<Health>();
            Abduct = new AlKarisiAbductState(this);
            Sneak = new AlKarisiSneakState(this);
            Snuff = new AlKarisiSnuffState(this);
            Scream = new AlKarisiScreamState(this);
            Flee = new AlKarisiFleeState(this);
            Away = new AlKarisiAwayState(this);
            _kandilArea = NavMesh.GetAreaFromName(kandilLightArea);
            _lanternArea = NavMesh.GetAreaFromName(lanternLightArea);
        }

        private void OnEnable()
        {
            EliteRegistry.Add(this);
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
        }

        private void OnDisable()
        {
            Abduct.Exit(); // never leave a traveler hanging on a disabled body
            EliteRegistry.Remove(this);
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
        }

        public void Initialise(EliteSceneContext context)
        {
            Context = context;
            Health.SetMax(data.maxHealth);
            EnterFromOutside();
        }

        /// <summary>Appear outside (an entry point, or a hiding spot when hunting) and start creeping to the kandil.</summary>
        public void EnterFromOutside()
        {
            _hunt = data.abductWeight > 0f && Random.value <= data.abductWeight;
            // A hunting visit starts from a hiding spot out on the steppe, so it crosses the open
            // ground where travelers wait instead of climbing straight in at the wall.
            Transform start = _hunt && AnyPrey() ? Context.RandomLurk() : Context.RandomEntry();
            Motor.Warp(start.position);
            _spotTimer = 0f;
            _nextScan = 0f;
            SetHidden(false);
            Machine.ChangeState(Sneak);
        }

        public void BurnAtDawn()
        {
            if (_dying || !Health.IsAlive) return;
            Health.Invulnerable = false;
            Health.TakeDamage(new DamageInfo(Health.Current, DamageType.Sunlight, transform.position, Vector3.up, null));
        }

        /// <summary>
        /// Weighted path finding, NavMesh style: while sneaking, lit areas cost more so the planner
        /// prefers dark ground; when fleeing it no longer cares.
        /// </summary>
        public void ShunLight(bool shun)
        {
            NavMeshAgent agent = Motor.Agent;
            if (_kandilArea >= 0) agent.SetAreaCost(_kandilArea, shun ? data.kandilLightCost : 1f);
            if (_lanternArea >= 0) agent.SetAreaCost(_lanternArea, shun ? data.lanternLightCost : 1f);
        }

        private void Update()
        {
            if (_dying) { UpdateDying(); return; }
            if (Context == null) return;

            // Caught in the act? Only while it is still trying to be unseen.
            bool sneaking = Machine.IsIn(Sneak) || Machine.IsIn(Snuff);
            bool looked = sneaking && PlayerIsLookingAtMe();
            if (looked) _spotTimer += Time.deltaTime;
            else _spotTimer = Mathf.Max(0f, _spotTimer - Time.deltaTime);
            if (looked && _spotTimer >= data.spotTime) Machine.ChangeState(Scream);

            if (_hunt && Machine.IsIn(Sneak) && Time.time >= _nextScan && !Motor.IsClimbing)
            {
                _nextScan = Time.time + data.abductScanInterval;
                TravelerBrain closest = ClosestVisiblePrey();
                if (closest != null) TryTake(closest);
            }
            Machine.Tick(Time.deltaTime);
            if (Machine.IsIn(Sneak) || Machine.IsIn(Flee) || Machine.IsIn(Abduct)) spriteAnimator.SpeedFactor = Mathf.Max(0.15f, Motor.SpeedFraction);
        }

        /// <summary>Reverse sight check, cheap to expensive: range, full 3D aim angle (including pitch), then a raycast.</summary>
        private bool PlayerIsLookingAtMe()
        {
            Transform player = Player;
            if (player == null) return false;
            Camera cam = Camera.main;
            Vector3 eye = cam != null ? cam.transform.position : player.position + Vector3.up * 1.6f;
            Vector3 lookDir = cam != null ? cam.transform.forward : player.forward;
            Vector3 me = transform.position + Vector3.up * 1.2f;
            Vector3 delta = me - eye;
            if (delta.sqrMagnitude > data.spotRange * data.spotRange) return false;
            if (Vector3.Angle(lookDir, delta) > data.spotAngle) return false;
            return !Physics.Raycast(eye, delta.normalized, delta.magnitude - 0.3f, occluders, QueryTriggerInteraction.Ignore);
        }

        public void PlayWalk() => spriteAnimator.Play(data.walkFrames, data.walkFps, loop: true, restart: false);

        public void RaiseNoise(NoiseType type, float radius)
        {
            if (noiseChannel != null) noiseChannel.Raise(new NoiseEvent(transform.position, radius, type, gameObject));
        }

        private static bool AnyPrey()
        {
            var travelers = TravelerRegistry.All;
            for (int i = 0; i < travelers.Count; i++)
                if (travelers[i] != null && travelers[i].IsAvailablePrey) return true;
            return false;
        }

        private TravelerBrain ClosestVisiblePrey()
        {
            TravelerBrain closest = null;
            float best = float.PositiveInfinity;
            var travelers = TravelerRegistry.All;
            for (int i = 0; i < travelers.Count; i++)
            {
                TravelerBrain candidate = travelers[i];
                if (candidate == null || !candidate.IsAvailablePrey) continue;
                float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distance >= best || !Visible(candidate, data.abductRange, true)) continue;
                closest = candidate;
                best = distance;
            }
            return closest;
        }

        /// <summary>Range, field of view (optional), then a line of sight that only the traveler itself may block.</summary>
        internal bool Visible(TravelerBrain target, float range, bool checkFacing)
        {
            Vector3 delta = target.transform.position - transform.position;
            if (delta.sqrMagnitude > range * range) return false;
            if (checkFacing && Vector3.Angle(transform.forward, delta) > data.abductFov * 0.5f) return false;
            Vector3 eye = transform.position + Vector3.up * 1.2f;
            return !Physics.Linecast(eye, eye + delta, out var hit, occluders, QueryTriggerInteraction.Ignore) ||
                hit.transform.IsChildOf(target.transform);
        }

        public bool TryTake(TravelerBrain traveler)
        {
            if (_dying || !isActiveAndEnabled || !Machine.IsIn(Sneak) || Motor.IsClimbing ||
                traveler == null || !traveler.IsAvailablePrey || !Visible(traveler, data.abductRange, true)) return false;
            _hunt = false;
            Abduct.Target = traveler;
            Machine.ChangeState(Abduct);
            return true;
        }

        private void OnDamaged(DamageInfo info)
        {
            spriteAnimator.Flash();
            if (info.Type == DamageType.Sunlight || !Health.IsAlive) return;
            if (Machine.IsIn(Abduct)) Abduct.Interrupt();
            else if (Machine.IsIn(Sneak) || Machine.IsIn(Snuff)) Machine.ChangeState(Scream);
        }

        /// <summary>A shove interrupts whatever it was doing: caught.</summary>
        public void Shove(Vector3 direction, float speed, float stunSeconds)
        {
            if (_dying || Machine.IsIn(Away) || !Motor.Agent.isOnNavMesh) return;
            Motor.Agent.velocity = direction * speed;
            if (Machine.IsIn(Abduct)) Machine.ChangeState(Abduct.Dragging ? Flee : Scream);
            else if (Machine.IsIn(Sneak) || Machine.IsIn(Snuff)) Machine.ChangeState(Scream);
        }

        private void OnDied(DamageInfo info)
        {
            _dying = true;
            Abduct.Exit(); // drops a dragged traveler, who runs for the gate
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
