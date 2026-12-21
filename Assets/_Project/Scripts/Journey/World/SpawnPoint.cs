using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Where a creature appears, which one, and in which wave of its encounter.</summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
        public FiendData fiend;
        [Min(0)] public int wave;
        [Min(0)] public float delay;
        [Tooltip("Asleep creatures stand in the level from the start and must notice the player.")]
        public bool asleep;

        private void OnDrawGizmos()
        {
            Gizmos.color = asleep ? Color.cyan : Color.red;
            Gizmos.DrawWireSphere(transform.position + Vector3.up, .5f);
            Gizmos.DrawLine(transform.position + Vector3.up, transform.position + Vector3.up + transform.forward);
        }
    }
}
