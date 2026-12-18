using UnityEngine;

namespace SonKandil.AI.Agents.AlKarisi
{
    /// <summary>Runs to the nearest climbing point, straight through the light (no time to be careful), and leaves.</summary>
    public sealed class AlKarisiFleeState : AlKarisiState
    {
        private const float GiveUpAfter = 20f;
        private Transform _exit;
        private float _timer;

        public AlKarisiFleeState(AlKarisiBrain brain) : base(brain) { }
        public override string Name => "Flee";

        public override void Enter()
        {
            Brain.PlayWalk();
            Brain.ShunLight(false);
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
