using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>Lives on a viewmodel prefab: tells the weapon system where the muzzle is.</summary>
    public sealed class ViewmodelModel : MonoBehaviour
    {
        [SerializeField] private Transform muzzle;
        [SerializeField] private MuzzleFlash muzzleFlash;
        [Tooltip("Local position offset of this model relative to the viewmodel pivot.")]
        [SerializeField] private Vector3 holdOffset = new Vector3(0.18f, -0.17f, 0.35f);

        public Transform Muzzle => muzzle != null ? muzzle : transform;
        public MuzzleFlash MuzzleFlash => muzzleFlash;
        public Vector3 HoldOffset => holdOffset;
    }
}
