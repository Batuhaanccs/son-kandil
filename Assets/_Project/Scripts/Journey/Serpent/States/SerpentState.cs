using SonKandil.AI.Core;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Base of everything the serpent does: the serpent, its numbers and the time spent in the state.</summary>
    public abstract class SerpentState : IState
    {
        protected readonly SerpentLord Me;
        protected SerpentData Data => Me.Data;
        protected JourneyContext Context => Me.Context;
        protected float Elapsed { get; private set; }

        protected SerpentState(SerpentLord me) => Me = me;

        public abstract string Name { get; }

        public virtual void Enter()
        {
            Elapsed = 0f;
            Me.HeadSmooth = Data.headSmooth;
        }

        public void Tick(float dt)
        {
            Elapsed += dt;
            Run(dt);
        }

        protected abstract void Run(float dt);
        public virtual void Exit() { }

        protected Vector3 Feet => Context.Player.position;
        protected Vector3 Toward(Vector3 point) => (point - Me.HeadPosition).normalized;
    }
}
