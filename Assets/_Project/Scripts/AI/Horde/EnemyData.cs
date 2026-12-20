using UnityEngine;

namespace SonKandil.AI.Horde
{
    /// <summary>Stats and visuals of a horde enemy type. Tuned in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/AI/Horde Enemy Data", fileName = "EnemyData")]
    public sealed class EnemyData : ScriptableObject
    {
        public string displayName = "Karakoncolos";

        [Header("Vitals")]
        [Min(1)] public float maxHealth = 40f;

        [Range(0, .9f)] public float bodyBulletResistance;

        [Header("Disguise")]
        public Material disguise;
        [Min(0f)] public float revealDistance = 13f;
        [Range(.1f, 1f)] public float disguisedSpeed = .72f;

        [Header("Movement")]
        [Min(0)] public float moveSpeed = 3.2f;
        [Tooltip("Random ±fraction applied per spawn so the swarm does not move in lockstep.")]
        [Range(0, 0.5f)] public float speedVariance = 0.15f;
        [Min(0)] public float acceleration = 14f;
        [Tooltip("Body radius used for separation between agents (m).")]
        [Min(0.05f)] public float radius = 0.35f;
        [Min(0)] public float separationStrength = 2.5f;

        [Header("Targeting")]
        [Tooltip("Chases the player instead of the gate when the player is on the ground within this range.")]
        [Min(0)] public float aggroRadius = 9f;
        [Tooltip("Gives up the chase beyond this range (hysteresis, > aggro radius).")]
        [Min(0)] public float loseAggroRadius = 14f;

        [Header("Attack")]
        [Min(0)] public float attackDamage = 6f;
        [Min(0.1f)] public float attackRange = 1.1f;
        [Min(0.05f)] public float attackCooldown = 1.1f;
        [Tooltip("Delay between starting the attack animation and the hit landing.")]
        [Min(0)] public float attackWindup = 0.25f;

        [Tooltip("Multipliers for breaching a gate and closing on a fleeing player.")]
        [Min(0)] public float siegeDamageScale = 1f;
        [Min(1)] public float pursuitSpeedScale = 1f;

        [Header("Fire breath")]
        public bool breathesFire;
        [Min(.01f)] public float breathDuration = .22f;
        [Min(1)] public int breathParticles = 18;
        [Min(0)] public float breathSpread = .12f;

        [Header("Reward")]
        [Tooltip("Gold for killing one (sunlight deaths at dawn pay nothing). Paid at dawn, times the kandil's reward multiplier.")]
        [Min(0)] public int goldReward = 1;

        [Header("Visuals")]
        [Tooltip("Uniform transform scale for this archetype.")]
        [Min(0.2f)] public float scale = 1f;
        [Tooltip("Resistance to shove/knockback (0 = full shove, 1 = immovable).")]
        [Range(0f, 1f)] public float shoveResistance;
        [Min(0.05f)] public float deathDuration = 0.6f;

        [Header("Death Blast (optional)")]
        [Tooltip("If > 0, explodes on non-sunlight death, damaging nearby enemies and triggering barrels.")]
        [Min(0f)] public float deathBlastRadius;
        [Min(0f)] public float deathBlastDamage;
        [Min(0f)] public float deathBlastKnockback = 8f;
        [Tooltip("Fraction of death blast damage applied to the player when right next to it.")]
        [Range(0f, 1f)] public float deathBlastPlayerScale = 0.35f;
        [Min(0)] public float deathBlastGateDamage = 38f;
        [Range(0, 1)] public float deathBlastAllyScale = 0.12f;

        public float BlastAt(float distance, float peak) =>
            deathBlastRadius <= 0f ? 0f : peak * Mathf.Clamp01(1f - distance / deathBlastRadius);

        [Tooltip("Flipbook frames per second while walking.")]
        [Min(0)] public float walkFps = 8f;
        public int[] walkFrames = { 0, 1, 2, 3 };
        public int[] attackFrames = { 4, 5 };
        public int[] deathFrames = { 6, 7 };
    }
}
