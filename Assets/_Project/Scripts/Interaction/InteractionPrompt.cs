namespace SonKandil.Interaction
{
    /// <summary>What the HUD shows for the interactable under the crosshair.</summary>
    public readonly struct InteractionPrompt
    {
        public readonly bool Visible;
        public readonly string Text;
        /// <summary>0..1 while Interact is held on something with a hold action, otherwise 0.</summary>
        public readonly float HoldProgress;

        public InteractionPrompt(bool visible, string text, float holdProgress)
        {
            Visible = visible;
            Text = text;
            HoldProgress = holdProgress;
        }

        public static readonly InteractionPrompt Hidden = new(false, string.Empty, 0f);

        public bool SameAs(in InteractionPrompt other) =>
            Visible == other.Visible && Text == other.Text && UnityEngine.Mathf.Approximately(HoldProgress, other.HoldProgress);
    }
}
