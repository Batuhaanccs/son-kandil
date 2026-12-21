using SonKandil.Player;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// Extra moves of the rigged first-person arms: the yatagan slash (base layer) and the left arm
    /// thrusting the kandil forward (its own masked layer, so the weapon hand keeps playing).
    /// </summary>
    public sealed class JourneyArms : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private HandLamp lamp;
        [SerializeField] private GameObject blade;
        [SerializeField] private WeaponViewmodel viewmodel;

        private static readonly int SlashId = Animator.StringToHash("Slash"), ThrustId = Animator.StringToHash("Thrust");
        private GameObject _sheathed;

        private void Awake() => blade.SetActive(false);
        private void OnEnable() => lamp.Burst += OnBurst;
        private void OnDisable() => lamp.Burst -= OnBurst;
        private void OnBurst() => animator.SetTrigger(ThrustId);

        public void DrawBlade()
        {
            if (_sheathed == null && viewmodel.Active != null) _sheathed = viewmodel.Active.gameObject;
            if (_sheathed != null) _sheathed.SetActive(false);
            blade.SetActive(true);
            animator.SetTrigger(SlashId);
        }

        public void SheatheBlade()
        {
            blade.SetActive(false);
            // A weapon picked up during the swing has already taken the hand.
            if (_sheathed != null && viewmodel.Active != null) viewmodel.Active.gameObject.SetActive(true);
            _sheathed = null;
        }
    }
}
