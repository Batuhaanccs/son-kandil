namespace SonKandil.Journey
{
    /// <summary>Numbers shown when a chapter ends.</summary>
    public readonly struct ChapterReport
    {
        public readonly int Kills, TotalKills, Secrets, TotalSecrets, Relics, Deaths;
        public readonly float Seconds;

        public ChapterReport(int kills, int totalKills, int secrets, int totalSecrets, int relics, int deaths, float seconds)
        {
            Kills = kills;
            TotalKills = totalKills;
            Secrets = secrets;
            TotalSecrets = totalSecrets;
            Relics = relics;
            Deaths = deaths;
            Seconds = seconds;
        }
    }
}
