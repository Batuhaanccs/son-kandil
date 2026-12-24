using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>While the roof comes down: drops a slab on the road ahead of whoever is running along it.</summary>
    public sealed class RockFall : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private SoulStream way;
        [SerializeField] private FallingSlab[] slabs = System.Array.Empty<FallingSlab>();
        [SerializeField] private Vector2 pause = new(.7f, 1.5f), ahead = new(7f, 22f);
        [SerializeField, Min(0)] private float sideways = 3.4f, radius = 2.3f, damage = 16f;
        [SerializeField, Min(.2f)] private float warning = 1.15f;
        [SerializeField] private LayerMask stone = 1 << 6;

        private float _next;

        public bool IsFalling { get; set; }

        private void Update()
        {
            if (!IsFalling || Time.deltaTime <= 0f || Time.time < _next || !context.PlayerHealth.IsAlive) return;
            _next = Time.time + Random.Range(pause.x, pause.y);
            Road road = way.Road;
            float at = road.Along(context.Player.position) + Random.Range(ahead.x, ahead.y);
            if (at > road.Length - 6f) return;
            Vector3 place = road.At(at, out Vector3 along) + Vector3.Cross(Vector3.up, along).normalized * Random.Range(-sideways, sideways);
            if (!Physics.Raycast(place + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, stone, QueryTriggerInteraction.Ignore)) return;
            context.Pool.Spawn(slabs[Random.Range(0, slabs.Length)], floor.point, Quaternion.identity).Launch(context, radius, warning, damage);
        }
    }
}
