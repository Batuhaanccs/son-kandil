namespace SonKandil.Waves
{
    /// <summary>Summary of a finished night, shown at dawn (and paid out by the economy in G8).</summary>
    public readonly struct NightResult
    {
        public readonly int NightIndex;
        public readonly string KandilLevel;
        public readonly int Kills;
        public readonly bool FinishedEarly;
        public readonly float SecondsLeft;
        public readonly int BaseGold;
        public readonly int EarlyBonusGold;
        public int TotalGold => BaseGold + EarlyBonusGold;

        public NightResult(int nightIndex, string kandilLevel, int kills, bool finishedEarly, float secondsLeft, int baseGold, int earlyBonusGold)
        {
            NightIndex = nightIndex;
            KandilLevel = kandilLevel;
            Kills = kills;
            FinishedEarly = finishedEarly;
            SecondsLeft = secondsLeft;
            BaseGold = baseGold;
            EarlyBonusGold = earlyBonusGold;
        }
    }
}
