using UnityEngine;

namespace SonKandil.AI.Perception
{
    public enum AwarenessLevel { Unaware, Suspicious, Alerted }

    /// <summary>
    /// Memory between senses and decisions: a suspicion meter (0..1) and the last known target position.
    /// Seeing the target fills the meter (faster when close), so there is a reaction delay instead of an
    /// instant lock-on; hearing pushes it to "suspicious" at the noise position; it decays when nothing is sensed.
    /// </summary>
    public sealed class Awareness
    {
        public float Suspicion { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }
        public float TimeSinceSeen { get; private set; } = float.PositiveInfinity;
        public bool HasLastKnown { get; private set; }

        public float SuspiciousThreshold = 0.3f;
        public float SightGainPerSecond = 2.5f;   // at point blank; scaled down with distance
        public float DecayPerSecond = 0.15f;
        public float HeardSuspicion = 0.6f;

        public AwarenessLevel Level =>
            Suspicion >= 1f ? AwarenessLevel.Alerted :
            Suspicion >= SuspiciousThreshold ? AwarenessLevel.Suspicious : AwarenessLevel.Unaware;

        /// <summary>Call once per frame with what the senses produced this frame.</summary>
        public void Tick(float dt, bool seen, Vector3 seenPosition, float distance01)
        {
            if (seen)
            {
                Suspicion = Mathf.Min(1f, Suspicion + SightGainPerSecond * Mathf.Lerp(1f, 0.25f, distance01) * dt);
                LastKnownPosition = seenPosition;
                HasLastKnown = true;
                TimeSinceSeen = 0f;
            }
            else
            {
                TimeSinceSeen += dt;
                // Stay fully alerted briefly after losing sight, then cool down.
                if (TimeSinceSeen > 2f) Suspicion = Mathf.Max(0f, Suspicion - DecayPerSecond * dt);
            }
        }

        public void OnHeard(Vector3 position)
        {
            Suspicion = Mathf.Max(Suspicion, HeardSuspicion);
            LastKnownPosition = position;
            HasLastKnown = true;
        }

        /// <summary>Instantly alert at a position (e.g. after taking a hit).</summary>
        public void Alert(Vector3 position)
        {
            Suspicion = 1f;
            LastKnownPosition = position;
            HasLastKnown = true;
            TimeSinceSeen = 0f;
        }

        public void Reset()
        {
            Suspicion = 0f;
            HasLastKnown = false;
            TimeSinceSeen = float.PositiveInfinity;
        }
    }
}
