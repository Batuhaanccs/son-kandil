using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>
    /// Tells a stretch of the tale in painted pages: the picture drifts, the words are written out, and each
    /// page burns away to show the next. A click finishes the sentence, another turns the page, Esc skips all.
    /// </summary>
    public sealed class TalePage : MonoBehaviour
    {
        [SerializeField] private JourneyDirector director;
        [SerializeField] private Input.InputReader input;
        [SerializeField] private CanvasGroup page;
        [Tooltip("The page being read, and the one waiting under it.")]
        [SerializeField] private RawImage front, back;
        [SerializeField] private TMP_Text words;
        [SerializeField] private CanvasGroup hint;
        [SerializeField] private Button turn;
        [SerializeField] private AudioSource burnSound;

        [Header("Pace")]
        [SerializeField, Min(1)] private float lettersPerSecond = 30f;
        [SerializeField, Min(0)] private float burnSeconds = 1.15f;
        [Tooltip("A page turns by itself after this long, plus a little for every letter.")]
        [SerializeField, Min(0)] private float restSeconds = 2.6f;
        [SerializeField, Min(0)] private float restPerLetter = .035f;
        [SerializeField, Range(0, .4f)] private float drift = .12f;

        private static readonly int BurnId = Shader.PropertyToID("_Burn"), ClockId = Shader.PropertyToID("_Clock");
        private Material _front, _back;
        private bool _turn, _skip;
        private Coroutine _telling;

        private void Awake()
        {
            front.material = _front = new Material(front.material);
            back.material = _back = new Material(back.material);
            Show(false);
        }

        private void OnDestroy()
        {
            Destroy(_front);
            Destroy(_back);
        }

        private void OnEnable()
        {
            director.PhaseChanged += OnPhase;
            input.PausePressed += Skip;
            turn.onClick.AddListener(Turn);
        }

        private void OnDisable()
        {
            director.PhaseChanged -= OnPhase;
            input.PausePressed -= Skip;
            turn.onClick.RemoveListener(Turn);
        }

        private void Turn() => _turn = true;
        private void Skip() => _skip = director.Phase == JourneyPhase.Tale;

        private void Show(bool on)
        {
            page.alpha = on ? 1f : 0f;
            page.interactable = page.blocksRaycasts = on;
        }

        private void OnPhase(JourneyPhase phase)
        {
            if (_telling != null) { StopCoroutine(_telling); _telling = null; }
            Show(phase == JourneyPhase.Tale);
            if (phase != JourneyPhase.Tale) return;
            turn.Select();
            _telling = StartCoroutine(Tell(director.Telling));
        }

        private IEnumerator Tell(TalePanel[] panels)
        {
            _turn = _skip = false;
            words.maxVisibleCharacters = 0;
            hint.alpha = 0f;
            front.enabled = false;
            Lay(back, _back, panels[0].picture);
            back.color = Color.black;
            for (float t = 0f; t < 1f && !_skip; t += Time.unscaledDeltaTime / burnSeconds)
            {
                Live(back, 0f);
                back.color = Color.Lerp(Color.black, Color.white, t);
                yield return null;
            }
            back.color = Color.white;

            for (int i = 0; i < panels.Length && !_skip; i++)
            {
                Lay(front, _front, panels[i].picture);
                front.enabled = true;
                bool last = i == panels.Length - 1;
                back.enabled = !last;
                if (!last) Lay(back, _back, panels[i + 1].picture);

                words.text = panels[i].words;
                words.maxVisibleCharacters = 0;
                words.alpha = 1f;
                words.ForceMeshUpdate();
                int letters = words.textInfo.characterCount;
                float written = 0f, rest = restSeconds + letters * restPerLetter, shown = 0f;
                float whole = letters / lettersPerSecond + rest + burnSeconds;
                _turn = false;
                while (rest > 0f && !_skip)
                {
                    float dt = Time.unscaledDeltaTime;
                    shown += dt;
                    written += dt * lettersPerSecond;
                    if (_turn && written < letters) { written = letters; _turn = false; }
                    words.maxVisibleCharacters = Mathf.FloorToInt(written);
                    if (written >= letters) rest = _turn ? 0f : rest - dt;
                    hint.alpha = Mathf.MoveTowards(hint.alpha, shown > 1.5f ? .55f : 0f, dt);
                    Live(front, shown / whole);
                    yield return null;
                }
                if (_skip) break;

                burnSound.Play();
                for (float t = 0f; t < 1f && !_skip; t += Time.unscaledDeltaTime / burnSeconds)
                {
                    shown += Time.unscaledDeltaTime;
                    _front.SetFloat(BurnId, t);
                    words.alpha = 1f - Mathf.Clamp01(t * 2.5f);
                    Live(front, shown / whole);
                    if (!last) Live(back, 0f);
                    yield return null;
                }
            }
            _telling = null;
            director.TaleTold();
        }

        private static void Lay(RawImage image, Material material, Texture picture)
        {
            image.texture = picture;
            image.enabled = true;
            material.SetFloat(BurnId, 0f);
        }

        /// <summary>Lets the picture drift closer and its lamps flicker, though the game's own clock stands still.</summary>
        private void Live(RawImage image, float k)
        {
            image.rectTransform.localScale = Vector3.one * (1f + drift * k);
            _front.SetFloat(ClockId, Time.unscaledTime);
            _back.SetFloat(ClockId, Time.unscaledTime);
        }
    }
}
