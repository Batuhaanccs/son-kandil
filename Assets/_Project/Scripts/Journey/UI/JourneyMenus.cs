using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>Chapter card, pause, death and end-of-chapter pages.</summary>
    public sealed class JourneyMenus : MonoBehaviour
    {
        [SerializeField] private JourneyDirector director;
        [SerializeField] private CanvasGroup hud, card, pausePage, deathPage, reportPage, epiloguePage, curtain;
        [SerializeField] private TMP_Text cardNumeral, cardTitle, cardEpigraph, reportTitle, reportText, continueLabel, epilogueText;
        [SerializeField] private RawImage cardPainting, epiloguePainting;
        [Tooltip("How far the paintings drift closer while they are shown.")]
        [SerializeField, Range(0, .3f)] private float drift = .08f;
        [SerializeField] private Button resume, leave, rise, leaveAfterDeath, next, end;

        private void OnEnable()
        {
            director.PhaseChanged += OnPhase;
            resume.onClick.AddListener(director.TogglePause);
            leave.onClick.AddListener(director.LeaveToMenu);
            rise.onClick.AddListener(director.Rise);
            leaveAfterDeath.onClick.AddListener(director.LeaveToMenu);
            next.onClick.AddListener(director.Continue);
            end.onClick.AddListener(director.LeaveToMenu);
        }

        private void OnDisable()
        {
            director.PhaseChanged -= OnPhase;
            resume.onClick.RemoveListener(director.TogglePause);
            leave.onClick.RemoveListener(director.LeaveToMenu);
            rise.onClick.RemoveListener(director.Rise);
            leaveAfterDeath.onClick.RemoveListener(director.LeaveToMenu);
            next.onClick.RemoveListener(director.Continue);
            end.onClick.RemoveListener(director.LeaveToMenu);
        }

        private void Awake()
        {
            foreach (CanvasGroup g in new[] { card, pausePage, deathPage, reportPage, epiloguePage }) Show(g, false);
            curtain.alpha = 1f;
        }

        private void OnPhase(JourneyPhase phase)
        {
            Show(pausePage, phase == JourneyPhase.Paused);
            Show(deathPage, phase == JourneyPhase.Fallen);
            Show(reportPage, phase == JourneyPhase.Finished);
            hud.alpha = phase is JourneyPhase.Playing ? 1f : phase is JourneyPhase.Opening or JourneyPhase.Epilogue ? 0f : .25f;
            if (phase == JourneyPhase.Opening) StartCoroutine(Opening());
            if (phase == JourneyPhase.Finished) FillReport();
            if (phase == JourneyPhase.Playing) curtain.alpha = 0f;
            if (phase == JourneyPhase.Epilogue) StartCoroutine(Epilogue());
        }

        private static void Show(CanvasGroup g, bool on)
        {
            g.alpha = on ? 1f : 0f;
            g.interactable = g.blocksRaycasts = on;
        }

        private IEnumerator Opening()
        {
            cardNumeral.text = director.Numeral;
            cardTitle.text = director.Title;
            cardEpigraph.text = director.Epigraph;
            card.alpha = 1f;
            cardPainting.texture = director.Painting;
            cardPainting.enabled = director.Painting != null;
            const float reveal = 1.4f, leave = .9f;
            float total = director.OpeningSeconds;
            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                curtain.alpha = 1f - Mathf.Clamp01(t / reveal);
                card.alpha = Mathf.Clamp01((total - t) / leave);
                Drift(cardPainting, t / total);
                yield return null;
            }
            curtain.alpha = card.alpha = 0f;
        }

        private IEnumerator Epilogue()
        {
            epilogueText.text = director.Closing;
            epiloguePainting.texture = director.ClosingPainting;
            epiloguePainting.enabled = director.ClosingPainting != null;
            Show(epiloguePage, true);
            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                curtain.alpha = 1f - Mathf.Clamp01(t / 2.5f);
                epilogueText.alpha = Mathf.Clamp01((t - 1.5f) / 2f);
                Drift(epiloguePainting, Mathf.Min(1f, t / 24f));
                yield return null;
            }
        }

        private void Drift(RawImage picture, float k) => picture.rectTransform.localScale = Vector3.one * (1f + drift * Mathf.Clamp01(k));

        private void FillReport()
        {
            ChapterReport r = director.Report;
            reportTitle.text = director.Title;
            int m = Mathf.FloorToInt(r.Seconds / 60f), s = Mathf.FloorToInt(r.Seconds % 60f);
            reportText.text = $"Düşen yaratık   <color=#FFC46B>{r.Kills} / {r.TotalKills}</color>\n" +
                              $"Gizli yer   <color=#FFC46B>{r.Secrets} / {r.TotalSecrets}</color>\n" +
                              $"Sönen can   <color=#FFC46B>{r.Deaths}</color>\n" +
                              $"Süre   <color=#FFC46B>{m}:{s:00}</color>";
            continueLabel.text = director.HasNext || !string.IsNullOrEmpty(director.Closing) ? "Yola devam" : "Kervansaraya dön";
        }
    }
}
