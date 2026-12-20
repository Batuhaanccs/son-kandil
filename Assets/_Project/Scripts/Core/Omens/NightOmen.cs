using UnityEngine;

namespace SonKandil.Core.Omens
{
    /// <summary>
    /// The sign a night comes under: its weather, what it does to every creature's senses and the
    /// scripted moments it brings (wind gusts that blow out wall torches, lightning, an eclipse peak).
    /// Enemy counts stay in the night's own data; an omen changes how the night looks, sounds and plays.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Waves/Night Omen", fileName = "Omen_")]
    public sealed class NightOmen : ScriptableObject
    {
        [Tooltip("Short name shown on the night card and the top band (e.g. Sis).")]
        public string displayName = "Durgun Ay";
        [Tooltip("One line under the night title telling the player what this sign means.")]
        [TextArea(1, 3)] public string cardLine;

        [Header("Senses (every NavMesh agent: guards, travelers, elites)")]
        [Tooltip("Multiplies sight range. Fog shortens it.")]
        [Range(0.2f, 1.5f)] public float visionMultiplier = 1f;
        [Tooltip("Multiplies hearing reach. A howling wind swallows gunshots.")]
        [Range(0.2f, 1.5f)] public float hearingMultiplier = 1f;

        [Header("Wind gusts (0 = calm)")]
        [Tooltip("Average seconds between gusts.")]
        [Min(0)] public float gustInterval;
        [Tooltip("Random spread added to or taken from the interval.")]
        [Min(0)] public float gustJitter = 4f;
        [Tooltip("Seconds after nightfall before the first gust.")]
        [Min(0)] public float firstGust = 12f;
        [Tooltip("Lit wall torches each gust blows out.")]
        [Min(0)] public int torchesPerGust = 2;

        [Header("Lightning (0 = none)")]
        [Min(0)] public float lightningInterval;
        [Min(0)] public float lightningJitter = 5f;
        [Min(0)] public float firstLightning = 6f;

        [Header("Peak (eclipse, darkest hour)")]
        public bool hasPeak;
        [Tooltip("Seconds after nightfall when the peak begins.")]
        [Min(0)] public float peakStart = 50f;
        [Min(0)] public float peakDuration = 35f;
        [Tooltip("Extra sight multiplier while the peak lasts.")]
        [Range(0.2f, 1.5f)] public float peakVisionMultiplier = 0.7f;
        [Tooltip("Line shown on the top band when the peak begins.")]
        public string peakLine = "Ay tutuldu";
        [Tooltip("Second line of the peak card.")]
        [TextArea(1, 2)] public string peakSubline;
    }
}
