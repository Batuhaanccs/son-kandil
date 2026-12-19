using SonKandil.Core.Runtime;
using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>
    /// A rope hanging down the outside of the wall. Pressing Interact on it asks the player to take
    /// hold (<see cref="ClimbPointEventChannel"/>); <c>PlayerClimb</c> then does the climbing hand over
    /// hand. The rope runs straight up from the bottom of its collider to the height of <see cref="Top"/>,
    /// and the player faces from the rope towards <see cref="Top"/> (the wall walk behind the parapet).
    /// </summary>
    public sealed class ClimbPoint : MonoBehaviour, IInteractable, IAnchoredInteractable
    {
        [SerializeField] private TransformAnchor player;
        [Tooltip("Where the player stands on the wall walk after pulling over the parapet.")]
        [SerializeField] private Transform top;
        [SerializeField] private ClimbPointEventChannel climbRequested;
        [SerializeField] private string prompt = "Urgana tutun";
        [Tooltip("Height above the player's eyes where the prompt marker sits on the rope.")]
        [SerializeField] private float promptHeight = 0.2f;

        public bool CanInteract => top != null && player != null && player.IsSet && climbRequested != null;
        public string Prompt => prompt;
        public float HoldDuration => 0f;
        public bool RepeatHold => false;

        public Transform Top => top;
        /// <summary>Horizontal direction the climber faces: from the rope towards the wall walk.</summary>
        public Vector3 Facing => Flat(top.position - transform.position);
        /// <summary>Foot of the rope (bottom of its collider; the transform sits at the rope's middle).</summary>
        public Vector3 RopeBase
        {
            get
            {
                Vector3 p = transform.position;
                if (TryGetComponent(out Collider c)) p.y = c.bounds.min.y;
                return p;
            }
        }

        public Vector3 PromptAnchor(Vector3 viewPoint)
        {
            Vector3 p = RopeBase;
            p.y = Mathf.Clamp(viewPoint.y + promptHeight, p.y, top != null ? top.position.y : p.y);
            return p;
        }

        public void Interact()
        {
            if (CanInteract) climbRequested.Raise(this);
        }

        public void CompleteHold() { }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        private void OnDrawGizmos()
        {
            if (top == null) return;
            Gizmos.color = new Color(0.9f, 0.7f, 0.3f);
            Vector3 head = new Vector3(transform.position.x, top.position.y, transform.position.z);
            Gizmos.DrawLine(RopeBase, head);
            Gizmos.DrawLine(head, top.position);
            Gizmos.DrawWireSphere(top.position, 0.3f);
        }
    }
}
