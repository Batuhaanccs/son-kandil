using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    public enum FiendAttack { Claw, Leap, Bolt, Drum, Charge, Breath, Ring, Rain }

    /// <summary>Everything that makes one creature different from another. Tuned in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Journey/Fiend", fileName = "Fiend_")]
    public sealed class FiendData : ScriptableObject
    {
        public string displayName = "Karakoncolos";
        [TextArea] public string lore;
        public Fiend prefab;

        [Header("Vitals")]
        [Min(1)] public float maxHealth = 40f;
        [Tooltip("Damage in one blow that interrupts this creature.")]
        [Min(1)] public float flinchDamage = 25f;
        [Tooltip("Below this share of health it reels once, open to the yatagan. 0 = never.")]
        [Range(0, .6f)] public float reelAt = .25f;
        [Min(.2f)] public float reelSeconds = 2.4f;
        [Tooltip("Share of frontal bullet damage stopped by armour. Burning or a flank shot ignores it.")]
        [Range(0, .9f)] public float frontArmor;
        [Tooltip("The armour covers every side; only fire opens it.")]
        public bool armorAllAround;

        [Header("Senses")]
        [Min(1)] public float sightRange = 26f;
        [Range(30, 360)] public float sightAngle = 130f;
        [Min(0)] public float hearing = 1f;
        [Tooltip("Seconds without sight before it searches the last known place.")]
        [Min(.5f)] public float memorySeconds = 4f;
        [Tooltip("Wakes others within this distance when it notices the player.")]
        [Min(0)] public float alertRadius = 12f;

        [Header("Movement")]
        [Min(0)] public float patrolSpeed = 1.6f;
        [Min(0)] public float chaseSpeed = 5f;
        [Min(1)] public float acceleration = 26f;
        [Tooltip("0 = close in. Above 0 it holds this distance and strafes, and backs off when crowded.")]
        [Min(0)] public float preferredDistance;
        [Tooltip("Hover height for flying creatures (0 = walks).")]
        [Min(0)] public float hover;

        [Header("Attack")]
        public FiendAttack attack = FiendAttack.Claw;
        [Min(.5f)] public float attackRange = 1.9f;
        [Min(0)] public float minimumRange;
        [Min(0)] public float windup = .4f;
        [Min(.05f)] public float strike = .25f;
        [Min(0)] public float recover = .35f;
        [Min(0)] public float cooldown = 1f;
        [Min(0)] public float damage = 10f;
        [Tooltip("Slam or burst radius for leaps and breath length for breath.")]
        [Min(0)] public float areaRadius = 3f;

        [Header("Bolts")]
        public EnemyBolt bolt;
        [Min(1)] public int boltCount = 1;
        [Range(0, 90)] public float boltSpread = 14f;
        [Min(1)] public float boltSpeed = 16f;
        [Range(0, 1)] public float lead = .6f;
        [Tooltip("Repeats the shot this many times over the strike.")]
        [Min(1)] public int volleys = 1;
        [Tooltip("Turns each following volley by this many degrees, so the stream sweeps.")]
        public float volleySweep;

        [Header("Ground fire")]
        public ShockRing ring;
        [Min(1)] public float ringSpeed = 12f;
        public FireMark mark;
        [Min(.2f)] public float markDelay = 1f;
        [Tooltip("Marks of one volley land within this distance of the player; the first is always underfoot.")]
        [Min(0)] public float markScatter = 6f;

        [Header("Drum")]
        public FiendData summon;
        [Min(0)] public int summonCount = 2;
        [Min(1)] public int summonLimit = 14;

        [Header("Reward")]
        [Min(0)] public int embers = 2;
        [Min(0)] public float emberFlame = 4f;
        public PickupKind drop = PickupKind.Bullets;
        [Range(0, 1)] public float dropChance = .35f;

        [Header("Look")]
        public int[] walkFrames = { 0, 1, 2, 3 };
        public int windupFrame = 4, strikeFrame = 5, hurtFrame = 6, deadFrame = 7;
        [Min(.1f)] public float framesPerMetre = 1.4f;
        [Min(.5f)] public float corpseSeconds = 6f;
        [Tooltip("A blow this large, as a share of its health, tears it apart. 0 = it always falls whole.")]
        [Range(0, 2)] public float tearAt = .55f;

        [Header("Voice")]
        public SoundCue alertCue, attackCue, hurtCue, deathCue;
        [Range(0, 1)] public float voiceVolume = 1f;

        public bool IsRanged => attack is FiendAttack.Bolt or FiendAttack.Drum;
    }
}
