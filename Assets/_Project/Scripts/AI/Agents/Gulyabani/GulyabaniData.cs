using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.AI.Agents.Gulyabani
{
    /// <summary>Every tunable value of the Gulyabani, in one asset.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Enemies/Gulyabani Data", fileName = "GulyabaniData")]
    public sealed class GulyabaniData : ScriptableObject
    {
        [Header("Body")]
        [Min(1)] public float maxHealth = 260f;
        [Tooltip("Gold for killing it (paid at dawn).")]
        [Min(0)] public int goldReward = 15;

        [Header("Speeds (m/s)")]
        [Min(0)] public float patrolSpeed = 1.6f;
        [Min(0)] public float investigateSpeed = 2.6f;
        [Min(0)] public float chaseSpeed = 4.6f;
        [Min(0)] public float fleeSpeed = 5.2f;

        [Header("Sight")]
        [Min(0)] public float visionRange = 20f;
        [Range(10, 360)] public float fieldOfView = 120f;
        [Tooltip("Suspicion gained per second when the player is seen up close (less when far).")]
        [Min(0)] public float sightGainPerSecond = 2.5f;
        [Min(0)] public float suspicionDecayPerSecond = 0.12f;
        [Range(0, 1)] public float suspiciousThreshold = 0.3f;

        [Header("Hearing")]
        [Tooltip("Multiplier on every noise's radius.")]
        [Min(0)] public float hearingSensitivity = 1f;
        [Range(0, 1)] public float heardSuspicion = 0.6f;

        [Header("Hunt (stalking the player)")]
        [Min(0)] public float stalkSpeed = 3.2f;
        [Tooltip("Pounces (starts the chase) once this close while out of the player's view.")]
        [Min(1)] public float pounceDistance = 7f;
        [Tooltip("Pounces at this range even in plain view (the player walked into it).")]
        [Min(0.5f)] public float cornerDistance = 3f;
        [Tooltip("Half angle of the player's view it avoids walking into (degrees).")]
        [Range(10, 180)] public float playerViewHalfAngle = 70f;
        [Tooltip("When in view, it circles to this angle from the player's facing instead (degrees).")]
        [Range(60, 180)] public float flankAngle = 110f;
        [Tooltip("Distance from the player of that circling point: wide, so it stays out of reach and sight.")]
        [Min(1)] public float flankDistance = 12f;

        [Header("Patrol / Investigate")]
        [Min(0)] public float patrolWaitTime = 2f;
        [Min(0)] public float investigateLookTime = 3f;
        [Tooltip("Seconds without seeing the player before a chase becomes a search.")]
        [Min(0)] public float loseTargetTime = 3f;

        [Header("Sound")]
        [Tooltip("Shriek when it crouches to pounce.")] public SoundCue attackCue;

        [Header("Attack")]
        [Min(0)] public float attackDamage = 22f;
        [Tooltip("Allies (hired guards) caught in a leap are hurt too.")]
        public LayerMask allyMask;

        [Header("Hunting guards")]
        [Tooltip("A guard within this distance can become the prey instead of the player.")]
        [Min(0)] public float guardHuntRange = 18f;
        [Tooltip("...if it is this much closer than the player (0.6 = guard distance < 60% of the player's).")]
        [Range(0.1f, 1f)] public float guardPreferFactor = 0.6f;
        [Tooltip("Hit radius: the leap hurts the player if it passes this close.")]
        [Min(0.1f)] public float attackRange = 1.9f;
        [Tooltip("Starts the leap from this far (needs a clear sight of the player).")]
        [Min(1)] public float lungeRange = 5.5f;
        [Tooltip("Longest leap (m). It lands a little past where the player stood at take-off.")]
        [Min(1)] public float lungeMaxDistance = 6.5f;
        [Min(0.05f)] public float leapDuration = 0.35f;
        [Min(0)] public float leapHeight = 1.1f;
        [Tooltip("Crouch before the leap: the telegraph the player reacts to.")]
        [Min(0)] public float attackWindup = 0.45f;
        [Tooltip("Stays down after landing: the window to shoot back.")]
        [Min(0)] public float attackRecover = 0.6f;
        [Tooltip("Between leaps it backs off to this distance from the player.")]
        [Min(1)] public float backOffDistance = 4.5f;
        [Tooltip("Seconds after landing (and standing up) before it can leap again.")]
        [Min(0)] public float attackCooldown = 1.5f;

        [Header("Flee and return")]
        [Tooltip("Flees over the wall below this fraction of health (once per visit).")]
        [Range(0, 1)] public float fleeHealthFraction = 0.35f;
        [Tooltip("Seconds hidden outside before climbing back in.")]
        [Min(0)] public float returnDelay = 20f;
        [Tooltip("Health restored (fraction of max) while away.")]
        [Range(0, 1)] public float healWhileAway = 0.5f;

        [Header("Animation (atlas frames)")]
        [Min(0)] public float walkFps = 6f;
        public int[] walkFrames = { 0, 1, 2, 3 };
        public int[] windupFrames = { 4 };
        public int[] strikeFrames = { 5 };
        public int[] deathFrames = { 6, 7 };
        [Min(0.05f)] public float deathDuration = 0.8f;
    }
}
