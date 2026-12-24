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
        [SerializeField] private TMP_Text cardNumeral, cardTitle, cardEpigraph, reportTitle, reportText, reportRank, continueLabel, epilogueText;
        [SerializeField] private RawImage cardPainting, epiloguePainting;
        [Tooltip("How far the paintings drift closer while they are shown.")]
        [SerializeField, Range(0, .3f)] private float drift = .08f;
        [Header("End of a chapter")]
        [SerializeField, Min(0)] private float rowSeconds = .32f;
        [SerializeField] private AudioSource rowSound, rankSound;
        [Tooltip("From the weakest to the best walk.")]
        [SerializeField] private string[] rankNames = { "Köz", "Kıvılcım", "Alev", "Güneş" };
        [SerializeField] private Color[] rankColors = { new(.62f, .36f, .3f), new(1f, .5f, .22f), new(1f, .72f, .3f), new(1f, .93f, .62f) };
        [Space]
        [SerializeField] private Button resume, leave, rise, leaveAfterDeath, next, end;

        private Coroutine _filling;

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
            hud.alpha = phase is JourneyPhase.Playing ? 1f : phase is JourneyPhase.Opening or JourneyPhase.Epilogue or JourneyPhase.Gift or JourneyPhase.Tale ? 0f : .25f;
            if (phase == JourneyPhase.Opening) StartCoroutine(Opening());
            if (_filling != null) { StopCoroutine(_filling); _filling = null; }
            if (phase == JourneyPhase.Finished) _filling = StartCoroutine(FillReport());
            if (phase is JourneyPhase.Playing or JourneyPhase.Gift) curtain.alpha = 0f;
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

        // The numbers are read out one after another; the road onward is open from the start.
        private IEnumerator FillReport()
        {
            ChapterReport r = director.Report;
            reportTitle.text = director.Title;
            string[] rows =
            {
                r.Lost > 0 ? Row("Kurtulan yolcu", $"{r.Freed} / {r.Lost}") : Row("Düşen yaratık", $"{r.Kills} / {r.TotalKills}"),
                Row("Gizli yer", $"{r.Secrets} / {r.TotalSecrets}"),
                Row("Sönen can", r.Deaths.ToString()),
                Row("Zorluk", r.Hardship),
                Row("Süre", Clock(r.Seconds) + (r.IsRecord ? "   <size=70%><color=#FF7A3A>en hızlısı</color></size>" : ""))
            };
            bool onward = director.HasNext || !string.IsNullOrEmpty(director.Closing);
            continueLabel.text = onward ? "Yola devam" : "Kervansaraya dön";
            reportText.text = string.Join("\n", rows);
            reportText.maxVisibleCharacters = 0;
            reportRank.text = rankNames[Mathf.Min(r.Rank, rankNames.Length - 1)];
            reportRank.color = rankColors[Mathf.Min(r.Rank, rankColors.Length - 1)];
            reportRank.alpha = 0f;
            reportText.ForceMeshUpdate();
            TMP_TextInfo info = reportText.textInfo;
            for (int line = 0; line < info.lineCount; line++)
            {
                yield return new WaitForSecondsRealtime(rowSeconds);
                TMP_LineInfo l = info.lineInfo[line];
                reportText.maxVisibleCharacters = l.firstCharacterIndex + l.characterCount;
                rowSound.Play();
            }
            yield return new WaitForSecondsRealtime(rowSeconds);
            reportText.maxVisibleCharacters = int.MaxValue;
            rankSound.Play();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 5f)
            {
                reportRank.alpha = t;
                reportRank.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, 1f - (1f - t) * (1f - t));
                yield return null;
            }
            reportRank.alpha = 1f;
            reportRank.rectTransform.localScale = Vector3.one;
        }

        private static string Row(string name, string value) => $"{name}<pos=52%><color=#FFC46B>{value}</color>";
        private static string Clock(float seconds) => $"{Mathf.FloorToInt(seconds / 60f)}:{Mathf.FloorToInt(seconds % 60f):00}";
    }
}
