using System.Collections;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Input;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;

namespace SonKandil.Player.Cinematics
{
    /// <summary>
    /// The opening shot: when a run starts from the main menu, a Cinemachine camera glides along a
    /// path of waypoints (over the steppe at sunset, past the walls, down into the courtyard) while
    /// caption lines fade in and out, then the title card. When it ends the camera is switched off
    /// and the Cinemachine brain blends into the player's own view. Esc skips. While it plays the
    /// "cutscene" channel is true, so gameplay input stays off.
    /// </summary>
    public sealed class IntroCinematic : MonoBehaviour
    {
        [SerializeField] private GameStateEventChannel stateChannel;
        [Tooltip("Raised true while the shot plays and false when it ends (the input bridge listens).")]
        [SerializeField] private BoolEventChannel cutsceneChannel;
        [SerializeField] private InputReader input;

        [Header("Camera")]
        [Tooltip("A Cinemachine camera with a higher priority than the player's; active only during the shot.")]
        [SerializeField] private CinemachineCamera shotCamera;
        [Tooltip("Waypoints in order. Position is followed on a smooth curve, rotation is blended between them.")]
        [SerializeField] private Transform[] path;
        [SerializeField, Min(1f)] private float duration = 22f;
        [Tooltip("Progress along the path over normalised time (slow start, slow arrival).")]
        [SerializeField] private AnimationCurve progress = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Seconds the brain takes to blend into the player's view (match the brain's default blend).")]
        [SerializeField, Min(0f)] private float handOverSeconds = 1.6f;

        [Header("Captions")]
        [SerializeField] private CanvasGroup captionGroup;
        [SerializeField] private TMP_Text captionText;
        [SerializeField, TextArea(1, 3)] private string[] lines =
        {
            "İpek Yolu'nda kervanlar artık yalnız yürümez.",
            "Gün batınca bozkır, karanlıktan gelenlerindir.",
            "Ayakta kalan son kervansarayda bir kandil yanar.",
        };
        [SerializeField, Min(0.1f)] private float lineSeconds = 4.2f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.8f;
        [Tooltip("Seconds into the shot before the first line.")]
        [SerializeField, Min(0f)] private float firstLineDelay = 1.5f;

        [Header("Title card")]
        [SerializeField] private CanvasGroup titleGroup;
        [Tooltip("How long before the end of the shot the title card fades in.")]
        [SerializeField, Min(0f)] private float titleLead = 5f;
        [SerializeField] private GameObject skipHint;

        private Coroutine _shot;
        private bool _skip;

        public bool Playing => _shot != null;

        private void Awake()
        {
            if (shotCamera != null) shotCamera.gameObject.SetActive(false);
            SetAlpha(captionGroup, 0f);
            SetAlpha(titleGroup, 0f);
            if (skipHint != null) skipHint.SetActive(false);
        }

        private void OnEnable()
        {
            stateChannel.Raised += OnState;
            input.PausePressed += OnSkip;
        }

        private void OnDisable()
        {
            stateChannel.Raised -= OnState;
            input.PausePressed -= OnSkip;
            if (_shot != null) Finish();
        }

        private void OnState(GameStateChange change)
        {
            // Only a run started from the main menu opens with the shot (not a quick restart).
            if (change.Paused || change.Previous != GameState.MainMenu || change.Current != GameState.Prep) return;
            if (_shot == null && CanPlay()) _shot = StartCoroutine(Play());
        }

        private bool CanPlay()
        {
            if (shotCamera == null || path == null || path.Length < 2) return false;
            foreach (Transform waypoint in path)
                if (waypoint == null) return false;
            return true;
        }

        private void OnSkip()
        {
            if (_shot != null) _skip = true;
        }

        private IEnumerator Play()
        {
            _skip = false;
            CutsceneState.SetPlaying(cutsceneChannel, true);
            shotCamera.gameObject.SetActive(true);
            if (skipHint != null) skipHint.SetActive(true);

            float t = 0f;
            while (t < duration && !_skip)
            {
                if (!CanPlay())
                {
                    Finish();
                    yield break;
                }
                t += Time.deltaTime;
                Place(progress.Evaluate(Mathf.Clamp01(t / duration)));
                UpdateCaptions(t);
                yield return null;
            }

            // Hand over: fade the words, switch the shot off, let the brain blend into the player's eyes.
            SetAlpha(captionGroup, 0f);
            if (skipHint != null) skipHint.SetActive(false);
            if (shotCamera != null) shotCamera.gameObject.SetActive(false);
            float fade = 0f;
            float startTitle = titleGroup != null ? titleGroup.alpha : 0f;
            while (fade < handOverSeconds)
            {
                fade += Time.deltaTime;
                SetAlpha(titleGroup, Mathf.Lerp(startTitle, 0f, fade / handOverSeconds));
                yield return null;
            }
            Finish();
        }

        private void Finish()
        {
            if (shotCamera != null) shotCamera.gameObject.SetActive(false);
            SetAlpha(captionGroup, 0f);
            SetAlpha(titleGroup, 0f);
            if (skipHint != null) skipHint.SetActive(false);
            if (_shot != null) StopCoroutine(_shot);
            _shot = null;
            CutsceneState.SetPlaying(cutsceneChannel, false);
        }

        private void UpdateCaptions(float t)
        {
            float local = t - firstLineDelay;
            int index = local < 0f ? -1 : Mathf.FloorToInt(local / lineSeconds);
            if (index >= 0 && index < lines.Length)
            {
                if (captionText != null && captionText.text != lines[index]) captionText.text = lines[index];
                float within = local - index * lineSeconds;
                float a = Mathf.Min(1f, within / fadeSeconds, (lineSeconds - within) / fadeSeconds);
                SetAlpha(captionGroup, Mathf.Clamp01(a));
            }
            else SetAlpha(captionGroup, 0f);

            float titleIn = (t - (duration - titleLead)) / fadeSeconds;
            SetAlpha(titleGroup, Mathf.Clamp01(titleIn));
        }

        /// <summary>Put the shot camera at normalised position u (0..1) along the waypoints.</summary>
        private void Place(float u)
        {
            int segments = path.Length - 1;
            float f = Mathf.Clamp01(u) * segments;
            int i = Mathf.Min(Mathf.FloorToInt(f), segments - 1);
            float s = f - i;

            Vector3 p0 = path[Mathf.Max(i - 1, 0)].position;
            Vector3 p1 = path[i].position;
            Vector3 p2 = path[i + 1].position;
            Vector3 p3 = path[Mathf.Min(i + 2, segments)].position;
            Transform cam = shotCamera.transform;
            cam.SetPositionAndRotation(
                CatmullRom(p0, p1, p2, p3, s),
                Quaternion.Slerp(path[i].rotation, path[i + 1].rotation, Mathf.SmoothStep(0f, 1f, s)));
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        private static void SetAlpha(CanvasGroup group, float a)
        {
            if (group != null) group.alpha = a;
        }

        private void OnDrawGizmos()
        {
            if (path == null || path.Length < 2) return;
            Gizmos.color = new Color(1f, 0.75f, 0.3f);
            for (int i = 0; i < path.Length - 1; i++)
                if (path[i] != null && path[i + 1] != null) Gizmos.DrawLine(path[i].position, path[i + 1].position);
        }
    }
}
