using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// A stream of fire from one point to another. Stone stops it, so a pillar or a niche is shelter.
    /// Where it touches the ground the fire stays for a moment.
    /// </summary>
    public sealed class FlameJet : MonoBehaviour
    {
        [SerializeField] private ParticleSystem stream, scorch;
        [SerializeField] private Light glow;
        [SerializeField, Min(1)] private float speed = 34f;
        [Tooltip("Distance from the middle of the stream that burns.")]
        [SerializeField, Min(.1f)] private float width = 1.5f;
        [SerializeField, Min(.05f)] private float tick = .24f;
        [SerializeField, Min(0)] private float power = 60f;
        [SerializeField] private LayerMask walls = (1 << 0) | (1 << 6) | (1 << 10);

        [Header("Burning ground")]
        [SerializeField, Min(0)] private float groundSeconds = 1.4f, groundRadius = 1.3f;
        [Tooltip("Share of the stream's damage.")]
        [SerializeField, Range(0, 1)] private float groundShare = .5f;

        private const int Spots = 32;
        private readonly Vector3[] _spots = new Vector3[Spots];
        private readonly float[] _until = new float[Spots];
        private JourneyContext _context;
        private GameObject _owner;
        private float _damage, _nextTick, _nextSpot;
        private int _spot;
        private bool _blowing;

        public void Begin(JourneyContext context, GameObject owner, float damage)
        {
            _context = context;
            _owner = owner;
            _damage = damage;
            _blowing = true;
            stream.Play(true);
        }

        public void Aim(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            way /= Mathf.Max(.01f, length);
            bool blocked = Physics.Raycast(from, way, out RaycastHit hit, length + 1.5f, walls, QueryTriggerInteraction.Ignore);
            Vector3 end = blocked ? hit.point : to;
            length = Vector3.Distance(from, end);

            stream.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way));
            ParticleSystem.MainModule main = stream.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .85f, speed * 1.1f);
            main.startLifetime = length / speed;
            glow.transform.position = Vector3.Lerp(from, end, .7f) + Vector3.up;

            if (blocked && hit.normal.y > .4f && Time.time >= _nextSpot)
            {
                _nextSpot = Time.time + .07f;
                _spots[_spot] = end;
                _until[_spot] = Time.time + groundSeconds;
                _spot = (_spot + 1) % Spots;
                scorch.transform.position = end + Vector3.up * .1f;
                scorch.Emit(4);
            }

            Vector3 chest = _context.PlayerChest;
            float along = Mathf.Clamp(Vector3.Dot(chest - from, way), 0f, length);
            if (Time.time >= _nextTick && Vector3.Distance(chest, from + way * along) <= width &&
                !Physics.Linecast(from, chest, walls, QueryTriggerInteraction.Ignore)) Burn(_damage, way);
        }

        public void End()
        {
            _blowing = false;
            stream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        /// <summary>No fire left anywhere: the player woke at the hearth.</summary>
        public void Clear()
        {
            End();
            stream.Clear(true);
            scorch.Clear(true);
            for (int i = 0; i < Spots; i++) _until[i] = 0f;
        }

        private void Burn(float damage, Vector3 way)
        {
            _nextTick = Time.time + tick;
            _context.HurtPlayer(new DamageInfo(damage, DamageType.Fire, _context.PlayerChest, way, _owner));
        }

        private void Update()
        {
            glow.intensity = Mathf.MoveTowards(glow.intensity, _blowing ? power * Random.Range(.8f, 1.2f) : 0f, power * 6f * Time.deltaTime);
            glow.enabled = glow.intensity > .1f;
            if (_context == null || Time.time < _nextTick) return;
            Vector3 feet = _context.Player.position;
            for (int i = 0; i < Spots; i++)
            {
                if (_until[i] < Time.time) continue;
                Vector3 d = feet - _spots[i];
                if (d.y > 1.1f || d.y < -1.5f || new Vector2(d.x, d.z).sqrMagnitude > groundRadius * groundRadius) continue;
                Burn(_damage * groundShare, Vector3.up);
                return;
            }
        }
    }
}
