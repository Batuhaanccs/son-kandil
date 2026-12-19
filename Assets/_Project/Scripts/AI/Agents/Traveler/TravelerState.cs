using SonKandil.AI.Core;
using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    internal abstract class TravelerState : IState
    {
        protected readonly TravelerBrain Brain;
        protected TravelerData Data => Brain.Data;
        protected TravelerSceneContext Scene => Brain.Context;
        protected TravelerRoute Route => Brain.Route;
        protected Vector3 Position => Brain.transform.position;
        protected TravelerState(TravelerBrain brain) => Brain = brain;
        public abstract string Name { get; }
        public virtual void Enter() { }
        public virtual void Exit() { }
        public virtual void Tick(float dt) { }
        protected void Go(TravelerState next) => Brain.Machine.ChangeState(next);

        protected bool Cross() => Scene.IsOpen && Scene.wicketInside != null &&
            Route.Move(Scene.wicketInside.position, Data.runSpeed);

        protected void Resume()
        {
            if (Brain.Escort) Go(Brain.Follow);
            else if (Brain.Hold) Go(Brain.Wait);
            else Go(Brain.Approach);
        }
    }
}
