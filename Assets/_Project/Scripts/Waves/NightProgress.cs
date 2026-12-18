namespace SonKandil.Waves
{
    /// <summary>Live night status for the HUD. Raised only when a shown value changes.</summary>
    public readonly struct NightProgress
    {
        public readonly int NightIndex;
        public readonly int NightCount;
        public readonly int SecondsLeft;
        public readonly int Alive;
        public readonly int StillToCome;

        public NightProgress(int nightIndex, int nightCount, int secondsLeft, int alive, int stillToCome)
        {
            NightIndex = nightIndex;
            NightCount = nightCount;
            SecondsLeft = secondsLeft;
            Alive = alive;
            StillToCome = stillToCome;
        }

        public bool SameAs(in NightProgress o) =>
            NightIndex == o.NightIndex && NightCount == o.NightCount && SecondsLeft == o.SecondsLeft && Alive == o.Alive && StillToCome == o.StillToCome;
    }
}
