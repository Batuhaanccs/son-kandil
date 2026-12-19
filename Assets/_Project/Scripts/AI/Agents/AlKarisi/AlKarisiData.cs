using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.AI.Agents.AlKarisi
{
    /// <summary>Every tunable value of the Al karısı, in one asset.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Enemies/Al Karisi Data", fileName = "AlKarisiData")]
    public sealed class AlKarisiData : ScriptableObject
    {
        [Header("Body")]
        [Min(1)] public float maxHealth = 120f;
        [Tooltip("Gold for killing it (paid at dawn).")]
        [Min(0)] public int goldReward = 12;

        [Header("Speeds (m/s)")]
        [Min(0)] public float sneakSpeed = 2.6f;
        [Min(0)] public float fleeSpeed = 5.5f;

        [Header("Shunning the light (NavMesh area costs while sneaking)")]
        [Tooltip("Cost of walking inside the lit kandil zone (1 = no preference).")]
        [Min(1)] public float kandilLightCost = 6f;
        [Tooltip("Cost of walking under a lantern.")]
        [Min(1)] public float lanternLightCost = 10f;

        [Header("Snuffing the kandil")]
        [Tooltip("Starts blowing the flame out from this close (horizontal metres).")]
        [Min(0.5f)] public float snuffReach = 1.8f;
        [Tooltip("Seconds it must stand at the kandil undisturbed to put it out.")]
        [Min(0.1f)] public float snuffDuration = 3f;

        [Header("Abduction")]
        [Tooltip("Chance per visit that it looks for a traveler outside before going for the kandil.")]
        [Range(0, 1)] public float abductWeight = 0.75f;
        [Tooltip("It notices travelers within this range (metres), in its field of view and line of sight.")]
        [Min(1)] public float abductRange = 24f;
        [Range(1, 360)] public float abductFov = 150f;
        [Min(0.05f)] public float abductScanInterval = 0.2f;
        [Tooltip("Gives up the chase (back to the kandil) after this many seconds.")]
        [Min(0.1f)] public float chaseSeconds = 8f;
        [Tooltip("Gives up the chase when the traveler stays out of sight this long.")]
        [Min(0f)] public float loseSightSeconds = 1.5f;
        [Min(0.1f)] public float grabReach = 1.5f;
        [Min(0.1f)] public float dragSpeed = 3f;
        [Tooltip("Seconds of dragging towards the dark before the traveler is gone for good.")]
        [Min(0.1f)] public float dragSeconds = 5f;
        [Tooltip("Damage taken while dragging that makes it drop the traveler and flee.")]
        [Min(0.1f)] public float releaseDamage = 20f;

        [Header("Being spotted")]
        [Tooltip("The player spots it when looking at it from within this range...")]
        [Min(1)] public float spotRange = 16f;
        [Tooltip("...within this angle of the player's aim (degrees)...")]
        [Range(1, 60)] public float spotAngle = 18f;
        [Tooltip("...for this long. Then it screams and flees.")]
        [Min(0)] public float spotTime = 0.35f;

        [Header("Sound")]
        public SoundCue screamCue;

        [Header("Scream (alarm)")]
        [Min(0)] public float screamDuration = 0.9f;
        [Tooltip("Noise radius: other hunters within it are alerted to the player (80 m covers the whole map).")]
        [Min(0)] public float screamRadius = 80f;

        [Header("Away")]
        [Tooltip("Seconds hidden outside before sneaking in again.")]
        [Min(0)] public float returnDelay = 25f;
        [Range(0, 1)] public float healWhileAway = 0.5f;

        [Header("Animation (atlas frames)")]
        [Min(0)] public float walkFps = 5f;
        public int[] walkFrames = { 0, 1, 2, 3 };
        public int[] screamFrames = { 4 };
        public int[] snuffFrames = { 5 };
        public int[] deathFrames = { 6, 7 };
        [Min(0.05f)] public float deathDuration = 0.8f;
    }
}
