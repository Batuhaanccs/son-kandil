using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    internal sealed class TravelerApproachState : TravelerState
    {
        public TravelerApproachState(TravelerBrain brain) : base(brain) { }
        public override string Name => "Approach";

        public override void Tick(float dt)
        {
            if (Cross()) return;
            if (Brain.WaitPoint == null)
                Brain.WaitPoint = Scene.FreeSlot(Brain, Scene.waitPoints, null, false);
            Transform goal = Brain.WaitPoint != null ? Brain.WaitPoint : Scene.wicketOutside;
            if (goal == null) { Go(Brain.Wait); return; }
            if (Vector3.Distance(Position, goal.position) <= Data.shelterReachDistance)
            {
                Go(Brain.Wait);
                return;
            }
            if (!Route.Move(goal.position, Data.walkSpeed))
            {
                Brain.Motor.Stop();
                Brain.WaitPoint = Scene.FreeSlot(Brain, Scene.waitPoints, goal, false);
            }
        }
    }
}
