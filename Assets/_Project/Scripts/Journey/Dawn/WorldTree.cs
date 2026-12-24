using System.Collections;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// Ulu Kayın, the birch that holds up the sky. Its whole shape is one mesh in which every vertex knows
    /// when it is born; <see cref="Grow"/> only moves that moment. The lamps on its branches light up one by one.
    /// </summary>
    public sealed class WorldTree : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private SoulFlock flock;
        [SerializeField] private Renderer[] parts = System.Array.Empty<Renderer>();
        [SerializeField] private Collider trunk;
        [Tooltip("Lamps on the branches, with the moment of growth at which each branch can carry one.")]
        [SerializeField] private GameObject[] lamps = System.Array.Empty<GameObject>();
        [SerializeField] private float[] births = System.Array.Empty<float>();
        [SerializeField] private Light heart;
        [SerializeField, Min(0)] private float heartPower = 60f;
        [SerializeField] private SoundCue lampCue;

        private static readonly int GrowthId = Shader.PropertyToID("_Growth"), GlowId = Shader.PropertyToID("_Glow");
        private MaterialPropertyBlock _block;
        private bool[] _promised;
        private float _glow;
        private int _lit, _guests;
        private bool _folded = true;

        public float Growth { get; private set; }
        public int LampCount => lamps.Length;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _promised = new bool[lamps.Length];
            foreach (GameObject lamp in lamps) lamp.SetActive(false);
            trunk.enabled = false;
            Grow(0f);
        }

        // Drawn folded into a point while the chapter opens: the graphics card has met it before it grows.
        private IEnumerator Start()
        {
            yield return new WaitForSeconds(1f);
            _folded = false;
            Draw();
        }

        private void OnEnable() => flock.CameHome += Light;
        private void OnDisable() => flock.CameHome -= Light;

        public void Grow(float k)
        {
            Growth = k;
            trunk.enabled = k > .15f;
            Draw();
        }

        private void Draw()
        {
            foreach (Renderer r in parts)
            {
                r.enabled = _folded || Growth > 0f;
                r.GetPropertyBlock(_block);
                _block.SetFloat(GrowthId, Growth);
                _block.SetFloat(GlowId, _glow);
                r.SetPropertyBlock(_block);
            }
            heart.enabled = _glow > 0f;
            heart.intensity = heartPower * _glow;
        }

        /// <summary>Calls the next soul to a branch that is ready for it. False when none is.</summary>
        public bool Invite()
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                if (_promised[i] || Growth < births[i] + .06f) continue;
                if (!flock.SendHome(i, lamps[i].transform.position + Vector3.down * .3f)) return false;
                return _promised[i] = true;
            }
            // More souls than lamps: the last ones share.
            if (Growth < 1f || lamps.Length == 0) return false;
            int shared = _guests % lamps.Length;
            if (!flock.SendHome(shared, lamps[shared].transform.position + Vector3.down * .3f)) return false;
            _guests++;
            return true;
        }

        private void Light(int lamp)
        {
            if (lamps[lamp].activeSelf) return;
            lamps[lamp].SetActive(true);
            _lit++;
            if (_lit % 3 == 1) context.Play(lampCue, lamps[lamp].transform.position, .5f);
        }

        private void Update()
        {
            float wish = lamps.Length > 0 ? Mathf.Clamp01(_lit / (lamps.Length * .7f)) : 0f;
            if (Mathf.Approximately(_glow, wish)) return;
            _glow = Mathf.MoveTowards(_glow, wish, Time.deltaTime * .35f);
            Draw();
        }
    }
}
