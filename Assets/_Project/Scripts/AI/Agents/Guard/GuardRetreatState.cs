namespace SonKandil.AI.Agents.Guard
{
    /// <summary>
    /// Danger: an elite hunter is close, or it is badly hurt. Runs to the safe spot by the kandil,
    /// heals there, and goes back to its post when healed and the danger has passed.
    /// </summary>
    public sealed class GuardRetreatState : GuardState
    {
        public GuardRetreatState(GuardBrain brain) : base(brain) { }
        public override string Name => "Retreat";

        public override void Enter()
        {
            Brain.SetAiming(false);
            Brain.SetWorking(false);
            if (Brain.SafeSpot != null) Motor.MoveTo(Brain.SafeSpot.position, Data.runSpeed);
        }

        public override void Tick(float dt)
        {
            Brain.Regenerate(dt);
            if (Brain.Calm && Brain.Health.Normalized >= Data.recoverHealthFraction)
                Brain.Machine.ChangeState(Brain.PostState);
        }
    }
}
