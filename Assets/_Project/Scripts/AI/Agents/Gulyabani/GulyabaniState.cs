using SonKandil.AI.Core;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>Base for Gulyabani states: access to the brain (senses, motor, data, other states).</summary>
    public abstract class GulyabaniState : IState
    {
        protected readonly GulyabaniBrain Brain;
        protected GulyabaniData Data => Brain.Data;
        protected NavAgentMotor Motor => Brain.Motor;

        protected GulyabaniState(GulyabaniBrain brain) => Brain = brain;

        public abstract string Name { get; }
        public virtual void Enter() { }
        public virtual void Tick(float deltaTime) { }
        public virtual void Exit() { }
    }
}
