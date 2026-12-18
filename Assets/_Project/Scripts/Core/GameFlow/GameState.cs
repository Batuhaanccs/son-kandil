namespace SonKandil.Core.GameFlow
{
    /// <summary>
    /// Top-level game states. Prep (day) -> Night (combat) -> Dawn (summary) -> Prep | Win.
    /// Lose can be entered from Night. Pause is not a state but an overlay flag on top of one.
    /// </summary>
    public enum GameState
    {
        Boot,
        MainMenu,
        Prep,
        Night,
        Dawn,
        Win,
        Lose
    }
}
