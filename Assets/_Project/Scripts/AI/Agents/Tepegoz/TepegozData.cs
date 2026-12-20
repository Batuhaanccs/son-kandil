using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.AI.Agents.Tepegoz
{
    /// <summary>Every tunable value of the Tepegöz boss (final night).</summary>
    [CreateAssetMenu(menuName = "Son Kandil/AI/Tepegoz Data", fileName = "TepegozData")]
    public sealed class TepegozData : ScriptableObject
    {
        [Header("Body")]
        [Min(1)] public float maxHealth = 1800f;
        [Min(0)] public int goldReward = 150;
        [Min(0.1f)] public float walkSpeed = 1.4f;

        [Header("Rock throw (at the player)")]
        [Tooltip("Throws only when the player is between these distances.")]
        public Vector2 throwRange = new Vector2(10f, 48f);
        [Min(0.5f)] public float throwCooldown = 7f;
        [Tooltip("Rock lifted overhead (telegraph) before it flies.")]
        [Min(0.1f)] public float throwWindup = 1.1f;
        [Min(0.1f)] public float throwRecover = 0.7f;
        [Min(1f)] public float rockFlightTime = 1.6f;
        [Min(0)] public float rockDamage = 35f;
        [Min(0.1f)] public float rockRadius = 2.6f;
        [Tooltip("Radius of the airborne target for a player's bullet, in metres.")]
        [Min(0.1f)] public float rockHitRadius = 1.1f;
        [Tooltip("How far ahead the throw leads a moving player (0 = aims where the player stands).")]
        [Range(0f, 1f)] public float throwLead = 0.6f;

        [Header("Gate smash")]
        [Min(0.1f)] public float smashWindup = 1.3f;
        [Min(0.1f)] public float smashRecover = 1.6f;
        [Min(0)] public float gateDamage = 160f;
        [Tooltip("Shockwave of each slam: hurts the player when this close and on the same level (not up on the wall).")]
        [Min(0)] public float shockRadius = 7f;
        [Min(0)] public float shockDamage = 25f;
        [Min(0)] public float slamShake = 1.2f;

        [Header("Eye (weak point) and stagger")]
        [Tooltip("Damage through the eye within the window below that brings it to its knees.")]
        [Min(1)] public float staggerDamage = 300f;
        [Min(0.5f)] public float staggerWindow = 5f;
        [Min(0.1f)] public float staggerDuration = 3f;
        [Tooltip("No new stagger this soon after the last one.")]
        [Min(0)] public float staggerCooldown = 8f;
        [Tooltip("Stagger buildup applied when the player shatters a thrown boulder in midair.")]
        [Min(0)] public float rockInterceptStagger = 165f;

        [Header("Enrage Phase (50% HP)")]
        [Range(0.1f, 0.9f)] public float enrageThreshold = 0.5f;
        [Min(1f)] public float enrageSpeedMultiplier = 1.35f;
        [Range(0.3f, 1f)] public float enrageThrowCooldownMultiplier = 0.65f;
        [Min(1f)] public float enrageSmashSpeedMultiplier = 1.25f;
        [Min(1f)] public float enrageEyeBoost = 3.2f;
        [Min(0)] public int enrageReinforcements = 8;

        [Header("Sound")]
        public SoundCue roarCue;
        public SoundCue stepCue;
        public SoundCue slamCue;
        public SoundCue throwCue;
        public SoundCue deathCue;
        [Min(0.1f)] public float stepInterval = 0.75f;

        [Header("Animation (atlas frames)")]
        public int[] walkFrames = { 0, 1, 2, 3 };
        public int[] liftFrames = { 4 };
        public int[] throwFrames = { 5 };
        public int[] staggerFrames = { 6 };
        public int[] deathFrames = { 6, 7 };
        [Min(0.1f)] public float walkFps = 3f;
        [Min(0.1f)] public float deathDuration = 1.6f;
    }
}
