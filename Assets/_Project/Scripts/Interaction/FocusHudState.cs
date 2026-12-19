namespace SonKandil.Interaction
{
    /// <summary>
    /// What the focus panel shows while the player's hands are busy (on the rope, at the kandil):
    /// a title, one line of consequences, the controls, optional level flames and strike marks.
    /// </summary>
    public readonly struct FocusHudState
    {
        public readonly bool Visible;
        public readonly string Title;
        public readonly string Detail;
        public readonly string Controls;
        /// <summary>Number of level flames to draw (0 = none) and which one is chosen.</summary>
        public readonly int LevelCount;
        public readonly int Level;
        /// <summary>Strike marks to draw (0 = none) and how many are done.</summary>
        public readonly int Steps;
        public readonly int StepsDone;

        public FocusHudState(string title, string detail, string controls, int levelCount = 0, int level = 0, int steps = 0, int stepsDone = 0)
        {
            Visible = true;
            Title = title;
            Detail = detail;
            Controls = controls;
            LevelCount = levelCount;
            Level = level;
            Steps = steps;
            StepsDone = stepsDone;
        }

        public static readonly FocusHudState Hidden = default;
    }
}
