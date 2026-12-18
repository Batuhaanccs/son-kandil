using System;

namespace SonKandil.AI.Core
{
    /// <summary>
    /// Minimal finite state machine: the generalised form of the course's enum + switch example.
    /// States are objects (own Enter/Tick/Exit and fields); the owner decides transitions by calling
    /// <see cref="ChangeState"/>. Records time in state and raises an event for debug overlays.
    /// </summary>
    public sealed class StateMachine
    {
        public IState Current { get; private set; }
        public IState Previous { get; private set; }
        public float TimeInState { get; private set; }

        public event Action<IState, IState> Changed;

        public void ChangeState(IState next)
        {
            if (next == null || next == Current) return;
            Current?.Exit();
            Previous = Current;
            Current = next;
            TimeInState = 0f;
            Current.Enter();
            Changed?.Invoke(Previous, Current);
        }

        public void Tick(float deltaTime)
        {
            if (Current == null) return;
            TimeInState += deltaTime;
            Current.Tick(deltaTime);
        }

        public bool IsIn(IState state) => Current == state;
    }
}
