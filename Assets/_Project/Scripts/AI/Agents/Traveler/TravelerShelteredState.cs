using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    internal sealed class TravelerShelteredState : TravelerState
    {
        public TravelerShelteredState(TravelerBrain brain) : base(brain) { }
        public override string Name => "Sheltered";

        public override void Enter() => Brain.Finish(true);
    }
}
