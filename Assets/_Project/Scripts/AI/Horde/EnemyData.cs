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

        [Header("Reward")]
        [Tooltip("Gold for killing one (sunlight deaths at dawn pay nothing). Paid at dawn, times the kandil's reward multiplier.")]
        [Min(0)] public int goldReward = 1;

        [Header("Visuals")]
        [Min(0.05f)] public float deathDuration = 0.6f;
        [Tooltip("Flipbook frames per second while walking.")]
        [Min(0)] public float walkFps = 8f;
        public int[] walkFrames = { 0, 1, 2, 3 };
        public int[] attackFrames = { 4, 5 };
        public int[] deathFrames = { 6, 7 };
    }
}
