using SonKandil.Core.Omens;
using UnityEngine;

namespace SonKandil.AI.Perception
{
    /// <summary>
    /// Sight, checked from cheap to expensive (course order): range with sqrMagnitude, then the view
    /// cone angle, then a line-of-sight raycast against occluders. Values come from the agent's data.
    /// </summary>
    public sealed class VisionSensor : MonoBehaviour
    {
        [SerializeField] private Transform eye;
        [SerializeField] private LayerMask occluders;
        [Tooltip("Aim the LOS ray at this height above the target's pivot (chest).")]
        [SerializeField] private float targetHeight = 1.2f;

        [Tooltip("The night's omen shortens or lengthens sight (fog, eclipse). Optional.")]
        [SerializeField] private OmenEventChannel omenChannel;

        /// <summary>Base range from the agent's data; the omen scales it (see <see cref="EffectiveRange"/>).</summary>
        public float Range { get; set; } = 18f;
        public float FieldOfView { get; set; } = 110f;

        public float EffectiveRange => omenChannel != null ? Range * omenChannel.VisionMultiplier : Range;

        /// <summary>Result of the last check, for the debug overlay.</summary>
        public bool LastSeen { get; private set; }

        public Transform Eye => eye != null ? eye : transform;

        public bool CanSee(Transform target, out Vector3 seenPoint)
        {
            seenPoint = default;
            LastSeen = false;
            if (target == null) return false;

            Vector3 from = Eye.position;
            Vector3 to = target.position + Vector3.up * targetHeight;
            Vector3 delta = to - from;

            // 1) Range (no square root)
            float range = EffectiveRange;
            if (delta.sqrMagnitude > range * range) return false;

            // 2) Cone (horizontal facing is enough for upright billboard agents)
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            Vector3 forward = Eye.forward; forward.y = 0f;
            if (flat.sqrMagnitude > 0.0001f && Vector3.Angle(forward, flat) > FieldOfView * 0.5f) return false;

            // 3) Line of sight
            if (Physics.Raycast(from, delta.normalized, delta.magnitude, occluders, QueryTriggerInteraction.Ignore)) return false;

            seenPoint = target.position;
            LastSeen = true;
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Transform e = Eye;
            Gizmos.color = LastSeen ? new Color(1f, 0.3f, 0.2f, 0.8f) : new Color(1f, 0.9f, 0.3f, 0.5f);
            Vector3 f = e.forward; f.y = 0f; f.Normalize();
            Vector3 l = Quaternion.Euler(0f, -FieldOfView * 0.5f, 0f) * f;
            Vector3 r = Quaternion.Euler(0f, FieldOfView * 0.5f, 0f) * f;
            Gizmos.DrawLine(e.position, e.position + l * EffectiveRange);
            Gizmos.DrawLine(e.position, e.position + r * EffectiveRange);
            Gizmos.DrawLine(e.position + l * EffectiveRange, e.position + f * EffectiveRange);
            Gizmos.DrawLine(e.position + r * EffectiveRange, e.position + f * EffectiveRange);
        }
    }
}
