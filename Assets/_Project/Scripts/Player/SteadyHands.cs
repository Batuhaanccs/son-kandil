using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// The hands hang on the head, not on the shaken picture. Their own camera follows the picture only a
    /// little way, so a blast rattles them instead of throwing them across the screen.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class SteadyHands : MonoBehaviour
    {
        [Tooltip("The eye before any shake is added.")]
        [SerializeField] private Transform head;
        [Tooltip("The camera that is shaken.")]
        [SerializeField] private Transform picture;
        [SerializeField, Min(0)] private float mostMetres = .025f;
        [SerializeField, Min(0)] private float mostDegrees = 1.5f;

        private void LateUpdate() => transform.SetPositionAndRotation(
            head.position + Vector3.ClampMagnitude(picture.position - head.position, mostMetres),
            Quaternion.RotateTowards(head.rotation, picture.rotation, mostDegrees));
    }
}
