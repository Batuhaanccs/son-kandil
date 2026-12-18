using SonKandil.Core.Runtime;
using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>
    /// A rope hanging outside the wall: hold Interact to climb up to the wall walk. Lets a player who
    /// jumped down outside get back in (the gate never opens for them).
    /// </summary>
    public sealed class ClimbPoint : MonoBehaviour, IInteractable
    {
        [SerializeField] private TransformAnchor player;
        [SerializeField] private Transform top;
        [SerializeField, Min(0.1f)] private float holdToClimb = 1.2f;
        [SerializeField] private string prompt = "[E basılı tut] İpe tırman";

        public bool CanInteract => top != null && player != null && player.IsSet;
        public string Prompt => prompt;
        public float HoldDuration => holdToClimb;
        public bool RepeatHold => false;

        public void Interact() { }

        public void CompleteHold()
        {
            Transform p = player.Value;
            // A CharacterController overrides transform moves while enabled.
            var cc = p.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            p.SetPositionAndRotation(top.position, Quaternion.LookRotation(Flat(top.forward)));
            if (cc != null) cc.enabled = true;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
        }

        private void OnDrawGizmos()
        {
            if (top == null) return;
            Gizmos.color = new Color(0.9f, 0.7f, 0.3f);
            Gizmos.DrawLine(transform.position, top.position);
            Gizmos.DrawWireSphere(top.position, 0.3f);
        }
    }
}
