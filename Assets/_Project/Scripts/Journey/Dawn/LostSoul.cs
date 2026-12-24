using System.Collections;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// A traveller who lost the way when the sun was stolen, and with it their own shape. Stands where the dark
    /// caught them, as the creature it made of them. The light of the lamp burns the shadow off, and what was
    /// inside goes with the watchman.
    /// </summary>
    public sealed class LostSoul : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private LivingLand land;
        [SerializeField] private SunLamp sun;
        [SerializeField] private SoulFlock flock;
        [SerializeField] private Renderer drawing;
        [SerializeField] private ParticleSystem flakes;
        [SerializeField] private SoundCue burnCue;
        [SerializeField, Min(1)] private float reach = 8.5f;
        [SerializeField, Min(.1f)] private float burnSeconds = 1.7f;
        [SerializeField] private float heart = 1.1f;
        [SerializeField] private LayerMask walls = 1 << 6;

        private static readonly int FrameId = Shader.PropertyToID("_Frame"), FlashId = Shader.PropertyToID("_Flash"), DissolveId = Shader.PropertyToID("_Dissolve"),
            EyeId = Shader.PropertyToID("_EyeBoost"), FlipId = Shader.PropertyToID("_Flip");
        private MaterialPropertyBlock _block;
        private float _nextLook;

        public bool IsFree { get; private set; }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            Draw(0f, 0f, 1f);
        }

        private void Draw(float flash, float gone, float eyes)
        {
            drawing.GetPropertyBlock(_block);
            _block.SetFloat(FrameId, 0f);
            _block.SetFloat(FlashId, flash);
            _block.SetFloat(DissolveId, gone);
            _block.SetFloat(EyeId, eyes);
            _block.SetFloat(FlipId, transform.right.x > 0f ? 0f : 1f);
            drawing.SetPropertyBlock(_block);
        }

        private void Update()
        {
            if (IsFree || Time.time < _nextLook) return;
            Vector3 me = transform.position + Vector3.up * heart;
            float d = Vector3.Distance(me, context.PlayerChest);
            _nextLook = Time.time + (d > 30f ? .3f : .08f);
            bool lamp = sun.IsLit && d < reach && !Physics.Linecast(context.PlayerChest, me, walls, QueryTriggerInteraction.Ignore);
            if (lamp || !sun.IsLit && land.At(transform.position) > .5f) StartCoroutine(Remember(me));
        }

        private IEnumerator Remember(Vector3 me)
        {
            IsFree = true;
            context.Play(burnCue, me, .7f);
            if (flakes != null) flakes.Play();
            bool joined = false;
            for (float t = 0f; t < burnSeconds; t += Time.deltaTime)
            {
                float k = t / burnSeconds;
                Draw(Mathf.Clamp01(k * 5f) * .55f, Mathf.InverseLerp(.12f, 1f, k), 1f - k);
                if (!joined && k > .4f)
                {
                    joined = true;
                    flock.Join(me);
                }
                yield return null;
            }
            drawing.enabled = false;
            if (flakes != null) flakes.Stop();
        }
    }
}
