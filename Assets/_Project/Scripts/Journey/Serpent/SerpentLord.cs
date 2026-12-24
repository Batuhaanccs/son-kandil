using System.Collections.Generic;
using SonKandil.AI.Core;
using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Journey
{
    public enum SerpentStage { Asleep, Descent, Burrowed, Pit, Dead }
    /// <summary>Order of the head drawings on the sheet.</summary>
    public enum SerpentPose { Calm, Snarl, Open, Hurt }

    /// <summary>
    /// Evren, the serpent that turns the sky. It rises when the player reaches the shaft, circles beside the
    /// ramp, dives when it has bled enough and ends the fight at the bottom. This class holds what the
    /// states share: life, stage, path, head and the way back to sleep after a defeat.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class SerpentLord : Lord
    {
        [SerializeField] private SerpentData data;
        [SerializeField] private JourneyContext context;
        [SerializeField] private SerpentBody body;
        [SerializeField] private Health health;
        [SerializeField] private FlameJet jet;
        [SerializeField] private Light throat;
        [SerializeField, Min(0)] private float throatPower = 55f;
        [Tooltip("Crossing this wakes it.")]
        [SerializeField] private Threshold threshold;
        [Tooltip("The fight at the bottom of the shaft. It ends with this one.")]
        [SerializeField] private Encounter pit;
        [Tooltip("It attacks only players this near the middle of the shaft. The floor lies at this object.")]
        [SerializeField, Min(1)] private float reach = 40f;
        [SerializeField] private LayerMask ground = 1 << 6;

        private readonly StateMachine _machine = new();
        private Vector3 _head, _headSpeed, _look = Vector3.up;
        private float _choke, _pitLife, _nextGroan;
        private bool _announced, _raged;

        public SerpentData Data => data;
        public JourneyContext Context => context;
        public SerpentBody Body => body;
        public FlameJet Jet => jet;
        public SerpentStage Stage { get; private set; }
        public SerpentOrbit Orbit { get; private set; }
        public Vector3 Floor => transform.position;

        // What the states ask for.
        public Vector3 HeadGoal { get; set; }
        public Vector3 LookGoal { get; set; }
        public float HeadSmooth { get; set; }
        /// <summary>Fire gathering in the open throat, 0 to 1. While it glows the throat is the weak place.</summary>
        public float Throat { get; set; }
        /// <summary>Its jaw is in the stone or it chokes: nothing protects the head.</summary>
        public bool Stunned { get; set; }
        public bool Untouchable { get; set; }

        // The states themselves live as long as the serpent does.
        public SerpentCircleState Circle { get; private set; }
        public SerpentRiseState Rise { get; private set; }
        public SerpentDiveState Dive { get; private set; }
        public SerpentRoarState Roar { get; private set; }
        public SerpentBreathState Breath { get; private set; }
        public SerpentBiteState Bite { get; private set; }
        public SerpentSpitState Spit { get; private set; }
        public SerpentTailState Tail { get; private set; }
        public SerpentRainState Rain { get; private set; }
        public SerpentChokeState Choke { get; private set; }
        private SerpentSleepState _sleep;

        public override string Title => data.title;
        public override float Life => health.Normalized;
        public override bool IsAlive => health.IsAlive;
        public override bool IsPresent => Stage is SerpentStage.Descent or SerpentStage.Pit && _announced;
        public override bool Armored => !Stunned && !IsThroatOpen;
        public override string Words(int phase) => phase switch { 0 => Stage == SerpentStage.Pit ? "" : data.rising, 1 => data.fleeing, 2 => data.returning, _ => data.raging };

        public bool IsThroatOpen => Throat > .2f;
        public bool Raging => _raged;
        public bool CanBeHurt => !Untouchable && Stage is SerpentStage.Descent or SerpentStage.Pit && health.CanTakeDamage;
        public int OwnerId => health.OwnerId;
        public string StateName => _machine.Current is SerpentState s ? s.Name : "-";
        public Vector3 HeadPosition => _head;
        public Vector3 Mouth => _head + _look * (body.Head.Cell * .2f) + Vector3.down * (body.Head.Cell * .1f);

        private void Awake()
        {
            Orbit = new SerpentOrbit(transform.position);
            Circle = new SerpentCircleState(this);
            Rise = new SerpentRiseState(this);
            Dive = new SerpentDiveState(this);
            Roar = new SerpentRoarState(this);
            Breath = new SerpentBreathState(this);
            Bite = new SerpentBiteState(this);
            Spit = new SerpentSpitState(this);
            Tail = new SerpentTailState(this);
            Rain = new SerpentRainState(this);
            Choke = new SerpentChokeState(this);
            _sleep = new SerpentSleepState(this);
            health.SetMax(data.maxHealth);
        }

        private void OnEnable()
        {
            threshold.Crossed += OnThreshold;
            pit.Began += OnPitBegan;
            pit.Prepared += OnPrepared;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            body.Landed += OnLanded;
        }

        private void OnDisable()
        {
            threshold.Crossed -= OnThreshold;
            pit.Began -= OnPitBegan;
            pit.Prepared -= OnPrepared;
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
            body.Landed -= OnLanded;
        }

        // ---- Stages ------------------------------------------------------------------------------

        private void OnPrepared(Encounter fight)
        {
            _raged = _announced = false;
            Stage = fight.Cleared ? SerpentStage.Dead : SerpentStage.Asleep;
            health.ResetHealth();
            jet.Clear();
            Go(_sleep);
            if (Stage != SerpentStage.Dead) body.Show(false);
        }

        private void OnThreshold()
        {
            if (Stage != SerpentStage.Asleep) return;
            Stage = SerpentStage.Descent;
            Go(Rise);
        }

        private void OnPitBegan(Encounter fight)
        {
            if (Stage == SerpentStage.Dead) return;
            // A second try at the bottom starts from the life it had when it first got there.
            if (Stage == SerpentStage.Asleep && _pitLife > 0f) health.SetCurrent(_pitLife);
            _pitLife = health.Current;
            bool hidden = Stage != SerpentStage.Descent;
            Stage = SerpentStage.Pit;
            if (hidden) Go(Rise);
            else if (!_machine.IsIn(Dive)) Announce(); // on its way down it speaks once it is back
        }

        /// <summary>The dive is over: nothing of it is left above the ash.</summary>
        public void Burrow()
        {
            _pitLife = health.Current;
            // The player may already be waiting at the bottom.
            if (Stage == SerpentStage.Pit) { Go(Rise); return; }
            Stage = SerpentStage.Burrowed;
            Go(_sleep);
        }

        public void Announce()
        {
            if (!_announced) { _announced = true; context.AnnounceLord(this); }
            if (Stage == SerpentStage.Pit) context.AnnounceTurn(this, 2);
        }

        private void OnDamaged(DamageInfo info)
        {
            if (!health.IsAlive) return;
            if (Time.time >= _nextGroan)
            {
                _nextGroan = Time.time + 2.4f;
                context.Play(data.hurtCue, _head, .7f);
            }
            if (Stage == SerpentStage.Descent && health.Normalized <= data.fleeAt && !_machine.IsIn(Dive))
            {
                context.AnnounceTurn(this, 1);
                Go(Dive);
            }
            else if (Stage == SerpentStage.Pit && !_raged && health.Normalized <= data.rageAt)
            {
                _raged = true;
                context.AnnounceTurn(this, 3);
                Spoils();
                Go(Roar);
            }
            else if (_choke >= data.chokeDamage && IsThroatOpen) Go(Choke);
        }

        private void OnDied(DamageInfo info)
        {
            Stage = SerpentStage.Dead;
            Go(_sleep);
            body.Show(true);
            body.Head.Frame = (int)SerpentPose.Hurt;
            body.Collapse();
            context.Play(data.deathCue, _head);
            context.Shake(_head, 3f, true);
            context.DropEmbers(Mouth, data.fallEmbers, data.emberFlame);
            foreach (Fiend f in new List<Fiend>(context.Fiends))
                if (f.IsAlive && Vector3.Distance(f.transform.position, Floor) < context.HallReach)
                    f.Health.TakeDamage(new DamageInfo(f.Health.Max * 4f, DamageType.Fire, f.Muzzle, Vector3.up, context.Player.gameObject));
            context.AnnounceFall(this);
        }

        private void OnLanded(Vector3 at, bool head)
        {
            context.Effect(data.dust, at + Vector3.up * .3f, Quaternion.identity);
            context.Shake(at, head ? 3f : .7f);
            if (head) context.Play(data.biteCue, at);
        }

        public void Spoils()
        {
            for (int i = 0; i < data.turnSpoils; i++) context.DropAmmo(Mouth);
            for (int i = 0; i < data.turnRemedies; i++) context.DropItem(PickupKind.Kimiz, Mouth, true);
        }

        // ---- Blows -------------------------------------------------------------------------------

        public void Strike(SerpentPiece piece, in DamageInfo info)
        {
            if (!CanBeHurt) return;
            // A bomb touches several pieces at once and is counted for one of them: the head goes first.
            bool head = piece.IsHead || info.Type == DamageType.Explosion && Vector3.Distance(info.Point, _head) < body.Head.Cell * .75f;
            float share = data.scaleShare;
            bool weak = false;
            if (head && Stunned) { weak = true; share = info.Type == DamageType.Melee ? data.bladeShare : data.stunShare; }
            else if (head && IsThroatOpen) { weak = true; share = data.throatShare; _choke += info.Amount * share; }
            else if (head) share = 1f;
            (head ? body.Head : piece).Flash();
            if (weak) context.Effect(data.blood, info.Point, Quaternion.LookRotation(-info.Direction));
            health.TakeDamage(info.Scaled(share, weak));
        }

        /// <summary>The kandil's burst in its eyes while it bites or draws breath.</summary>
        public void Dazzle(SerpentPiece piece)
        {
            if (piece.IsHead && CanBeHurt && !Stunned && _machine.Current is SerpentBreathState or SerpentBiteState) Go(Choke);
        }

        // ---- What the states use -------------------------------------------------------------------

        public void Go(IState state)
        {
            _choke = 0f;
            _machine.ChangeState(state);
        }

        public void Pose(SerpentPose pose) => body.Head.Frame = (int)pose;

        /// <summary>Keeps the shoulders moving on their ring, at the height that suits the stage.</summary>
        public void Cruise(float speed, float dt, float lift = 0f)
        {
            bool deep = Stage == SerpentStage.Pit;
            Vector2 span = deep ? data.pitRadius : data.shaftRadius;
            float turn = Time.time / data.swaySeconds * Mathf.PI * 2f;
            float radius = Mathf.Lerp(span.x, span.y, .5f + .5f * Mathf.Sin(turn * .73f));
            float sway = Mathf.Sin(turn) * data.sway * (deep ? .6f : 1f);
            float height = deep ? Floor.y + data.heightInPit + sway : Mathf.Max(Floor.y + data.heightInPit, context.Player.position.y + data.heightInShaft + sway);
            Orbit.Step(dt, speed, data.acceleration, radius, height + lift, data.climbSpeed);
        }

        /// <summary>Head low before the shoulders, one eye on the player.</summary>
        public void LeadWithHead(float attention)
        {
            HeadGoal = Orbit.Position + Orbit.Tangent * data.neckLength + Vector3.up * 1.2f;
            LookGoal = Vector3.Slerp(Orbit.Tangent, (context.PlayerChest - _head).normalized, attention);
        }

        /// <summary>From the player toward the serpent, level.</summary>
        public Vector3 Away()
        {
            Vector3 d = Orbit.Position - context.Player.position;
            d.y = 0f;
            return d.sqrMagnitude > .5f ? d.normalized : -Orbit.Tangent;
        }

        public bool TryGround(Vector3 near, out Vector3 at)
        {
            bool found = Physics.Raycast(near + Vector3.up * 3.5f, Vector3.down, out RaycastHit hit, 9f, ground, QueryTriggerInteraction.Ignore);
            at = found ? hit.point : near;
            return found;
        }

        /// <summary>The player is in the shaft, not back up the road.</summary>
        public bool InReach
        {
            get
            {
                Vector3 d = context.Player.position - Floor;
                return new Vector2(d.x, d.z).magnitude < reach;
            }
        }

        public bool Sees(Vector3 point) => !Physics.Linecast(Mouth, point, ground, QueryTriggerInteraction.Ignore);

        public void SnapHead(Vector3 at, Vector3 look)
        {
            _head = HeadGoal = at;
            _look = LookGoal = look;
            _headSpeed = Vector3.zero;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _machine.Tick(dt);
            _head = Vector3.SmoothDamp(_head, HeadGoal, ref _headSpeed, HeadSmooth, 90f, dt);
            _look = Vector3.Slerp(_look, LookGoal, 1f - Mathf.Exp(-7f * dt)).normalized;
            throat.transform.position = Mouth;
            throat.intensity = Throat * throatPower * (1f + .2f * Mathf.Sin(Time.time * 31f));
            throat.enabled = Throat > .01f;
        }

        private void LateUpdate()
        {
            if (Stage == SerpentStage.Dead || !body.enabled) return;
            body.Head.Glow = _raged ? 2.2f : 1f + Throat;
            body.Drive(Orbit.Position, Orbit.Tangent, _head, _look);
        }
    }
}
