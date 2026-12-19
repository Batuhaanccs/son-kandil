using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    /// <summary>
    /// Escorted by the player. Stays close (closer and faster while frightened), remembers the last spot of the
    /// player it could reach, and when the player is behind a closed wicket it queues outside and calls out.
    /// </summary>
    internal sealed class TravelerFollowState : TravelerState
    {
        public TravelerFollowState(TravelerBrain brain) : base(brain) { }
        public override string Name => "Follow";

        private Vector3 _lastReachable;
        private bool _hasLastReachable;
        private float _nextCall;
        private bool _calling;

        public override void Enter()
        {
            Brain.WaitPoint = null;
            _hasLastReachable = false;
            SetCalling(false);
        }

        public override void Exit()
        {
            Brain.WaitPoint = null;
            SetCalling(false);
        }

        public override void Tick(float dt)
        {
            Transform player = Scene.player != null ? Scene.player.Value : null;
            if (player == null) { Route.Stop(); return; }

            if (Scene.Inside(player.position))
            {
                if (Cross()) { SetCalling(false); return; }
                QueueAtWicket();
                return;
            }

            SetCalling(false);
            Brain.WaitPoint = null;
            float keep = Brain.Panicking ? Data.followDistance * 0.6f : Data.followDistance;
            if (Vector3.Distance(Position, player.position) <= keep) { Route.Stop(); return; }
            if (Route.Move(player.position, Data.runSpeed))
            {
                _lastReachable = player.position;
                _hasLastReachable = true;
                return;
            }
            // The player stands somewhere the traveler cannot walk (a rock, the wall walk): go to where they last were.
            if (_hasLastReachable && Vector3.Distance(Position, _lastReachable) > Data.followDistance &&
                Route.Move(_lastReachable, Data.runSpeed)) return;
            Brain.Motor.Stop();
        }

        private void QueueAtWicket()
        {
            if (Brain.WaitPoint == null)
                Brain.WaitPoint = Scene.FreeSlot(Brain, Scene.waitPoints, null, false);
            Transform goal = Brain.WaitPoint != null ? Brain.WaitPoint : Scene.wicketOutside;
            if (goal == null) { Brain.Motor.Stop(); return; }
            if (Vector3.Distance(Position, goal.position) > Data.shelterReachDistance)
            {
                if (Route.Move(goal.position, Data.runSpeed)) return;
                Brain.WaitPoint = Scene.FreeSlot(Brain, Scene.waitPoints, goal, false);
                Brain.Motor.Stop();
                return;
            }
            Route.Stop();
            SetCalling(true);
            if (Time.time < _nextCall) return;
            Brain.Call(false);
            _nextCall = Time.time + Data.waitCallInterval;
        }

        private void SetCalling(bool value)
        {
            if (_calling == value) return;
            _calling = value;
            Brain.Mark(value);
        }
    }
}
