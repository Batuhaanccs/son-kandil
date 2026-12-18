using UnityEngine;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>Runs at the player's last known position; strikes when in range, searches when the trail goes cold.</summary>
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
                if (d.sqrMagnitude <= Data.attackRange * Data.attackRange)
                {
                    Brain.Machine.ChangeState(Brain.Attack);
                    return;
                }
            }

            _repathTimer -= dt;
            if (_repathTimer <= 0f)
            {
                _repathTimer = RepathInterval;
                Motor.MoveTo(Brain.Awareness.LastKnownPosition, Data.chaseSpeed);
            }
        }
    }
}
