using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.AI.Agents.Traveler
{
    /// <summary>Off-duty powder hands. Only the sprite is present, never a second rescue or combat target.</summary>
    [System.Serializable]
    public sealed class CourtyardWalk
    {
        [SerializeField, Range(0, 3)] private int limit = 3;
        [SerializeField, Min(.1f)] private float pace = 1.1f;
        [SerializeField, Min(0f)] private float restSeconds = 3.5f;
        [SerializeField, Min(0f)] private float greetingDistance = 1.65f;
        [Tooltip("Courtyard stops in world space (start X/Z, end X/Z). Keep the centre free for the lantern.")]
        [SerializeField] private Vector4[] routes =
        {
            new(-7f, 3.5f, -6f, -9f),     // Stable and inn
            new(6.8f, -6.8f, 7.7f, 4.6f), // Fountain and apothecary
            new(3.6f, 8f, -5f, 10.5f)     // Well and smith
        };

        private const int RosterSize = 6;
        private readonly List<TravelerProfile> _roster = new(RosterSize);
        private readonly List<Walker> _walkers = new(3);
        private static readonly int Frame = Shader.PropertyToID("_Frame");
        private MaterialPropertyBlock _block;
        private TravelerSpriteView _view;
        public bool Active => _walkers.Count > 0;

        private sealed class Walker
        {
            public Renderer Sprite;
            public Vector3[] Path;
            public int Target = 1, Step = 1, LastFrame = -1;
            public float Wait, Distance, Pace;
        }

        public void Remember(TravelerBrain traveler)
        {
            // Named survivors are already visible at their stalls. Only arrivals inside serve the guns.
            if (!traveler.IsAnonymous || !traveler.IsInside || !traveler.Profile || !traveler.Profile.spriteMaterial)
                return;
            if (_roster.Count == RosterSize) _roster.RemoveAt(0);
            _roster.Add(traveler.Profile);
        }

        public void Close(bool resetRoster = false)
        {
            foreach (Walker w in _walkers)
            {
                if (!w.Sprite) continue;
                w.Sprite.gameObject.SetActive(false);
                Object.Destroy(w.Sprite.gameObject);
            }
            _walkers.Clear();
            if (resetRoster) _roster.Clear();
        }

        public void Open(TravelerBrain prefab, int day)
        {
            if (!prefab || _roster.Count == 0 || routes == null ||
                !prefab.TryGetComponent(out _view) || !_view.Sprite) return;
            int count = Mathf.Min(Mathf.Clamp(limit, 0, 3), _roster.Count);
            _block ??= new MaterialPropertyBlock();
            var path = new NavMeshPath();
            for (int i = 0; i < routes.Length && _walkers.Count < count; i++)
            {
                Vector4 stops = routes[(i + day) % routes.Length];
                Vector3 a = new(stops.x, 0, stops.y), b = new(stops.z, 0, stops.w);
                if ((i + day) % 2 != 0) (a, b) = (b, a);
                if (!NavMesh.SamplePosition(a, out var start, 1f, NavMesh.AllAreas) ||
                    !NavMesh.SamplePosition(b, out var end, 1f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                Vector3[] corners = path.corners;
                if (corners.Length < 2) continue;
                int slot = _walkers.Count;
                TravelerProfile profile = _roster[(day + slot) % _roster.Count];
                Renderer sprite = Object.Instantiate(_view.Sprite, corners[0] + _view.Sprite.transform.localPosition,
                    Quaternion.identity);
                sprite.name = $"Morning Guest {slot + 1}";
                sprite.sharedMaterial = profile.spriteMaterial;
                _walkers.Add(new Walker
                {
                    Sprite = sprite, Path = corners, Pace = pace * (1f - .09f * slot), Wait = slot * .85f
                });
            }
        }

        public void Tick(Transform viewer)
        {
            if (Time.deltaTime <= 0f) return;
            foreach (Walker w in _walkers)
            {
                Transform body = w.Sprite.transform;
                Vector3 toViewer = viewer ? viewer.position - body.position : Vector3.zero;
                bool greet = viewer && toViewer.sqrMagnitude < greetingDistance * greetingDistance;
                Vector3 target = w.Path[w.Target] + _view.Sprite.transform.localPosition;
                bool moving = !greet && w.Wait <= 0f;
                bool back = !greet && Vector3.Dot(target - body.position, toViewer) < 0f;
                if (moving)
                {
                    Vector3 next = Vector3.MoveTowards(body.position, target, w.Pace * Time.deltaTime);
                    w.Distance += Vector3.Distance(body.position, next);
                    body.position = next;
                    if (next == target)
                    {
                        if (w.Target == 0 || w.Target == w.Path.Length - 1)
                        {
                            w.Step *= -1;
                            w.Wait = restSeconds * w.Pace / pace;
                            w.Distance = 0f;
                        }
                        w.Target += w.Step;
                    }
                }
                else w.Wait -= Time.deltaTime;

                int frame = _view.WalkFrame(w.Distance, moving, back);
                if (frame == w.LastFrame) continue;
                w.LastFrame = frame;
                _block.SetFloat(Frame, frame);
                w.Sprite.SetPropertyBlock(_block);
            }
        }
    }
}
