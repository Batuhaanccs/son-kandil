using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A place where stolen lights are kept (a cage, the iron poplar): they fly up when the sun comes near.</summary>
    public sealed class SoulRelease : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private SunLamp sun;
        [SerializeField] private ParticleSystem lights;
        [SerializeField] private SoundCue cue;
        [SerializeField, Min(0)] private float reach = 18f;

        private bool _free;

        private void Update()
        {
            if (_free || !sun.IsLit || (context.Player.position - transform.position).sqrMagnitude > reach * reach) return;
            _free = true;
            lights.Play();
            context.Play(cue, transform.position);
        }
    }
}
