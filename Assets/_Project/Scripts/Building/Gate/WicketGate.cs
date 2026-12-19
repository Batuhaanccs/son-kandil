using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Interaction;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.Building
{
    public sealed class WicketGate : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform hinge;
        [SerializeField] private NavMeshObstacle obstacle;
        [SerializeField] private Collider leafCollider;
        [SerializeField] private Health mainGate;
        [SerializeField] private BoolEventChannel wicketOpenChanged;
        [SerializeField] private GameStateEventChannel stateChanged;
        [SerializeField] private SoundEventChannel sound;
        [SerializeField] private SoundCue openCue, closeCue;
        [SerializeField, Min(0.1f)] private float openSeconds = 8f;
        [SerializeField, Min(1f)] private float openGateDamageMultiplier = 2f;
        [SerializeField] private float openAngle = 95f;
        [SerializeField, Min(1f)] private float degreesPerSecond = 240f;
        private Quaternion _closed;
        private float _deadline;

        public bool IsOpen { get; private set; }
        public bool CanInteract => isActiveAndEnabled && (mainGate == null || mainGate.IsAlive);
        public string Prompt => IsOpen ? "Kapıcığı kapat" : "Kapıcığı aç";
        public float HoldDuration => 0f;
        public bool RepeatHold => false;
        public void CompleteHold() { }

        private void Awake()
        {
            if (hinge != null) _closed = hinge.localRotation;
        }

        private void OnEnable()
        {
            if (stateChanged != null) stateChanged.Raised += OnState;
            SetOpen(false, false);
        }

        private void OnDisable()
        {
            if (stateChanged != null) stateChanged.Raised -= OnState;
            if (IsOpen) SetOpen(false, false);
            if (hinge != null) hinge.localRotation = _closed;
        }

        private void OnState(GameStateChange change)
        {
            if (IsOpen && !change.Paused && change.Current != GameState.Night && change.Current != GameState.Prep)
                SetOpen(false, false);
        }

        public void Interact()
        {
            if (CanInteract) SetOpen(!IsOpen, true);
        }

        private void Update()
        {
            if (IsOpen && Time.time >= _deadline) SetOpen(false, true);
            if (hinge == null) return;
            Quaternion goal = IsOpen ? _closed * Quaternion.Euler(0f, openAngle, 0f) : _closed;
            hinge.localRotation = Quaternion.RotateTowards(hinge.localRotation, goal, degreesPerSecond * Time.deltaTime);
        }

        private void SetOpen(bool open, bool audible)
        {
            IsOpen = open;
            _deadline = Time.time + openSeconds;
            if (obstacle != null)
            {
                obstacle.carving = !open;
                obstacle.enabled = !open;
            }
            if (leafCollider != null) leafCollider.enabled = !open;
            if (mainGate != null) mainGate.WicketDamageMultiplier = open ? openGateDamageMultiplier : 1f;
            if (audible && sound != null) sound.Play(open ? openCue : closeCue, transform.position);
            if (wicketOpenChanged != null) wicketOpenChanged.Raise(open);
        }
    }
}
