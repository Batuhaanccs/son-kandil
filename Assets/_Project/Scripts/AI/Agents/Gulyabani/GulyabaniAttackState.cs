using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>
    /// A pounce in three beats. Crouch (telegraph, still turning to the player), leap along an arc
    /// to just in front of where the player stood at take-off (the target is locked, so side-stepping
    /// dodges it; the player is hurt only if the leap passes close), then land and stay down for a
    /// moment, which is the window to shoot back. The cooldown starts at the landing.
    /// </summary>
    public sealed class GulyabaniAttackState : GulyabaniState
    {
        private enum Phase { Crouch, Leap, Land }
        private const float LandShort = 1.1f;
        private const float MaxHeightDifference = 1.8f;

        private Phase _phase;
        private float _timer;
        private bool _hit;
        private Vector3 _leapStart, _leapDir;
        private float _leapDistance, _travelled;

        public GulyabaniAttackState(GulyabaniBrain brain) : base(brain) { }
        public override string Name => "Attack";

        public override void Enter()
        {
            Motor.Stop();
            _phase = Phase.Crouch;
            _timer = 0f;
            _hit = false;
            Brain.Sprite.SpeedFactor = 1f;
            Brain.Sprite.Play(Data.windupFrames, 1f, loop: true);
            Brain.NextAttackTime = float.MaxValue; // set properly when it lands
            Brain.PlaySound(Data.attackCue);
        }

        public override void Tick(float dt)
        {
            _timer += dt;
            switch (_phase)
            {
                case Phase.Crouch: TickCrouch(); break;
                case Phase.Leap: TickLeap(dt); break;
                case Phase.Land: TickLand(); break;
            }
        }

        private void TickCrouch()
        {
            Transform player = Brain.Prey;
            if (player != null) Motor.FaceTowards(player.position);
            float k = Data.attackWindup > 0f ? Mathf.Clamp01(_timer / Data.attackWindup) : 1f;
            Brain.Sprite.SetPose(0f, Mathf.Lerp(1f, 0.75f, k)); // sink down
            if (_timer < Data.attackWindup) return;

            // Take off towards the player's position right now (locked: they can still dodge).
            _leapStart = Brain.transform.position;
            Vector3 to = player != null ? player.position - _leapStart : Brain.transform.forward;
            to.y = 0f;
            _leapDir = to.sqrMagnitude > 0.01f ? to.normalized : Brain.transform.forward;
            // Land just short of the player: overlapping bodies would shove the player's controller away.
            _leapDistance = Mathf.Clamp(to.magnitude - LandShort, 0f, Data.lungeMaxDistance);
            _travelled = 0f;
            _alliesHit.Clear();
            if (!Motor.Agent.isActiveAndEnabled || !Motor.Agent.isOnNavMesh) { Brain.Machine.ChangeState(Brain.Chase); return; }
            Motor.Agent.ResetPath();
            Brain.Sprite.Play(Data.strikeFrames, 1f, loop: true);
            SetPhase(Phase.Leap);
        }

        private void TickLeap(float dt)
        {
            float k = Mathf.Clamp01(_timer / Data.leapDuration);
            float wanted = _leapDistance * k;
            float step = wanted - _travelled;
            if (step > 0f && Motor.Agent.isOnNavMesh) Motor.Agent.Move(_leapDir * step); // stays on the NavMesh, stops at edges
            _travelled = wanted;
            Brain.Sprite.SetPose(4f * Data.leapHeight * k * (1f - k), 1.15f); // parabola, stretched

            Transform player = Brain.Prey;
            if (!_hit && player != null)
            {
                Vector3 d = player.position - Brain.transform.position;
                bool sameLevel = Mathf.Abs(d.y) < MaxHeightDifference; // not through a floor: player up on the wall walk
                d.y = 0f;
                if (sameLevel && d.sqrMagnitude <= Data.attackRange * Data.attackRange && player.TryGetComponent(out IDamageable target) &&
                    target.CanTakeDamage && _alliesHit.Add(target))
                {
                    _hit = true;
                    target.TakeDamage(new DamageInfo(Data.attackDamage, DamageType.Melee, player.position + Vector3.up, _leapDir, Brain.gameObject));
                }
            }

            HitAlliesInTheWay();

            if (k >= 1f)
            {
                Brain.NextAttackTime = Time.time + Data.attackRecover + Data.attackCooldown;
                SetPhase(Phase.Land);
            }
        }

        private void TickLand()
        {
            float k = Data.attackRecover > 0f ? Mathf.Clamp01(_timer / Data.attackRecover) : 1f;
            Brain.Sprite.SetPose(0f, Mathf.Lerp(0.8f, 1f, k)); // absorbs the landing, then stands up
            if (_timer >= Data.attackRecover) Brain.Machine.ChangeState(Brain.Chase);
        }

        private static readonly Collider[] AllyHits = new Collider[8];
        private readonly System.Collections.Generic.HashSet<IDamageable> _alliesHit = new();

        /// <summary>Guards standing on the leap's path are struck as well (once per leap).</summary>
        private void HitAlliesInTheWay()
        {
            if (Data.allyMask.value == 0) return;
            int n = Physics.OverlapSphereNonAlloc(Brain.transform.position + Vector3.up, Data.attackRange, AllyHits, Data.allyMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                IDamageable d = AllyHits[i].GetComponentInParent<IDamageable>();
                if (d == null || !d.CanTakeDamage || _alliesHit.Contains(d)) continue;
                // Travelers are only hit as explicit prey, never through the ally mask.
                if (d is Component body && body.TryGetComponent(out Traveler.TravelerBrain _)) continue;
                _alliesHit.Add(d);
                d.TakeDamage(new DamageInfo(Data.attackDamage, DamageType.Melee, AllyHits[i].bounds.center, _leapDir, Brain.gameObject));
            }
        }

        private void SetPhase(Phase phase)
        {
            _phase = phase;
            _timer = 0f;
        }

        public override void Exit()
        {
            Brain.Sprite.SetPose(0f, 1f);
            // Interrupted before landing (shove, flee): do not stay locked out of attacking.
            if (Brain.NextAttackTime == float.MaxValue) Brain.NextAttackTime = Time.time + Data.attackCooldown;
        }
    }
}
