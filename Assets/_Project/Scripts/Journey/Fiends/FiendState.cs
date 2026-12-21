using SonKandil.AI.Core;

namespace SonKandil.Journey
{
    /// <summary>Base for creature behaviours: shares the owner, its data and the time spent in the state.</summary>
    public abstract class FiendState : IState
    {
        protected readonly Fiend Me;
        protected FiendData Data => Me.Data;
        protected float Elapsed => Me.Machine.TimeInState;

        protected FiendState(Fiend me) => Me = me;

        public abstract string Name { get; }
        public virtual void Enter() { }
        public abstract void Tick(float dt);
        public virtual void Exit() { }
    }
}
