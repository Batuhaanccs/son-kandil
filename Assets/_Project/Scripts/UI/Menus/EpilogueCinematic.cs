using System;
using System.Collections;
using System.Collections.Generic;
using SonKandil.AI.Agents.Traveler;
using SonKandil.Core.Events;
using SonKandil.Economy.Vendors;
using SonKandil.Input;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>
    /// The closing shot after the fifth dawn. Reads who was rescued from the ledger, picks an
    /// ending tier by the share of named travelers saved, then glides over the courtyard while the
    /// tier's lines play and stops at every named traveler's stall: open and lit if they made it,
    /// covered if the steppe kept them. After the tier's title a painted page tells of the sixth morning,
    /// which leads into the journey, then hands back to the win panel.
    /// Esc skips. While it plays the cutscene channel is true, so the HUD and input stay off.
    /// </summary>
    public sealed class EpilogueCinematic : MonoBehaviour
    {
        [Serializable]
        public sealed class Stop
        {
            public TravelerProfile profile;
            public bool resident;
            public Transform stall;
            public GameObject open, covered;
        }

        public EndingData data;
        public RescueLedger ledger;
        public Stop[] stops;
        public InputReader input;
        public BoolEventChannel cutsceneChannel;
        public CinemachineCamera shotCamera;
        public Transform start, end;
        public CanvasGroup captionGroup, titleGroup;
        public TMP_Text caption, title, subtitle;
        public GameObject skipHint;
        [Header("The sixth morning")]
        [Tooltip("Painted page behind the last lines. Optional.")]
        public CanvasGroup omenPage;
        [TextArea] public string[] omenLines;
        [Min(.1f)] public float omenFadeSeconds = 1.4f;
        [Header("Timing")]
        [Min(1)] public float lineSeconds = 5.6f;
        [Min(1)] public float titleSeconds = 4f;
        [Min(.01f)] public float fadeSeconds = .65f;
        public Vector3 stallOffset = new(.65f, 1.65f, 4.2f);
        public float targetHeight = 1.25f;
        [Range(0,.5f)] public float pushIn = .15f;

        private readonly Dictionary<GameObject, bool> _original = new();
        private Action<EndingData.Tier> _done;
        private EndingData.Tier _tier;
        private bool _skip;

        public bool TryPlay(Action<EndingData.Tier> done)
        {
            if (_done != null) return true;
            if (!isActiveAndEnabled || !data || !ledger || !input || !cutsceneChannel ||
                !shotCamera || !start || !end || !captionGroup || !titleGroup ||
                !caption || !title || !subtitle || stops == null || stops.Length == 0) return false;
            _done = done;
            _skip = false;
            _tier = null;
            input.PausePressed += Skip;
            CutsceneState.SetPlaying(cutsceneChannel, true);
            StartCoroutine(Play());
            return true;
        }

        private void Skip() => _skip = true;
        private void OnDisable() => Finish();
        public void Cancel() => Finish(false);

        private void Finish(bool notify = true)
        {
            if (_done == null) return;
            var callback = _done;
            _done = null;
            StopAllCoroutines();
            if (input) input.PausePressed -= Skip;
            if (shotCamera) shotCamera.gameObject.SetActive(false);
            if (captionGroup) captionGroup.alpha = 0;
            if (titleGroup) titleGroup.alpha = 0;
            if (omenPage) omenPage.alpha = 0;
            if (skipHint) skipHint.SetActive(false);
            foreach (var pair in _original)
                if (pair.Key) pair.Key.SetActive(pair.Value);
            _original.Clear();
            CutsceneState.SetPlaying(cutsceneChannel, false);
            if (notify) callback(_tier);
        }

        private void Reveal(GameObject obj, bool visible)
        {
            if (!obj) return;
            _original[obj] = obj.activeSelf;
            obj.SetActive(visible);
        }

        private bool Safe(Stop stop) => ledger.Has(stop.profile) ||
            (stop.resident && !ledger.IsLostForGood(stop.profile));

        private IEnumerator Play()
        {
            // CaravanDirector settles the last arrivals in the same Win broadcast.
            yield return null;
            int total = 0, saved = 0;
            foreach (var stop in stops)
            {
                if (stop == null || !stop.profile || stop.profile.anonymous) continue;
                if (!stop.resident)
                {
                    total++;
                    if (Safe(stop)) saved++;
                }
                // Vendors normally hide both displays outside trading hours.
                Reveal(stop.open, Safe(stop));
                Reveal(stop.covered, !Safe(stop));
            }
            _tier = data.Select(saved, total);
            if (_skip || _tier == null) { Finish(); yield break; }

            var lines = new List<string>();
            if (_tier.lines != null)
                foreach (var line in _tier.lines)
                    if (!string.IsNullOrWhiteSpace(line)) lines.Add(line);
            int others = ledger.TravelersRescued - ledger.ProfileCount;
            if (others > 0 && !string.IsNullOrWhiteSpace(data.anonymousLine))
                lines.Add(data.anonymousLine.Replace("{n}", others.ToString()));

            var cam = shotCamera.transform;
            cam.SetPositionAndRotation(start.position, start.rotation);
            shotCamera.gameObject.SetActive(true);
            if (skipHint) skipHint.SetActive(true);
            for (int i = 0; i < lines.Count && !_skip; i++)
            {
                caption.text = lines[i];
                yield return Shot(captionGroup, lineSeconds, u =>
                {
                    float t = Mathf.SmoothStep(0, 1, (i + u) / lines.Count);
                    cam.SetPositionAndRotation(Vector3.Lerp(start.position, end.position, t),
                        Quaternion.Slerp(start.rotation, end.rotation, t));
                });
            }

            foreach (var stop in stops)
            {
                if (_skip) break;
                if (stop == null || !stop.profile || stop.profile.anonymous) continue;
                caption.text = Safe(stop) ? stop.profile.epilogueLine : stop.profile.lostEpilogueLine;
                if (string.IsNullOrWhiteSpace(caption.text)) continue;
                Transform anchor = stop.stall ? stop.stall : end;
                Vector3 target = anchor.position + Vector3.up * targetHeight;
                Vector3 from = anchor.position + anchor.rotation * stallOffset;
                yield return Shot(captionGroup, lineSeconds, u =>
                    cam.SetPositionAndRotation(Vector3.Lerp(from, target, pushIn * u),
                        Quaternion.LookRotation(target - from)));
            }
            if (!_skip)
            {
                cam.SetPositionAndRotation(end.position, end.rotation);
                title.text = _tier.title;
                subtitle.text = _tier.subtitle;
                yield return Shot(titleGroup, titleSeconds, null);
                yield return SixthMorning();
            }
            Finish();
        }

        /// <summary>The inn held, but the sun was taken: the painting stays up while its lines are read.</summary>
        private IEnumerator SixthMorning()
        {
            if (!omenPage || omenLines == null) yield break;
            for (float t = 0; t < omenFadeSeconds && !_skip; t += Time.unscaledDeltaTime)
            {
                omenPage.alpha = t / omenFadeSeconds;
                yield return null;
            }
            omenPage.alpha = 1;
            foreach (string line in omenLines)
            {
                if (_skip) yield break;
                caption.text = line;
                yield return Shot(captionGroup, lineSeconds, null);
            }
        }

        private IEnumerator Shot(CanvasGroup group, float duration, Action<float> place)
        {
            for (float t = 0; t < duration && !_skip; t += Time.unscaledDeltaTime)
            {
                place?.Invoke(t / duration);
                group.alpha = Mathf.Clamp01(Mathf.Min(t, duration - t) / fadeSeconds);
                yield return null;
            }
            group.alpha = 0;
        }
    }
}
