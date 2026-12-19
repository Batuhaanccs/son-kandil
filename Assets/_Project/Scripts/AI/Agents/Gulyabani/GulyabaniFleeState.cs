using UnityEngine;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>Badly hurt: runs to the nearest climbing point and goes back over the wall.</summary>
    public sealed class GulyabaniFleeState : GulyabaniState
    {
        private const float GiveUpAfter = 20f;
        private Transform _exit;
        private float _timer;

        public GulyabaniFleeState(GulyabaniBrain brain) : base(brain) { }
        public override string Name => "Flee";

        public override void Enter()
        {
            Brain.FledThisVisit = true;
            Brain.PlayWalk();
            _timer = 0f;
            _exit = Brain.Context.NearestEntry(Brain.transform.position);
            if (_exit != null) Motor.MoveTo(_exit.position, Data.fleeSpeed);
        }

        public override void Tick(float dt)
        {
            _timer += dt;
            // Arrived, or the exit turned out unreachable: vanish anyway so the night can still end early.
            if (_exit == null || Motor.HasArrived(1f) || _timer > GiveUpAfter) Brain.Machine.ChangeState(Brain.Away);
        }
    }
}
