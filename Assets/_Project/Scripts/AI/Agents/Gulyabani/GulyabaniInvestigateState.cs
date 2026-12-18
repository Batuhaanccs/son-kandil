using UnityEngine;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>Goes to where something was heard or last seen, then looks around before giving up.</summary>
    public sealed class GulyabaniInvestigateState : GulyabaniState
    {
        private Vector3 _target;
        private float _lookTimer;
        private bool _looking;

        public GulyabaniInvestigateState(GulyabaniBrain brain) : base(brain) { }
        public override string Name => "Investigate";

        public override void Enter()
        {
            Brain.PlayWalk();
            Retarget(Brain.Awareness.LastKnownPosition);
        }

        public void Retarget(Vector3 position)
        {
            _target = position;
            _looking = false;
            Motor.MoveTo(_target, Data.investigateSpeed);
        }

        public override void Tick(float dt)
        {
            if (!_looking && Motor.HasArrived(1f))
            {
                _looking = true;
                _lookTimer = Data.investigateLookTime;
                Motor.Stop();
            }
            if (!_looking) return;
            Brain.transform.Rotate(0f, 120f * dt, 0f);
            _lookTimer -= dt;
            if (_lookTimer <= 0f) Brain.Machine.ChangeState(Brain.Stalk); // back to hunting
        }
    }
}
