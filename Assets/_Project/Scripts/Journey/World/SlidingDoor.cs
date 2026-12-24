using SonKandil.Core.Audio;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.Journey
{
    /// <summary>A door that moves (and, for the rolling stones, turns) between two poses. Can ask for a key.</summary>
    public sealed class SlidingDoor : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private Transform leaf;
        [SerializeField] private Vector3 openOffset = new(0f, 3.4f, 0f);
        [Tooltip("Degrees around the leaf's local forward axis while opening (rolling stones).")]
        [SerializeField] private float roll;
        [SerializeField, Min(.05f)] private float seconds = .8f;
        [SerializeField] private bool startsOpen;
        [Tooltip("Opens by itself when the player comes near (with the key, if one is needed).")]
        [SerializeField] private bool automatic;
        [SerializeField] private bool needsKey;
        [SerializeField] private PickupKind key = PickupKind.SunKey;
        [SerializeField, Min(.5f)] private float automaticRange = 4f;
        [SerializeField] private SoundCue moveCue, lockedCue;
        [SerializeField] private NavMeshObstacle obstacle;
        [Tooltip("Creatures may walk through once the door is this far open.")]
        [SerializeField, Range(0, 1)] private float clearAt = .75f;

        private Vector3 _shut;
        private Quaternion _shutRotation;
        private float _open;
        private bool _wantOpen, _told;

        public bool IsOpen => _wantOpen;
        /// <summary>0 = shut, 1 = the way is free.</summary>
        public float Openness => _open;
        public PickupKind Key => key;
        public static event System.Action<SlidingDoor> Refused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents() => Refused = null;

        private void Awake()
        {
            _shut = leaf.localPosition;
            _shutRotation = leaf.localRotation;
            _wantOpen = startsOpen;
            _open = startsOpen ? 1f : 0f;
            Apply();
        }

        public void SetOpen(bool open, bool instantly = false)
        {
            if (open != _wantOpen && !instantly) context.Play(moveCue, leaf.position);
            _wantOpen = open;
            if (!instantly) return;
            _open = open ? 1f : 0f;
            Apply();
        }

        private void Update()
        {
            if (automatic && !_wantOpen)
            {
                bool near = (context.Player.position - transform.position).sqrMagnitude < automaticRange * automaticRange;
                if (!near) _told = false;
                else if (!needsKey || context.PlayerHealth.TryGetComponent(out Satchel satchel) && satchel.Has(key)) SetOpen(true);
                else if (!_told)
                {
                    _told = true;
                    context.Play(lockedCue, transform.position);
                    Refused?.Invoke(this);
                }
            }
            float target = _wantOpen ? 1f : 0f;
            if (_open == target) return; // MoveTowards lands on it exactly
            _open = Mathf.MoveTowards(_open, target, Time.deltaTime / seconds);
            Apply();
        }

        private void Apply()
        {
            float k = _open * _open * (3f - 2f * _open);
            leaf.localPosition = _shut + openOffset * k;
            leaf.localRotation = _shutRotation * Quaternion.Euler(0f, 0f, roll * k);
            if (obstacle != null) obstacle.enabled = _open < clearAt;
        }
    }
}
