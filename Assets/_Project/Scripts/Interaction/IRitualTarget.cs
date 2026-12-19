using System;
using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>
    /// Something the player takes in both hands and works on with flint and steel (the kandil).
    /// The player side (<c>PlayerRitual</c>) owns input, camera and arms; the target owns the rules:
    /// how many strikes light it, whether its wick can be raised or lowered, and what happens when
    /// it catches. Lives in Interaction so the player never depends on the wave code.
    /// </summary>
    public interface IRitualTarget
    {
        /// <summary>The wick: where the camera settles and the sparks fly to.</summary>
        Vector3 FocusPoint { get; }
        /// <summary>False once it has caught (or the moment passed): the player lets go.</summary>
        bool AcceptsStrikes { get; }
        bool CanAdjust { get; }
        int Level { get; }
        int LevelCount { get; }
        int StrikesDone { get; }
        int StrikesNeeded { get; }
        /// <summary>Short title and one line of consequences for the focus HUD.</summary>
        string Title { get; }
        string Detail { get; }

        /// <summary>Raised whenever level, strikes or state change (the HUD redraws).</summary>
        event Action Changed;

        void BeginRitual();
        void EndRitual();
        /// <summary>Raise (+1) or lower (-1) the wick.</summary>
        void Adjust(int step);
        /// <summary>One strike of steel on flint at <paramref name="sparkPoint"/>. True if this one lit it.</summary>
        bool Strike(Vector3 sparkPoint);
    }
}
