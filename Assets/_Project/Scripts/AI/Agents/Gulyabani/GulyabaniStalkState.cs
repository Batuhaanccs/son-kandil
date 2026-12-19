using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>
    /// The hunt: it always knows roughly where the player is and comes for them, wherever they are.
    /// Outside the walls it walks round; inside, the NavMesh path climbs the wall. While the player
    /// is facing it, it swings wide to a flank instead of walking into view; once out of view it
    /// closes in and pounces (Chase) from behind or the side. Staying in one place never keeps it away.
    /// </summary>
    public sealed class GulyabaniStalkState : GulyabaniState
    {
        private const float RepathInterval = 0.5f;
        private float _repathTimer;
        private int _flankSide = 1;

        public GulyabaniStalkState(GulyabaniBrain brain) : base(brain) { }
        public override string Name => "Stalk";

        /// <summary>True while it is swinging wide because the player is looking its way (debug overlay).</summary>
        public bool Flanking { get; private set; }

        public override void Enter()
        {
            Brain.PlayWalk();
            _repathTimer = 0f;
            _flankSide = Random.value < 0.5f ? -1 : 1;
        }

        public override void Tick(float dt)
        {
            Transform player = Brain.Player;
            if (player == null) { Brain.Machine.ChangeState(Brain.Patrol); return; }

            Vector3 toMe = Brain.transform.position - player.position;
            toMe.y = 0f;
            Vector3 facing = player.forward; facing.y = 0f;
            if (facing.sqrMagnitude < 0.001f) facing = Vector3.forward;
            facing.Normalize();
            bool inView = Vector3.Angle(facing, toMe) < Data.playerViewHalfAngle;

            // Pounce from behind, or when the player has walked right into it.
            float d2 = toMe.sqrMagnitude;
            if ((!inView && d2 <= Data.pounceDistance * Data.pounceDistance) || d2 <= Data.cornerDistance * Data.cornerDistance)
            {
                Brain.Awareness.Alert(player.position);
                Brain.Machine.ChangeState(Brain.Chase);
                return;
            }

            _repathTimer -= dt;
            if (_repathTimer > 0f) return;
            _repathTimer = RepathInterval;

            // In the player's view? Swing wide round the side. Out of view? Close straight in: the
            // approach line stays out of view, and the pounce triggers on the way.
            Flanking = inView;
            Vector3 goal = Flanking
                ? player.position + Quaternion.Euler(0f, Data.flankAngle * _flankSide, 0f) * facing * Data.flankDistance
                : player.position;

            if (NavMesh.SamplePosition(goal, out NavMeshHit hit, 3f, NavMesh.AllAreas)) goal = hit.position;
            else goal = player.position;
            Motor.MoveTo(goal, Data.stalkSpeed);
        }
    }
}
