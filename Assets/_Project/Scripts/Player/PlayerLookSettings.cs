using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>Look tuning. Kept separate from movement so the options menu can edit it alone.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Player/Look Settings", fileName = "PlayerLookSettings")]
    public sealed class PlayerLookSettings : ScriptableObject
    {
        [Tooltip("Degrees per pixel of mouse movement.")]
        [Range(0.01f, 1f)] public float mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full stick deflection.")]
        [Range(30f, 540f)] public float gamepadSensitivity = 200f;
        public bool invertY;
        [Range(45f, 89f)] public float maxPitch = 85f;

        [Header("Recoil recovery")]
        [Tooltip("How fast recoil kick returns to zero (higher = snappier).")]
        [Min(0)] public float recoilRecoverySpeed = 9f;
    }
}
