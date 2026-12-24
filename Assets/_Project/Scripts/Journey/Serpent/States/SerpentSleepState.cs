namespace SonKandil.Journey
{
    /// <summary>Under the ash, or dead: nothing to see and nothing to hit.</summary>
    public sealed class SerpentSleepState : SerpentState
    {
        public SerpentSleepState(SerpentLord me) : base(me) { }
        public override string Name => "Sleep";

        public override void Enter()
        {
            base.Enter();
            Me.Body.Show(false);
            Me.Throat = 0f;
            Me.Stunned = false;
        }

        protected override void Run(float dt) { }
        public override void Exit() => Me.Body.Show(true);
    }
}
