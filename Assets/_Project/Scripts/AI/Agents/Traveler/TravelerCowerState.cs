using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    internal sealed class TravelerCowerState : TravelerState
    {
        public TravelerCowerState(TravelerBrain brain) : base(brain) { }
        public override string Name => "Cower";

        private float _nextScream;
        public override void Enter()
        {
            Route.Stop();
            if (Time.time < _nextScream) return;
            Brain.Call(true);
            _nextScream = Time.time + Data.waitCallInterval;
        }

        public override void Tick(float dt)
        {
            if (!Brain.Panicking) { Resume(); return; }
            if (Cross() || Brain.Flee.Escape()) Go(Brain.Flee);
        }
    }
}
