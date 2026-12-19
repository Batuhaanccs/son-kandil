using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    internal sealed class TravelerSeekShelterState : TravelerState
    {
        public TravelerSeekShelterState(TravelerBrain brain) : base(brain) { }
        public override string Name => "SeekShelter";

        public override void Enter()
        {
            Brain.WaitPoint = null;
            Route.Stop();
        }

        public override void Tick(float dt)
        {
            if (Brain.Shelter == null)
                Brain.Shelter = Scene.FreeSlot(Brain, Scene.shelterSlots, null, true);
            if (Brain.Shelter == null)
            {
                Brain.Motor.Stop();
                return;
            }
            Vector3 slot = Brain.Shelter.position;
            if (Vector3.Distance(Position, slot) <= Data.shelterReachDistance) { Go(Brain.Safe); return; }
            if (!Route.Move(slot, Data.runSpeed))
                Brain.Shelter = Scene.FreeSlot(Brain, Scene.shelterSlots, Brain.Shelter, true);
        }
    }
}
