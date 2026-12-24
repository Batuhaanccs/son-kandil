using System;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.Journey
{
    /// <summary>
    /// Bozkurt. Runs from one stop to the next, waits for the player there and howls; during a fight she
    /// leaves her post to bite whatever is nearest. Nothing in the valley can hurt her.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class WolfGuide : MonoBehaviour
    {
        [Serializable]
        public struct Stop
        {
            public Transform place;
            [Tooltip("She does not move on before this fight is won.")]
            public Encounter until;
            [TextArea] public string words;
        }

        [SerializeField] private JourneyContext context;
        [SerializeField] private JourneyDirector director;
        [SerializeField] private Renderer sprite;
        [SerializeField] private Stop[] stops = Array.Empty<Stop>();

        [Header("Leading")]
        [Tooltip("Moves on when the player is this near.")]
        [SerializeField, Min(1)] private float leadDistance = 9f;
        [SerializeField, Min(0)] private float runSpeed = 10f;
        [SerializeField, Min(1)] private float howlEvery = 14f;

        [Header("Biting")]
        [SerializeField, Min(0)] private float huntRange = 16f, biteRange = 1.8f, biteDamage = 26f, biteEvery = 3.2f;
        [Tooltip("Prey further above or below her than this is out of reach.")]
        [SerializeField, Min(.1f)] private float biteHeight = 1.6f;
        [SerializeField] private LayerMask walls = 1 << 6;

        [Header("Drawing")]
        [SerializeField, Min(0)] private float framesPerMetre = 1.1f;
        [SerializeField] private int standFrame = 4, sitFrame = 5, howlFrame = 6, lookBackFrame = 7;
        [SerializeField, Min(.2f)] private float howlSeconds = 2.6f;
        [SerializeField] private SoundCue howlCue, biteCue;

        private static readonly int FrameId = Shader.PropertyToID("_Frame"), FlipId = Shader.PropertyToID("_Flip"), FlashId = Shader.PropertyToID("_Flash");

        private NavMeshAgent _agent;
        private NavMeshPath _way;
        private MaterialPropertyBlock _block;
        private Fiend _prey;
        private int _stop, _attempt;
        private float _phase, _nextHowl, _howlUntil, _nextBite, _still, _nextLook;
        private bool _flip, _told;
        private Transform _call;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = runSpeed;
            _agent.updateRotation = false;
            _way = new NavMeshPath();
            _block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f || stops.Length == 0) return;
            if (_attempt != context.Attempt) ComeBack();
            if (!Hunt()) Lead();
            Draw();
        }

        /// <summary>The player woke at an earlier hearth: she waits again at the stop nearest to it.</summary>
        private void ComeBack()
        {
            _attempt = context.Attempt;
            _prey = null;
            _told = false;
            _nextLook = 0f;
            int near = 0;
            float best = float.MaxValue;
            for (int i = 0; i < stops.Length; i++)
            {
                float d = (stops[i].place.position - context.Player.position).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                near = i;
            }
            // Never past a fight that still has to be won.
            for (int i = 0; i < near; i++)
                if (stops[i].until != null && !stops[i].until.Cleared) { near = i; break; }
            _stop = near;
            if (NavMesh.SamplePosition(stops[near].place.position, out NavMeshHit hit, 4f, NavMesh.AllAreas)) _agent.Warp(hit.position);
        }

        // ---- Leading ----------------------------------------------------------------------------

        /// <summary>Leaves her round for good and waits at this place.</summary>
        public void Call(Transform place)
        {
            _call = place;
            _howlUntil = Time.time + howlSeconds;
            context.Play(howlCue, transform.position);
        }

        private void Lead()
        {
            if (_call != null)
            {
                if (Time.time > _howlUntil) Go(_call.position);
                return;
            }
            // Stops whose fight is already won are behind her.
            while (_stop < stops.Length - 1 && stops[_stop].until != null && stops[_stop].until.Cleared) Advance();
            Stop stop = stops[_stop];
            Vector3 place = stop.place.position;
            Go(place);
            bool there = Flat(place - transform.position) < 1.6f;
            if (!there) return;

            float player = Flat(context.Player.position - transform.position);
            if (player < leadDistance)
            {
                if (!_told && !string.IsNullOrEmpty(stop.words))
                {
                    _told = true;
                    director.Tell(stop.words);
                }
                if (stop.until == null && _stop < stops.Length - 1) Advance();
            }
            else if (player < 60f && Time.time > _nextHowl)
            {
                _nextHowl = Time.time + howlEvery;
                _howlUntil = Time.time + howlSeconds;
                context.Play(howlCue, transform.position);
            }
        }

        private void Advance()
        {
            _stop++;
            _told = false;
            _nextHowl = Time.time + 5f;
        }

        // ---- Biting -----------------------------------------------------------------------------

        private bool Hunt()
        {
            if (Time.time > _nextLook)
            {
                _nextLook = Time.time + .4f;
                _prey = Nearest();
            }
            if (_prey == null || !_prey.IsAlive) return false;
            Vector3 toPrey = _prey.transform.position - transform.position;
            Go(_prey.transform.position);
            if (Flat(toPrey) > biteRange + _agent.radius || Mathf.Abs(toPrey.y) > biteHeight || Time.time < _nextBite) return true;
            if (Physics.Linecast(transform.position + Vector3.up * .8f, _prey.transform.position + Vector3.up * .8f, walls, QueryTriggerInteraction.Ignore)) return true;
            _nextBite = Time.time + biteEvery;
            context.Play(biteCue, transform.position);
            toPrey.y = 0f;
            _prey.Health.TakeDamage(new DamageInfo(biteDamage, DamageType.Melee, _prey.transform.position + Vector3.up, toPrey.normalized, gameObject));
            return true;
        }

        /// <summary>The closest creature that has noticed somebody; sleepers and fliers are left alone.</summary>
        private Fiend Nearest()
        {
            Fiend best = null;
            float reach = huntRange;
            foreach (Fiend f in context.Fiends)
            {
                if (f == null || !f.IsAlive || f.Data.hover > 0f || !f.IsAlert) continue;
                float d = Flat(f.transform.position - transform.position);
                if (d >= reach || !CanReach(f.transform.position)) continue;
                reach = d;
                best = f;
            }
            return best;
        }

        private bool CanReach(Vector3 place) =>
            _agent.isOnNavMesh && NavMesh.SamplePosition(place, out NavMeshHit hit, 1.5f, NavMesh.AllAreas) &&
            _agent.CalculatePath(hit.position, _way) && _way.status == NavMeshPathStatus.PathComplete;

        // ---- Body -------------------------------------------------------------------------------

        private void Go(Vector3 to)
        {
            if (_agent.isOnNavMesh && Flat(to - _agent.destination) > .4f) _agent.SetDestination(to);
        }

        private void Draw()
        {
            Vector3 v = _agent.velocity;
            v.y = 0f;
            float speed = v.magnitude;
            int frame;
            if (speed > .4f)
            {
                _still = 0f;
                _phase += speed * framesPerMetre * Time.deltaTime;
                frame = Mathf.FloorToInt(_phase) % 4;
                Vector3 seen = transform.position - context.Player.position;
                float across = Vector3.Dot(Vector3.Cross(Vector3.up, seen).normalized, v / speed);
                if (Mathf.Abs(across) > .15f) _flip = across < 0f;
            }
            else
            {
                _still += Time.deltaTime;
                frame = Time.time < _howlUntil ? howlFrame : _still > 1.2f ? sitFrame : _stop > 0 ? standFrame : lookBackFrame;
            }
            sprite.GetPropertyBlock(_block);
            _block.SetFloat(FrameId, frame);
            _block.SetFloat(FlipId, _flip ? 1f : 0f);
            _block.SetFloat(FlashId, 0f);
            sprite.SetPropertyBlock(_block);
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
