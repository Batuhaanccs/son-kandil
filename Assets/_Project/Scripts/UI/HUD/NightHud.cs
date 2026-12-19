using SonKandil.Core.GameFlow;
using SonKandil.Waves;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>Top-of-screen night status: phase, time to dawn, enemies. Event-driven, never per frame.</summary>
    public sealed class NightHud : MonoBehaviour
    {
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private NightProgressEventChannel progressChannel;
        [SerializeField] private RunData run;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private Color urgentColor = new Color(1f, 0.55f, 0.35f);
        [SerializeField, Min(0)] private int urgentSeconds = 15;

        private void OnEnable()
        {
            stateChannel.Raised += OnState;
            progressChannel.Raised += OnProgress;
            if (stateChannel.HasValue) OnState(stateChannel.Last);
        }

        private void OnDisable()
        {
            stateChannel.Raised -= OnState;
            progressChannel.Raised -= OnProgress;
        }

        private void OnState(GameStateChange change)
        {
            bool show = change.Current is GameState.Prep or GameState.Night;
            root.SetActive(show);
            if (!show) return;
            int count = run != null ? run.nights.Length : 0;
            string nightName = run != null && change.NightIndex < count ? run.nights[change.NightIndex].displayName : "";
            if (change.Current == GameState.Prep)
            {
                titleText.text = $"Gündüz · {change.NightIndex + 1}/{count}";
                detailText.text = $"Sırada: {nightName}. Hazır olunca kandili yak.";
                detailText.color = Color.white;
            }
            else titleText.text = $"{nightName} · {change.NightIndex + 1}/{count}";
        }

        private void OnProgress(NightProgress p)
        {
            int m = p.SecondsLeft / 60, s = p.SecondsLeft % 60;
            string coming = p.StillToCome > 0 ? $"   ·   Yolda: {p.StillToCome}" : "";
            string snuffed = p.KandilSnuffed ? "\n<color=#ff6655>KANDİL SÖNDÜ: sürü azdı, ganimet yarıya düştü. Kandili yeniden yak!</color>" : "";
            detailText.text = $"Şafağa {m}:{s:00}   ·   Düşman: {p.Alive}{coming}   ·   Ganimet: +{p.GoldEarned}{snuffed}";
            detailText.color = p.SecondsLeft <= urgentSeconds ? urgentColor : Color.white;
        }
    }
}
