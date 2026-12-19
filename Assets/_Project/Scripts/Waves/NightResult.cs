namespace SonKandil.Waves
{
    /// <summary>Summary of a finished night, shown at dawn. Its total is paid into the wallet.</summary>
    public readonly struct NightResult
    {
        public readonly int NightIndex;
        public readonly string KandilLevel;
        public readonly int Kills;
        public readonly bool FinishedEarly;
        public readonly float SecondsLeft;
        public readonly int BaseGold;
        public readonly int KillGold;
        public readonly int EarlyBonusGold;
        public int TotalGold => BaseGold + KillGold + EarlyBonusGold;

        public NightResult(int nightIndex, string kandilLevel, int kills, bool finishedEarly, float secondsLeft, int baseGold, int killGold, int earlyBonusGold)
        {
            NightIndex = nightIndex;
            KandilLevel = kandilLevel;
            Kills = kills;
            FinishedEarly = finishedEarly;
            SecondsLeft = secondsLeft;
            BaseGold = baseGold;
            KillGold = killGold;
            EarlyBonusGold = earlyBonusGold;
        }
    }
}
