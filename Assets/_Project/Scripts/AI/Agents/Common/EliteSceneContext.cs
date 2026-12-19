using SonKandil.Core.Runtime;
using UnityEngine;

namespace SonKandil.AI.Agents
{
    /// <summary>
    /// Scene data that runtime-spawned elite agents need (they are prefabs and cannot reference the
    /// scene): where they climb in (and escape back out), where they can patrol, and who the player is.
    /// The spawner hands this to <see cref="IEliteAgent.Initialise"/>.
    /// </summary>
    public sealed class EliteSceneContext : MonoBehaviour
    {
        [Tooltip("Outside the walls, at the foot of a climbing link.")]
        public Transform[] entryPoints;
        [Tooltip("Hiding spots outside where hunters appear and wait (graveyard, ruins). Empty = entry points.")]
        public Transform[] lurkPoints;
        [Tooltip("Inside the caravanserai: courtyard and wall walk.")]
        public Transform[] patrolPoints;
        public TransformAnchor player;
        [Tooltip("Hired guards: hunters may go after one that stands exposed while the player is far away.")]
        public SonKandil.AI.Agents.Guard.GuardRoster guards;
        [Header("Boss (Tepegöz)")]
        [Tooltip("Where the boss appears, far out on the steppe.")]
        public Transform bossSpawn;
        [Tooltip("Standing spot in front of the gate where the boss smashes it.")]
        public Transform gateFront;
        public SonKandil.Combat.Health gate;

        [Tooltip("The kandil (any component implementing ISnuffableLight): the Al karısı's target.")]
        [SerializeField] private MonoBehaviour kandil;

        public ISnuffableLight Kandil => kandil as ISnuffableLight;

        public Transform RandomEntry() => entryPoints.Length > 0 ? entryPoints[Random.Range(0, entryPoints.Length)] : transform;

        public Transform RandomLurk() =>
            lurkPoints != null && lurkPoints.Length > 0 ? lurkPoints[Random.Range(0, lurkPoints.Length)] : RandomEntry();

        public Transform NearestEntry(Vector3 from)
        {
            Transform best = null;
            float bestD = float.MaxValue;
            foreach (Transform t in entryPoints)
            {
                float d = (t.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = t; }
            }
            return best;
        }

        private void OnDrawGizmos()
        {
            Draw(entryPoints, new Color(1f, 0.4f, 0.2f));
            Draw(lurkPoints, new Color(0.6f, 0.3f, 0.9f));
            Draw(patrolPoints, new Color(0.4f, 0.8f, 1f));
        }

        private static void Draw(Transform[] points, Color c)
        {
            if (points == null) return;
            Gizmos.color = c;
            foreach (Transform t in points) if (t != null) Gizmos.DrawWireSphere(t.position, 0.5f);
        }
    }
}
