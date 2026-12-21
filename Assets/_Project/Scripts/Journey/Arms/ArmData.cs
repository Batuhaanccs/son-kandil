using SonKandil.Combat;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    public enum ArmShot { Hitscan, Shell, Chain }

    /// <summary>
    /// A weapon of the journey. Shot numbers and the 3D model come from the shared <see cref="WeaponData"/>;
    /// this adds what is different here: shared ammunition instead of magazines, shells and lightning.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Journey/Arm", fileName = "Arm_")]
    public sealed class ArmData : ScriptableObject
    {
        public string displayName;
        public WeaponData weapon;
        public PickupKind ammo = PickupKind.Bullets;
        [Min(0)] public int ammoPerShot = 1;
        [Min(1)] public int maxAmmo = 100;
        [Tooltip("Plays the reload clip between shots (heavy weapons).")]
        public bool worksTheAction;
        [Min(0)] public float viewPunch = 1.2f;
        [Min(0)] public float fovPunch = 1.5f;
        [Min(0)] public float selfPush;

        [Header("Shot")]
        public ArmShot shot = ArmShot.Hitscan;
        public ArmShell shell;
        [Min(1)] public float shellSpeed = 26f;
        [Min(0)] public float shellLift = 3f;
        [Tooltip("Chain lightning: jumps and reach.")]
        [Min(1)] public int chainJumps = 8;
        [Min(1)] public float chainReach = 11f;
        [ColorUsage(false, true)] public Color chainColor = new(1.2f, 2.2f, 3f);

        [Header("Sound")]
        public SoundCue fireCue;
        public SoundCue workCue;
    }
}
