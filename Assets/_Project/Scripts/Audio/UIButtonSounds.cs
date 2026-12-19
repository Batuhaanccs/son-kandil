using SonKandil.Core.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.Audio
{
    /// <summary>
    /// Adds hover and click sounds to every Button under this object (menus, shop rows), including
    /// buttons created later at runtime when <see cref="Refresh"/> is called.
    /// </summary>
    public sealed class UIButtonSounds : MonoBehaviour
    {
        [SerializeField] private SoundEventChannel channel;
        [SerializeField] private SoundCue hoverCue;
        [SerializeField] private SoundCue clickCue;

        private void Start() => Refresh();

        public void Refresh()
        {
            foreach (var b in GetComponentsInChildren<Button>(true))
                if (b.GetComponent<ButtonSoundHook>() == null) b.gameObject.AddComponent<ButtonSoundHook>();
        }

        internal void PlayHover() => channel.Play(hoverCue, Vector3.zero);
        internal void PlayClick() => channel.Play(clickCue, Vector3.zero);
    }
}
