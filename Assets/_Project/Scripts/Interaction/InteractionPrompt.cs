using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>What the HUD shows for the interactable under the crosshair, and where in the world.</summary>
    public readonly struct InteractionPrompt
    {
        public readonly bool Visible;
        public readonly string Text;
        /// <summary>0..1 while Interact is held on something with a hold action, otherwise 0.</summary>
        public readonly float HoldProgress;
        /// <summary>World point the marker is pinned to.</summary>
        public readonly Vector3 Anchor;
        /// <summary>True when the object needs E held down (the marker shows a ring instead of a tap).</summary>
        public readonly bool IsHold;

        public InteractionPrompt(bool visible, string text, float holdProgress, Vector3 anchor = default, bool isHold = false)
        {
            Visible = visible;
            Text = text;
            HoldProgress = holdProgress;
            Anchor = anchor;
            IsHold = isHold;
        }

        public static readonly InteractionPrompt Hidden = new(false, string.Empty, 0f);

        /// <summary>Same content; the anchor is left out on purpose so a moving view does not spam the channel.</summary>
        public bool SameAs(in InteractionPrompt other) =>
            Visible == other.Visible && Text == other.Text && IsHold == other.IsHold && Mathf.Approximately(HoldProgress, other.HoldProgress);
    }
}
