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
            // Full rooms or blocked slots must not postpone an indoor rescue until dawn.
            if (Brain.Machine.TimeInState >= Data.shelterTimeout && Scene.Inside(Position))
            {
                Brain.Shelter = null;
                Brain.ArriveAtDawn();
                return;
            }
            if (Brain.Shelter == null)
                Brain.Shelter = Scene.FreeSlot(Brain, Scene.shelterSlots, null, true);
            if (Brain.Shelter == null)
            {
                // Clear the narrow doorway before waiting for a room.
                if (Scene.wicketInside != null && Scene.wicketOutside != null)
                {
                    Vector3 refuge = Scene.wicketInside.position + (Scene.wicketInside.position - Scene.wicketOutside.position);
                    if (Scene.Inside(refuge) && Vector3.Distance(Position, refuge) > Data.shelterReachDistance &&
                        Route.Move(refuge, Data.runSpeed)) return;
                }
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
