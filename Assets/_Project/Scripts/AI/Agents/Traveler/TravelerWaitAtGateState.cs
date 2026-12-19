using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    internal sealed class TravelerWaitAtGateState : TravelerState
    {
        public TravelerWaitAtGateState(TravelerBrain brain) : base(brain) { }
        public override string Name => "WaitAtGate";

        private float _nextCall;
        public override void Enter()
        {
            Route.Stop();
            Brain.Mark(true);
        }

        public override void Exit() => Brain.Mark(false);

        public override void Tick(float dt)
        {
            if (Brain.Hold) return;
            if (Scene.IsOpen) { Go(Brain.Approach); return; }
            if (Time.time < _nextCall) return;
            Brain.Call(false);
            _nextCall = Time.time + Data.waitCallInterval;
        }
    }
}
