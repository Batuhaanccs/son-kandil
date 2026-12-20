using System.Collections.Generic;
using SonKandil.Core.Pooling;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.Interaction
{
    /// <summary>Where bought powder kegs appear (next to the market stall), with the scene references they need.</summary>
    public sealed class BarrelSupply : MonoBehaviour
    {
        [SerializeField] private ExplosiveBarrel barrelPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private PrefabPool effectPool;
        [Tooltip("Live deliveries, including dawn gifts. The two original wall kegs are separate.")]
        [SerializeField, Min(1)] private int deliveryLimit = 8;
        [SerializeField, Min(1f)] private float spacing = 1.15f;
        [SerializeField, Range(1, 4)] private int searchRings = 2;

        private readonly List<ExplosiveBarrel> _delivered = new();

        public bool CanDeliver(int quantity) => TryLocate(quantity, out _);

        public bool Spawn()
        {
            if (!TryLocate(1, out Vector3 point)) return false;
            ExplosiveBarrel b = Instantiate(barrelPrefab, point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            b.Initialise(effectPool);
            _delivered.Add(b);
            return true;
        }

        // Both validation and delivery walk the same fixed grid. Two kegs in one gift
        // must fit before either one is granted, even during the same physics frame.
        private bool TryLocate(int quantity, out Vector3 point)
        {
            point = default;
            if (!barrelPrefab || !spawnPoint || quantity < 1) return false;
            _delivered.RemoveAll(b => !b);
            if (quantity > deliveryLimit - _delivered.Count) return false;

            for (int ring = 0; ring <= searchRings; ring++)
            for (int x = -ring; x <= ring; x++)
            for (int z = -ring; z <= ring; z++)
            {
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) != ring) continue;
                Vector3 candidate = spawnPoint.position + new Vector3(x * spacing, 0, z * spacing);
                if (ClearSpot(candidate, out point) && --quantity == 0) return true;
            }
            return false;
        }

        private bool ClearSpot(Vector3 candidate, out Vector3 point)
        {
            point = default;
            if (!Physics.Raycast(candidate + Vector3.up * .5f, Vector3.down, out var ground,
                    1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || ground.rigidbody || ground.normal.y < .98f
                || Mathf.Abs(ground.point.y - candidate.y) > .3f) return false;
            if (!NavMesh.SamplePosition(ground.point, out _, .25f, NavMesh.AllAreas)) return false;

            // PowderKeg's pivot sits at its base. Include the bands and fuse in clearance.
            point = ground.point + Vector3.up * .035f;
            foreach (var keg in _delivered)
                if ((keg.transform.position - point).sqrMagnitude < .95f * .95f) return false;
            return !Physics.CheckBox(point + Vector3.up * .6f, new Vector3(.45f, .6f, .45f),
                Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
