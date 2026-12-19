using SonKandil.AI.Core;

namespace SonKandil.AI.Agents.Tepegoz
{
    /// <summary>Base for Tepegöz states: access to the brain (motor, data, other states).</summary>
    public abstract class TepegozState : IState
    {
        protected readonly TepegozBrain Brain;
        protected TepegozData Data => Brain.Data;
        protected NavAgentMotor Motor => Brain.Motor;

        protected TepegozState(TepegozBrain brain) => Brain = brain;

        public abstract string Name { get; }
        public virtual void Enter() { }
        public virtual void Tick(float deltaTime) { }
        public virtual void Exit() { }
    }
}
