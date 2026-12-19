using SonKandil.Core.Audio;
using SonKandil.Economy;
using UnityEngine;

namespace SonKandil.Audio
{
    /// <summary>Coins clink when gold comes in and spill when it is spent (shop, gate repair).</summary>
    public sealed class WalletAudio : MonoBehaviour
    {
        [SerializeField] private GoldWallet wallet;
        [SerializeField] private SoundEventChannel channel;
        [SerializeField] private SoundCue gainCue;
        [SerializeField] private SoundCue spendCue;
        [SerializeField] private Transform listener;

        private int _last;

        private void OnEnable()
        {
            if (wallet == null) return;
            _last = wallet.Gold;
            wallet.Changed += OnChanged;
        }

        private void OnDisable() { if (wallet != null) wallet.Changed -= OnChanged; }

        private void OnChanged(int gold)
        {
            int delta = gold - _last;
            _last = gold;
            if (delta == 0) return;
            Vector3 at = listener != null ? listener.position : Vector3.zero;
            channel.Play(delta > 0 ? gainCue : spendCue, at);
        }
    }
}
