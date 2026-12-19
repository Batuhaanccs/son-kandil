namespace SonKandil.Core.GameFlow
{
    /// <summary>Payload of the game state channel. Night index is 0-based and valid from Prep onwards.</summary>
    public readonly struct GameStateChange
    {
        public readonly GameState Previous;
        public readonly GameState Current;
        public readonly int NightIndex;
        public readonly bool Paused;
        public readonly bool Endless;

        public GameStateChange(GameState previous, GameState current, int nightIndex, bool paused, bool endless = false)
        {
            Previous = previous;
            Current = current;
            NightIndex = nightIndex;
            Paused = paused;
            Endless = endless;
        }

        public override string ToString() => $"{Previous} -> {Current} (night {NightIndex + 1}{(Paused ? ", paused" : "")})";
    }
}
