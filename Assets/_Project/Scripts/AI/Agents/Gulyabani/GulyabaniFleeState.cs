using UnityEngine;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>Badly hurt: runs to the nearest climbing point and goes back over the wall.</summary>
    public sealed class GulyabaniFleeState : GulyabaniState
    {
        private Transform _exit;

        public GulyabaniFleeState(GulyabaniBrain brain) : base(brain) { }
        public override string Name => "Flee";

        public override void Enter()
        {
            Brain.FledThisVisit = true;
            Brain.PlayWalk();
            _exit = Brain.Context.NearestEntry(Brain.transform.position);
            if (_exit != null) Motor.MoveTo(_exit.position, Data.fleeSpeed);
        }

        public override void Tick(float dt)
        {
            if (_exit == null || Motor.HasArrived(1f)) Brain.Machine.ChangeState(Brain.Away);
        }
    }
}
