using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Keeps the falling snow around the player. The flakes live in world space, so walking passes through them.</summary>
    public sealed class Snowfall : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float height = 9f;

        private void LateUpdate() => transform.position = target.position + Vector3.up * height;
    }
}
