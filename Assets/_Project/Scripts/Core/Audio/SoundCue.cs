using UnityEngine;
using UnityEngine.Audio;

namespace SonKandil.Core.Audio
{
    /// <summary>
    /// One sound "event" as data: a set of variant clips with randomised volume and pitch, how it
    /// behaves in 3D space and which mixer group it goes through. Systems only say "play this cue
    /// here"; how it sounds is tuned in the asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Audio/Sound Cue", fileName = "SFX_")]
    public sealed class SoundCue : ScriptableObject
    {
        [Tooltip("Variants. One is picked at random each time, never the same one twice in a row.")]
        public AudioClip[] clips;
        public AudioMixerGroup output;

        [Header("Variation")]
        public Vector2 volume = new Vector2(0.9f, 1f);
        public Vector2 pitch = new Vector2(0.95f, 1.05f);

        [Header("Space")]
        [Tooltip("0 = flat 2D (UI, the player's own gun), 1 = fully positioned in the world.")]
        [Range(0f, 1f)] public float spatialBlend = 1f;
        [Min(0.1f)] public float minDistance = 2f;
        [Min(1f)] public float maxDistance = 40f;

        [Header("Limits")]
        [Tooltip("Ignore requests that come sooner than this after the last one (stops a horde from machine-gunning the same sound).")]
        [Min(0f)] public float minInterval;
        [Tooltip("Lower plays over higher when every voice is busy (Unity priority: 0 = most important).")]
        [Range(0, 256)] public int priority = 128;
        [Tooltip("Keeps playing while the game is paused (AudioListener.pause), e.g. menu clicks.")]
        public bool ignorePause;

        private int _last = -1;

        public AudioClip PickClip()
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];
            int i;
            if (_last < 0 || _last >= clips.Length) i = Random.Range(0, clips.Length);
            else { i = Random.Range(0, clips.Length - 1); if (i >= _last) i++; }
            _last = i;
            return clips[i];
        }
    }
}
