using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Audio
{
    /// <summary>
    /// Put on a pooled effect prefab (impact, blast, gate hit...): every time the pool hands the
    /// effect out, its sound plays at the same spot. Sound and visuals stay one prefab, and the
    /// code that spawns the effect needs no audio knowledge at all.
    /// </summary>
    public sealed class EffectSound : MonoBehaviour
    {
        [SerializeField] private SoundEventChannel channel;
        [SerializeField] private SoundCue cue;
        [SerializeField, Range(0f, 2f)] private float volumeScale = 1f;

        private void OnEnable()
        {
            if (channel != null) channel.Play(cue, transform.position, volumeScale);
        }
    }
}
