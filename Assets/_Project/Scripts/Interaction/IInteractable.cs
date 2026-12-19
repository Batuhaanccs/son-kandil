namespace SonKandil.Interaction
{
    /// <summary>
    /// Something the player can use by looking at it and pressing Interact.
    /// A short press calls <see cref="Interact"/>; holding for <see cref="HoldDuration"/> seconds calls
    /// <see cref="CompleteHold"/> (HoldDuration 0 = no hold action). With <see cref="RepeatHold"/>,
    /// keeping the button down completes the hold again every HoldDuration (e.g. repairing in steps).
    /// </summary>
    public interface IInteractable
    {
        bool CanInteract { get; }
        /// <summary>Text shown while the player looks at it (already includes the key hints).</summary>
        string Prompt { get; }
        float HoldDuration { get; }
        bool RepeatHold { get; }
        void Interact();
        void CompleteHold();
    }
}
