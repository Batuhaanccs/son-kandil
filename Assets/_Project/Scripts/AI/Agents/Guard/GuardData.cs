using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.AI.Agents.Guard
{
    /// <summary>Every tunable value of a hired guard (crossbowman), in one asset.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Allies/Guard Data", fileName = "GuardData")]
    public sealed class GuardData : ScriptableObject
    {
        [Header("Body")]
        [Min(1)] public float maxHealth = 120f;
        [Tooltip("Health regained per second while safe (retreating or at the post with nothing to shoot).")]
        [Min(0)] public float regenPerSecond = 4f;

        [Header("Movement (m/s)")]
        [Min(0)] public float walkSpeed = 1.8f;
        [Min(0)] public float runSpeed = 4.2f;

        [Header("Shooting")]
        [Tooltip("Shared weapon definition (damage, range, falloff, hit mask), like the player's.")]
        public WeaponData weapon;
        [Tooltip("Engages targets within this range that it can see.")]
        [Min(1)] public float engageRange = 22f;
        [Tooltip("Seconds between bolts (aim, shoot, reload).")]
        [Min(0.2f)] public float fireInterval = 2.2f;
        [Tooltip("Delay from the shoot animation starting to the bolt leaving.")]
        [Min(0)] public float shotDelay = 0.15f;
        [Tooltip("Random aim error in degrees: guards are not perfect.")]
        [Min(0)] public float aimError = 1.5f;
        [Tooltip("Targets are re-chosen this often (seconds).")]
        [Min(0.05f)] public float scanInterval = 0.3f;

        [Header("Danger (reacts by retreating)")]
        [Tooltip("Retreats from an elite hunter closer than this.")]
        [Min(0)] public float dangerRadius = 8f;
        [Tooltip("Retreats below this fraction of health.")]
        [Range(0, 1)] public float retreatHealthFraction = 0.35f;
        [Tooltip("Returns to work once healed above this fraction and no danger is near.")]
        [Range(0, 1)] public float recoverHealthFraction = 0.75f;
        [Tooltip("Seconds without danger before it leaves the safe spot (no back-and-forth at the edge).")]
        [Min(0)] public float calmDownTime = 3f;

        [Header("Repairing the gate")]
        [Tooltip("Goes to repair when the gate is below this fraction and there is nothing to shoot.")]
        [Range(0, 1)] public float repairBelow = 0.8f;
        [Min(0)] public float repairPerSecond = 8f;
        [Tooltip("Seconds without a target before it leaves the post to repair.")]
        [Min(0)] public float idleBeforeRepair = 2f;
    }
}
