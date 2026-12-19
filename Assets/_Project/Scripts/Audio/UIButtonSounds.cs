using SonKandil.Core.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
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
            {
                if (b.GetComponent<ButtonSoundHook>() != null) continue;
                var hook = b.gameObject.AddComponent<ButtonSoundHook>();
                hook.Init(this);
                b.onClick.AddListener(PlayClick);
            }
        }

        internal void PlayHover() => channel.Play(hoverCue, Vector3.zero);
        private void PlayClick() => channel.Play(clickCue, Vector3.zero);
    }
}
