using SonKandil.AI.Core;

namespace SonKandil.AI.Agents.AlKarisi
{
    /// <summary>Base for Al karısı states: access to the brain (senses, motor, data, other states).</summary>
    public abstract class AlKarisiState : IState
    {
        protected readonly AlKarisiBrain Brain;
        protected AlKarisiData Data => Brain.Data;
        protected NavAgentMotor Motor => Brain.Motor;

        protected AlKarisiState(AlKarisiBrain brain) => Brain = brain;

        public abstract string Name { get; }
        public virtual void Enter() { }
        public virtual void Tick(float deltaTime) { }
        public virtual void Exit() { }
    }
}
