namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>Hidden outside the walls, healing; after a delay it climbs back in somewhere else.</summary>
    public sealed class GulyabaniAwayState : GulyabaniState
    {
        private float _timer;

        public GulyabaniAwayState(GulyabaniBrain brain) : base(brain) { }
        public override string Name => "Away";

        public override void Enter()
        {
            Motor.Stop();
            Brain.SetHidden(true);
            _timer = Data.returnDelay;
        }

        public override void Tick(float dt)
        {
            _timer -= dt;
            if (_timer > 0f) return;
            Brain.Health.Heal(Brain.Health.Max * Data.healWhileAway);
            Brain.EnterFromOutside();
        }

        public override void Exit() => Brain.SetHidden(false);
    }
}
