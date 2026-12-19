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
        /// <summary>Kill gold earned so far this night (paid at dawn).</summary>
        public readonly int GoldEarned;
        /// <summary>The Al karısı has blown the kandil out (kills pay less until it is relit).</summary>
        public readonly bool KandilSnuffed;

        public NightProgress(int nightIndex, int nightCount, int secondsLeft, int alive, int stillToCome, int goldEarned, bool kandilSnuffed)
        {
            NightIndex = nightIndex;
            NightCount = nightCount;
            SecondsLeft = secondsLeft;
            Alive = alive;
            StillToCome = stillToCome;
            GoldEarned = goldEarned;
            KandilSnuffed = kandilSnuffed;
        }

        public bool SameAs(in NightProgress o) =>
            NightIndex == o.NightIndex && NightCount == o.NightCount && SecondsLeft == o.SecondsLeft && Alive == o.Alive && StillToCome == o.StillToCome && GoldEarned == o.GoldEarned && KandilSnuffed == o.KandilSnuffed;
    }
}
