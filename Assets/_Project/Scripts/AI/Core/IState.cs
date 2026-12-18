namespace SonKandil.AI.Core
{
    /// <summary>One behaviour of an agent. The state machine calls Enter once, Tick every frame, Exit once.</summary>
    public interface IState
    {
        string Name { get; }
        void Enter();
        void Tick(float deltaTime);
        void Exit();
    }
}
