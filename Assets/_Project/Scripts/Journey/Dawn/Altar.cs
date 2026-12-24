using System;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>The stone hearth at the foot of the world tree. The one place where the kandil can be put down.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Altar : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private JourneyContext context;
        [SerializeField] private JourneyDirector director;
        [SerializeField, TextArea] private string question = "[E]  Kandili ocağa bırak";
        [Tooltip("The lamp as it stands on the stone.")]
        [SerializeField] private GameObject standing;

        private bool _near;

        public bool IsTaken { get; private set; }
        public Vector3 Flame => standing.transform.position + Vector3.up * .7f;
        public event Action Given;

        private void Awake() => standing.SetActive(false);
        private void OnEnable() => input.InteractPressed += OnInteract;

        private void OnDisable()
        {
            input.InteractPressed -= OnInteract;
            Near(false);
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.transform == context.Player) Near(!IsTaken && director.Phase == JourneyPhase.Playing);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.transform == context.Player) Near(false);
        }

        private void Near(bool near)
        {
            if (_near == near) return;
            _near = near;
            director.Ask(near ? question : null);
        }

        private void OnInteract()
        {
            if (!_near || IsTaken || director.Phase != JourneyPhase.Playing) return;
            IsTaken = true;
            Near(false);
            standing.SetActive(true);
            Given?.Invoke();
        }
    }
}
