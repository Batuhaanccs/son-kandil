using SonKandil.Core.Audio;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Every number of the great serpent's fight. Tuned in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Journey/Serpent", fileName = "Serpent_")]
    public sealed class SerpentData : ScriptableObject
    {
        [Header("Words")]
        public string title = "Evren";
        [TextArea] public string rising, fleeing, returning, raging;

        [Header("Life")]
        [Min(1)] public float maxHealth = 4800f;
        [Tooltip("It dives back under the ash at this share of life, and waits at the bottom.")]
        [Range(0, 1)] public float fleeAt = .66f;
        [Range(0, 1)] public float rageAt = .33f;
        [Tooltip("Share of a blow that passes the scales / the open throat / a stunned head.")]
        [Min(0)] public float scaleShare = .25f, throatShare = 2.4f, stunShare = 1.5f;
        [Tooltip("The yatagan on a stunned head.")]
        [Min(0)] public float bladeShare = 5f;
        [Tooltip("Damage into the open throat that makes it choke on its own fire.")]
        [Min(1)] public float chokeDamage = 300f;
        [Min(.2f)] public float chokeSeconds = 3.2f;

        [Header("Circling")]
        [Min(0)] public float circleSpeed = 20f;
        [Min(0)] public float attackSpeed = 4f;
        [Min(1)] public float acceleration = 24f;
        [Tooltip("Nearest and farthest from the middle of the shaft while the player walks down / at the bottom.")]
        public Vector2 shaftRadius = new(11.5f, 15.5f), pitRadius = new(17f, 18.5f);
        [Tooltip("Height over the player in the shaft / over the floor at the bottom.")]
        public float heightInShaft = 2.5f, heightInPit = 8.5f;
        [Min(0)] public float sway = 3.4f;
        [Min(1)] public float swaySeconds = 6.5f;
        [Min(1)] public float climbSpeed = 13f;
        [Min(1)] public float neckLength = 12f;
        [Min(.01f)] public float headSmooth = .3f;
        [Tooltip("Rest between two attacks (seconds, least and most).")]
        public Vector2 pause = new(1.5f, 2.6f);
        [Range(.1f, 1)] public float ragePause = .5f;

        [Header("Rising and diving")]
        [Min(1)] public float riseSpeed = 27f;
        [Min(0)] public float depth = 34f;
        [Min(0)] public float riseAbove = 7f;
        [Min(.1f)] public float roarSeconds = 1.7f;

        [Header("Breath")]
        [Min(.2f)] public float inhale = 1.4f;
        [Min(.2f)] public float blow = 2.3f;
        [Min(1)] public float breathDistance = 11f;
        [Min(0)] public float breathRise = 2.8f;
        [Tooltip("The fire runs this far to each side of where the player stood.")]
        [Min(0)] public float sweep = 8f;
        [Min(0)] public float breathDamage = 8f;

        [Header("Bite")]
        public FireMark mark;
        [Min(.2f)] public float biteDelay = 1.05f;
        [Min(.5f)] public float biteRadius = 3.3f;
        [Min(0)] public float biteDamage = 26f;
        [Tooltip("Its jaw stays in the stone this long: the time for the blade.")]
        [Min(0)] public float stuckSeconds = 2.3f;

        [Header("Spit")]
        public EnemyBolt bolt;
        [Min(1)] public int spitVolleys = 3, spitCount = 3;
        [Range(0, 90)] public float spitSpread = 13f;
        [Min(1)] public float spitSpeed = 19f;
        [Min(0)] public float spitDamage = 9f;
        [Min(.05f)] public float spitEvery = .42f;

        [Header("Tail (bottom only)")]
        public ShockRing ring;
        [Min(1)] public int tailBlows = 2;
        [Min(.2f)] public float tailWindup = 1.1f, tailEvery = 1.25f;
        [Min(1)] public float ringReach = 24f, ringSpeed = 12f;
        [Min(0)] public float ringDamage = 15f;

        [Header("Burning sky (last part only)")]
        [Min(1)] public int rainVolleys = 3, rainCount = 5;
        [Min(.2f)] public float rainDelay = 1.15f, rainEvery = .75f, rainRadius = 2.6f;
        [Min(0)] public float rainScatter = 8f, rainDamage = 15f;

        [Header("Reward")]
        [Min(0)] public int chokeEmbers = 7, fallEmbers = 30;
        [Min(0)] public float emberFlame = 4f;
        [Min(0)] public int turnSpoils = 4, turnRemedies = 2;

        [Header("Voice and dust")]
        public SoundCue roarCue, inhaleCue, breathCue, biteCue, chokeCue, hurtCue, deathCue, burrowCue;
        public PooledObject dust, blast, blood;
    }
}
