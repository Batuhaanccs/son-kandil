using UnityEngine;

namespace SonKandil.Rendering
{
    /// <summary>
    /// One time-of-day look: the sky light (sun or moon), ambient, fog and the procedural sky.
    /// <see cref="DayNightLighting"/> blends between these when the game state changes, so the
    /// whole mood of a phase is tuned in one asset instead of scattered scene values.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Rendering/Lighting Preset", fileName = "LightingPreset")]
    public sealed class LightingPreset : ScriptableObject
    {
        [Header("Sky light (directional)")]
        public Color lightColor = new Color(0.55f, 0.65f, 1f);
        [Min(0)] public float lightIntensity = 0.5f;
        [Tooltip("Pitch (elevation) and yaw of the directional light, in degrees.")]
        public Vector2 lightAngles = new Vector2(35f, -150f);

        [Header("Ambient (trilight)")]
        [ColorUsage(false, true)] public Color ambientSky = new Color(0.16f, 0.18f, 0.28f);
        [ColorUsage(false, true)] public Color ambientEquator = new Color(0.12f, 0.12f, 0.17f);
        [ColorUsage(false, true)] public Color ambientGround = new Color(0.06f, 0.06f, 0.08f);

        [Header("Fog")]
        public Color fogColor = new Color(0.06f, 0.07f, 0.11f);
        [Min(0)] public float fogDensity = 0.024f;

        [Header("Sky (SonKandil/NightSky)")]
        public Color zenith = new Color(0.02f, 0.025f, 0.06f);
        public Color horizon = new Color(0.07f, 0.08f, 0.13f);
        public Color horizonGlow = new Color(0.18f, 0.12f, 0.12f);
        [Min(0)] public float starBrightness = 1.6f;
        [Tooltip("Colour of the disc drawn where the directional light comes from (moon or sun).")]
        public Color discColor = new Color(0.85f, 0.88f, 1f);
        [Range(0.0002f, 0.02f)] public float discSize = 0.0008f;
        [Range(0f, 3f)] public float discHalo = 0.45f;
        [Range(0f, 1f)] public float cloudDensity = 0.32f;
        [Range(0f, 0.25f)] public float cloudSpeed = 0.016f;
        [Range(0f, 1f)] public float eclipse = 0f;
    }
}
