namespace SonKandil.Journey
{
    /// <summary>Numbers shown when a chapter ends.</summary>
    public readonly struct ChapterReport
    {
        public readonly int Kills, TotalKills, Secrets, TotalSecrets, Relics, Deaths;
        public readonly float Seconds;
        public readonly bool IsRecord;
        public readonly string Hardship;

        public ChapterReport(int kills, int totalKills, int secrets, int totalSecrets, int relics, int deaths, float seconds, bool isRecord, string hardship)
        {
            Kills = kills;
            TotalKills = totalKills;
            Secrets = secrets;
            TotalSecrets = totalSecrets;
            Relics = relics;
            Deaths = deaths;
            Seconds = seconds;
            IsRecord = isRecord;
            Hardship = hardship;
        }

        /// <summary>0 = the kandil barely lasted, 3 = nothing was left behind in the dark.</summary>
        public int Rank
        {
            get
            {
                int rank = 0;
                if (TotalKills == 0 || Kills >= TotalKills * .9f) rank++;
                if (Secrets >= TotalSecrets) rank++;
                if (Deaths == 0) rank++;
                return rank;
            }
        }
    }
}
