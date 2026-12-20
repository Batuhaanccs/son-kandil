using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    [CreateAssetMenu(menuName = "Son Kandil/Travelers/Data")]
    public sealed class TravelerData : ScriptableObject
    {
        [Min(0.1f)] public float walkSpeed = 2f;
        [Min(0.1f)] public float runSpeed = 5f;
        [Min(0.1f)] public float followDistance = 1.8f;
        [Tooltip("While escorted and the player is within this range, fear never breaks the escort.")]
        [Min(0)] public float escortLeash = 25f;
        [Tooltip("Escorted or parked travelers within this distance of the wicket run through when it opens.")]
        [Min(0.1f)] public float wicketEntryRange = 6f;
        [Tooltip("Seconds to reach a shelter before a traveler already in the courtyard takes refuge in place.")]
        [Min(1f)] public float shelterTimeout = 15f;
        [Min(0.1f)] public float shelterReachDistance = 0.6f;
        [Min(0.05f)] public float scanInterval = 0.2f;
        [Min(0.1f)] public float sampleRadius = 1f;
        [Min(1)] public int retriesBeforeRecovery = 3;
        [Min(0)] public float threatRadius = 20f;
        [Min(0)] public float threatVisionRange = 18f;
        [Range(0, 360)] public float fov = 130f;
        [Min(0)] public float hearingSensitivity = 1f;
        [Min(0)] public float panicDuration = 3f;
        [Min(0)] public float calmDownTime = 2f;
        [Min(0)] public float cowerDistance = 3f;
        [Min(0)] public float attackTouchRadius = 1.4f;
        [Min(0)] public float damagePerSecondFromHorde = 12f;
        [Min(1)] public float maxHealth = 60f;
        [Min(0.1f)] public float waitCallInterval = 7f;
        [Min(0)] public float screamNoiseRadius = 22f;
        [Min(0)] public float callNoiseRadius = 12f;
        public SoundCue callCue;
        public SoundCue screamCue;
        public SoundCue abductCue;
        [Min(0)] public float carryOffset = 0.65f;
    }
}
