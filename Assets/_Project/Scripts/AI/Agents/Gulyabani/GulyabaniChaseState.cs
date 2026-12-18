using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>
    /// Runs at the player's last known position and leaps when in range; searches when the trail goes
    /// cold. Between leaps it backs off to a leaping distance instead of hugging the player, so every
    /// attack is a real pounce (and the player gets a moment to shoot).
    /// </summary>
    public sealed class GulyabaniChaseState : GulyabaniState
    {
        private const float RepathInterval = 0.25f;
        private float _repathTimer;

        public GulyabaniChaseState(GulyabaniBrain brain) : base(brain) { }
        public override string Name => "Chase";

        public override void Enter()
        {
            Brain.PlayWalk();
            _repathTimer = 0f;
        }

        public override void Tick(float dt)
        {
            if (Brain.Awareness.TimeSinceSeen > Data.loseTargetTime)
            {
                Brain.Machine.ChangeState(Brain.Investigate);
                return;
            }

            Transform player = Brain.Player;
            if (player != null && Brain.CanSeePlayer && Time.time >= Brain.NextAttackTime)
            {
                Vector3 d = player.position - Brain.transform.position; d.y = 0f;
                if (d.sqrMagnitude <= Data.lungeRange * Data.lungeRange)
                {
                    Brain.Machine.ChangeState(Brain.Attack);
                    return;
                }
            }

            if (player != null && Time.time < Brain.NextAttackTime && Motor.Agent.velocity.sqrMagnitude < 0.25f)
                Motor.FaceTowards(player.position); // stalking pause: keep eyes on the player

            _repathTimer -= dt;
            if (_repathTimer > 0f) return;
            _repathTimer = RepathInterval;

            if (player != null && Time.time < Brain.NextAttackTime)
            {
                Vector3 away = Brain.transform.position - player.position; away.y = 0f;
                if (away.sqrMagnitude < Data.backOffDistance * Data.backOffDistance)
                {
                    if (away.sqrMagnitude < 0.01f) away = -Brain.transform.forward;
                    Vector3 spot = player.position + away.normalized * Data.backOffDistance;
                    if (NavMesh.SamplePosition(spot, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    {
                        Motor.MoveTo(hit.position, Data.chaseSpeed);
                        return;
                    }
                }
                else if (away.sqrMagnitude < Data.lungeRange * Data.lungeRange)
                {
                    Motor.Stop(); // in leaping distance: wait for the cooldown (facing handled every frame)
                    return;
                }
            }
            Motor.MoveTo(Brain.Awareness.LastKnownPosition, Data.chaseSpeed);
        }
    }
}
