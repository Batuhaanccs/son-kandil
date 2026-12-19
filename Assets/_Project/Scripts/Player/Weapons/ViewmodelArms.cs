using System;
using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// The player's rigged first-person arms. The weapon models live in the right hand (bone-parented
    /// in the FBX), so every clip moves hands and gun together. An Animator plays per weapon type
    /// (pistol, long gun): a locomotion blend tree (idle / walk / run) driven by the player's real
    /// horizontal speed, plus draw, fire and reload states. <see cref="WeaponViewmodel"/> calls in
    /// here instead of moving a floating gun, and still adds mouse-look sway on top.
    /// </summary>
    public sealed class ViewmodelArms : MonoBehaviour
    {
        [Serializable]
        private sealed class Entry
        {
            public WeaponData weapon;
            public ViewmodelModel model;
            [Tooltip("Animator WeaponType: 0 = pistol, 1 = long gun.")]
            public int weaponType;
        }

        [SerializeField] private Animator animator;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        [Tooltip("Length of the reload clips in seconds (they are played faster or slower to match each weapon's reload time).")]
        [SerializeField, Min(0.1f)] private float reloadClipLength = 2f;
        [SerializeField, Min(0)] private float speedDamping = 0.1f;

        [Header("Ritual poses (rope, flint and steel)")]
        [Tooltip("Flint and fire-steel meshes in the hands: shown only while striking.")]
        [SerializeField] private GameObject[] strikeProps = Array.Empty<GameObject>();
        [Tooltip("Where steel meets flint (sparks start here). Falls back to a point in front of the camera.")]
        [SerializeField] private Transform sparkPoint;
        [Tooltip("How fast the ritual layer (rope / flint poses) fades in and out over the weapon poses.")]
        [SerializeField, Min(0.1f)] private float ritualFadeSpeed = 8f;

        [Header("Rest pose under the viewmodel pivot (set by the setup script)")]
        [SerializeField] private Vector3 basePosition;
        [SerializeField] private Quaternion baseRotation = Quaternion.identity;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int WeaponTypeId = Animator.StringToHash("WeaponType");
        private static readonly int DrawId = Animator.StringToHash("Draw");
        private static readonly int FireId = Animator.StringToHash("Fire");
        private static readonly int ReloadId = Animator.StringToHash("Reload");
        private static readonly int ReloadSpeedId = Animator.StringToHash("ReloadSpeed");
        private static readonly int CancelId = Animator.StringToHash("Cancel");
        private static readonly int RitualId = Animator.StringToHash("Ritual");
        private static readonly int ClimbPhaseId = Animator.StringToHash("ClimbPhase");
        private static readonly int StrikeId = Animator.StringToHash("Strike");
        private static readonly int MantleId = Animator.StringToHash("Mantle");

        private int _ritualLayer = -1;
        private float _ritualWeight;

        private Entry _equipped;
        private ArmsRitual _ritual;

        public Vector3 BasePosition => basePosition;
        public Quaternion BaseRotation => baseRotation;
        public ArmsRitual Ritual => _ritual;
        public Transform SparkPoint => sparkPoint;

        /// <summary>True when the Animator has the rope and flint states (otherwise the arms hide during rituals).</summary>
        public bool SupportsRituals => _ritualLayer >= 0;

        private void Awake()
        {
            _ritualLayer = animator != null ? animator.GetLayerIndex("Ritual") : -1;
            foreach (GameObject prop in strikeProps) if (prop != null) prop.SetActive(false);
        }

        /// <summary>Shows the arms with this weapon in hand; false if the arms have no model for it.</summary>
        public bool TryEquip(WeaponData weapon, out ViewmodelModel model)
        {
            model = null;
            Entry found = null;
            foreach (Entry e in entries) if (e.weapon == weapon) found = e;
            if (found == null) return false;

            gameObject.SetActive(true);
            foreach (Entry e in entries) if (e.model != null) e.model.gameObject.SetActive(e == found);
            animator.SetInteger(WeaponTypeId, found.weaponType);
            animator.ResetTrigger(FireId);
            animator.ResetTrigger(ReloadId);
            animator.ResetTrigger(CancelId);
            animator.SetTrigger(DrawId);
            model = found.model;
            _equipped = found;
            _ritual = ArmsRitual.None;
            animator.SetInteger(RitualId, 0);
            foreach (GameObject prop in strikeProps) if (prop != null) prop.SetActive(false);
            return true;
        }

        /// <summary>
        /// Switches the empty hands to a ritual pose, or back to the weapon (<see cref="ArmsRitual.None"/>;
        /// the weapon then comes back through <see cref="TryEquip"/> and its draw clip).
        /// </summary>
        public void SetRitual(ArmsRitual pose)
        {
            _ritual = pose;
            foreach (Entry e in entries)
                if (e.model != null) e.model.gameObject.SetActive(pose == ArmsRitual.None && e == _equipped);
            foreach (GameObject prop in strikeProps) if (prop != null) prop.SetActive(pose == ArmsRitual.Strike);
            if (!isActiveAndEnabled) return;
            animator.ResetTrigger(StrikeId);
            animator.ResetTrigger(MantleId);
            animator.ResetTrigger(FireId);
            animator.ResetTrigger(ReloadId);
            animator.SetInteger(RitualId, (int)pose);
        }

        /// <summary>Where the hands are in the hand-over-hand cycle (0..1 = one pull with each hand).</summary>
        public void SetClimbPhase(float phase)
        {
            if (isActiveAndEnabled) animator.SetFloat(ClimbPhaseId, Mathf.Repeat(phase, 1f));
        }

        public void PlayStrike()
        {
            if (isActiveAndEnabled) animator.SetTrigger(StrikeId);
        }

        public void PlayMantle()
        {
            if (isActiveAndEnabled) animator.SetTrigger(MantleId);
        }

        public void Fire() => animator.SetTrigger(FireId);

        public void Reload(float duration)
        {
            animator.SetFloat(ReloadSpeedId, reloadClipLength / Mathf.Max(0.1f, duration));
            animator.ResetTrigger(CancelId); // a cancel left over from a weapon switch must not cut this reload
            animator.SetTrigger(ReloadId);
        }

        public void CancelReload()
        {
            animator.ResetTrigger(ReloadId);
            animator.SetTrigger(CancelId);
        }

        private void Update()
        {
            if (_ritualLayer >= 0)
            {
                _ritualWeight = Mathf.MoveTowards(_ritualWeight, _ritual != ArmsRitual.None ? 1f : 0f, ritualFadeSpeed * Time.deltaTime);
                animator.SetLayerWeight(_ritualLayer, _ritualWeight);
            }
            if (motor == null) return;
            // Blend tree follows how fast the player really moves (m/s on the ground, 0 in the air).
            Vector3 v = motor.Velocity;
            float speed = motor.IsGrounded ? new Vector2(v.x, v.z).magnitude : 0f;
            animator.SetFloat(SpeedId, speed, speedDamping, Time.deltaTime);
        }
    }
}
