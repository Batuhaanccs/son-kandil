using SonKandil.AI.Core;

namespace SonKandil.AI.Agents.Guard
{
    /// <summary>Base for guard states: access to the brain (targets, motor, data, other states).</summary>
    public abstract class GuardState : IState
    {
        protected readonly GuardBrain Brain;
        protected GuardData Data => Brain.Data;
        protected NavAgentMotor Motor => Brain.Motor;

        protected GuardState(GuardBrain brain) => Brain = brain;

        public abstract string Name { get; }
        public virtual void Enter() { }
        public virtual void Tick(float deltaTime) { }
        public virtual void Exit() { }
    }
}
