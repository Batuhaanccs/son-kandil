using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A dry spring. Water comes back once the land around it lives.</summary>
    public sealed class Spring : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private LivingLand land;
        [SerializeField] private Transform water;
        [SerializeField] private AudioSource murmur;
        [SerializeField] private SoundCue riseCue;
        [SerializeField, Min(0)] private float depth = .75f;
        [SerializeField, Min(.1f)] private float seconds = 5f;
        [SerializeField, Range(0, 1)] private float loudness = .5f;

        private float _full;
        private bool _wakes;

        private void Awake() => Fill(0f);

        private void Fill(float k)
        {
            _full = k;
            water.gameObject.SetActive(k > 0f);
            water.localPosition = Vector3.down * (depth * (1f - Mathf.SmoothStep(0f, 1f, k)));
            if (murmur == null) return;
            murmur.volume = loudness * k;
            if (k > 0f && !murmur.isPlaying) murmur.Play();
        }

        private void Update()
        {
            if (!_wakes)
            {
                if (land.At(transform.position) < .45f) return;
                _wakes = true;
                context.Play(riseCue, transform.position);
            }
            if (_full < 1f && Time.deltaTime > 0f) Fill(Mathf.MoveTowards(_full, 1f, Time.deltaTime / seconds));
        }
    }
}
