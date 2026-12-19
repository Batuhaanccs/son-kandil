using SonKandil.AI.Core;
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
    /// shrieks (alarming the other hunters) and flees over the wall, returning later.
    /// States: Sneak → Snuff → Flee → Away, and Scream whenever it is caught.
    /// </summary>
    [RequireComponent(typeof(NavAgentMotor), typeof(Health))]
    public sealed class AlKarisiBrain : MonoBehaviour, IEliteAgent, IShovable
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

        private int _kandilArea = -1, _lanternArea = -1;
        private float _spotTimer;
        private bool _dying;
        private float _dyingTime;

        private void Awake()
        {
            Motor = GetComponent<NavAgentMotor>();
            Health = GetComponent<Health>();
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

        /// <summary>Climb in at a random entry point and start creeping to the kandil.</summary>
        public void EnterFromOutside()
        {
            Motor.Warp(Context.RandomEntry().position);
            _spotTimer = 0f;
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

            Machine.Tick(Time.deltaTime);
            if (Machine.IsIn(Sneak) || Machine.IsIn(Flee)) spriteAnimator.SpeedFactor = Mathf.Max(0.15f, Motor.SpeedFraction);
        }

        /// <summary>Reverse sight check, cheap to expensive: range, the player's aim angle, then a raycast.</summary>
        private bool PlayerIsLookingAtMe()
        {
            Transform player = Player;
            if (player == null) return false;
            Vector3 eye = player.position + Vector3.up * 1.6f;
            Vector3 me = transform.position + Vector3.up * 1.2f;
            Vector3 delta = me - eye;
            if (delta.sqrMagnitude > data.spotRange * data.spotRange) return false;
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            if (Vector3.Angle(player.forward, flat) > data.spotAngle) return false;
            return !Physics.Raycast(eye, delta.normalized, delta.magnitude - 0.3f, occluders, QueryTriggerInteraction.Ignore);
        }

        public void PlayWalk() => spriteAnimator.Play(data.walkFrames, data.walkFps, loop: true, restart: false);

        public void RaiseNoise(NoiseType type, float radius)
        {
            if (noiseChannel != null) noiseChannel.Raise(new NoiseEvent(transform.position, radius, type, gameObject));
        }

        private void OnDamaged(DamageInfo info)
        {
            spriteAnimator.Flash();
            if (info.Type == DamageType.Sunlight || !Health.IsAlive) return;
            if (Machine.IsIn(Sneak) || Machine.IsIn(Snuff)) Machine.ChangeState(Scream);
        }

        /// <summary>A shove interrupts whatever it was doing: caught.</summary>
        public void Shove(Vector3 direction, float speed, float stunSeconds)
        {
            if (_dying || Machine.IsIn(Away) || !Motor.Agent.isOnNavMesh) return;
            Motor.Agent.velocity = direction * speed;
            if (Machine.IsIn(Sneak) || Machine.IsIn(Snuff)) Machine.ChangeState(Scream);
        }

        private void OnDied(DamageInfo info)
        {
            _dying = true;
            _dyingTime = 0f;
            Motor.Stop();
            Motor.Agent.enabled = false;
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
