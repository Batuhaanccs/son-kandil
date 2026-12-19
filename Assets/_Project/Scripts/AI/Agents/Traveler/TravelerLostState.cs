using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    internal sealed class TravelerLostState : TravelerState
    {
        public TravelerLostState(TravelerBrain brain) : base(brain) { }
        public override string Name => "Lost";

        public override void Enter() => Brain.Finish(false);
    }
}
