using System.Collections.Generic;
using SonKandil.AI.Agents.Traveler;
using SonKandil.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Tracks the gate, the last hit and a pool of upright traveler lanterns.</summary>
    public sealed class ThreatCompass : MonoBehaviour
    {
        [SerializeField] private Health player;
        [SerializeField] private Health gate;
        [SerializeField] private RectTransform bearing;
        [SerializeField] private RectTransform incoming;
        [SerializeField] private CanvasGroup warning;
        [HideInInspector, SerializeField] private Graphic gateNeedle; // Legacy binding. HealthBarView owns its tint.
        [SerializeField] private Color alarm = new Color32(255, 121, 95, 255);
        [SerializeField, Min(0.1f)] private float seconds = 1.25f;
        [SerializeField, Min(96f)] private float hitRadius = 120f;
        [SerializeField] private Vector2 wedgeSize = new(36, 18);

        [Header("Travelers")]
        [SerializeField] private Image lanternTemplate;
        [SerializeField] private Color lanternColor = new Color32(255, 196, 101, 255);
        [SerializeField] private Color paper = new Color32(255, 240, 207, 255);
        [SerializeField] private Color ink = new Color32(17, 15, 22, 255);
        [SerializeField] private Vector2 lanternSize = new(24, 36);
        [SerializeField, Min(1f)] private float lanternRadius = 168f;
        [HideInInspector, SerializeField] private float ringSpacing = 30f;
        [SerializeField, Range(0f, 180f)] private float clusterAngle = 15f;
        [SerializeField, Range(0f, 180f)] private float splitAngle = 20f;
        [SerializeField, Range(0f, 180f)] private float nameAngle = 20f;
        [SerializeField, Min(0.05f)] private float scanInterval = 0.2f;
        [SerializeField, Min(0f)] private float flashSeconds = 0.14f;
        [SerializeField] private Vector2 labelSize = new(240, 36);
        [SerializeField] private float labelOffset = 42f;
        [SerializeField] private float labelFontSize = 24f;

        private sealed class Marker
        {
            public RectTransform Root;
            public Image Frame;
            public TMP_Text Count;
            public TravelerBrain Target;
            public string Name;
            public int Group, PreviousGroup, Members, LastCount;
            public float Angle, FlashUntil;
            public Vector2 Sum;
        }

        private readonly List<Marker> _markers = new();
        private int _visible;
        private float _nextScan;
        private Vector3 _threat;
        private float _hitTime;
        private RectTransform _ring, _plate;
        private TMP_Text _label;
        private TMP_FontAsset _font;

        private static Image Tile(Transform parent, string title, Color tint, float x, float y, float w, float h)
        {
            var go = new GameObject(title, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = tint;
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return image;
        }

        private TMP_Text Caption(RectTransform parent)
        {
            var go = new GameObject("Caption", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = parent.gameObject.layer;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.rectTransform.SetParent(parent, false);
            text.rectTransform.sizeDelta = parent.sizeDelta;
            text.font = _font;
            text.fontSize = labelFontSize;
            text.enableAutoSizing = false;
            text.fontStyle = FontStyles.Normal;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.color = paper;
            return text;
        }

        private void Awake()
        {
            incoming.sizeDelta = new Vector2(480, 480);
            for (int i = 0; i < incoming.childCount; ++i)
                incoming.GetChild(i).gameObject.SetActive(false);
            // Stepped wedge with its point facing the source.
            for (int i = 0; i < 6; ++i)
                Tile(incoming, "Wedge", alarm, 0, hitRadius + (2.5f - i) * wedgeSize.y / 6,
                    wedgeSize.x * (i + 1) / 6, wedgeSize.y / 6);
            warning.blocksRaycasts = warning.interactable = false;
            if (lanternTemplate == null) return;
            lanternTemplate.gameObject.SetActive(false);
            _ring = (RectTransform)lanternTemplate.transform.parent;
            _ring.sizeDelta = incoming.sizeDelta;
            _font = lanternTemplate.GetComponentInChildren<TMP_Text>(true).font;
            _plate = Tile(_ring, "Name", ink, 0, 0, labelSize.x, labelSize.y).rectTransform;
            _label = Caption(_plate);
            _plate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            _nextScan = _hitTime = warning.alpha = 0f;
            player.Damaged += PlayerHit;
        }

        private void OnDisable()
        {
            HideAfter(0);
            if (_plate != null) _plate.gameObject.SetActive(false);
            if (player != null) player.Damaged -= PlayerHit;
            if (warning != null) warning.alpha = 0;
        }

        private void PlayerHit(DamageInfo hit)
        {
            _threat = Vector3.ProjectOnPlane(-hit.Direction, Vector3.up);
            if (_threat.sqrMagnitude < 0.001f && hit.Source != null)
                _threat = Vector3.ProjectOnPlane(hit.Source.transform.position - player.transform.position, Vector3.up);
            _hitTime = _threat.sqrMagnitude > 0.001f ? seconds : 0f;
        }

        private float Angle(Vector3 direction)
        {
            Vector3 local = player.transform.InverseTransformDirection(direction);
            return Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        }

        private void HideAfter(int count)
        {
            while (_visible > count)
            {
                Marker marker = _markers[--_visible];
                marker.Target = null;
                if (marker.Root != null) marker.Root.gameObject.SetActive(false);
            }
        }

        private Marker CreateMarker()
        {
            var body = Tile(_ring, "Lantern", ink, 0, 0, 24, 30).rectTransform;
            body.localScale = new Vector3(lanternSize.x / 24, lanternSize.y / 36, 1);
            Tile(body, "Handle", ink, 0, 15, 12, 6);
            Tile(body, "Foot", ink, 0, -15, 12, 6);
            Tile(body, "Cap", lanternColor, 0, 12, 12, 6);
            Tile(body, "Base", lanternColor, 0, -12, 12, 6);
            Image frame = Tile(body, "Frame", lanternColor, 0, 0, 18, 18);
            Tile(body, "Glass", paper, 0, 0, 12, 12);
            Tile(body, "Bar", ink, 0, 0, 3, 12);
            var count = Caption(Tile(body, "Count", ink, 0, 0, 54, 30).rectTransform);
            _plate.SetAsLastSibling();
            return new Marker { Root = body, Frame = frame, Count = count };
        }

        private static string ShortName(TravelerBrain traveler)
        {
            if (traveler.IsAnonymous) return null;
            string full = traveler.DisplayName;
            if (string.IsNullOrWhiteSpace(full)) return null;
            int space = full.IndexOf(' ');
            return space < 0 ? full : full.Substring(space + 1);
        }

        // Keep target identity when a traveler leaves the middle of the registry.
        private Marker Acquire(TravelerBrain traveler, int index)
        {
            int slot = index;
            while (slot < _visible && _markers[slot].Target != traveler) slot++;
            if (slot == _markers.Count) _markers.Add(CreateMarker());
            Marker marker = _markers[slot];
            _markers[slot] = _markers[index];
            _markers[index] = marker;
            if (slot >= _visible)
            {
                _visible++;
                marker.Target = traveler;
                marker.Name = ShortName(traveler);
                marker.Group = -1;
                marker.FlashUntil = Time.time + flashSeconds;
            }
            marker.PreviousGroup = marker.Group;
            marker.Group = index;
            marker.Members = 0;
            marker.Angle = Angle(traveler.transform.position - player.transform.position);
            return marker;
        }

        // Check every member to avoid chaining several nearby groups into a wide arc.
        private bool Fits(Marker candidate, int leader, int end)
        {
            for (int j = leader; j < end; ++j)
            {
                Marker member = _markers[j];
                if (member.Group != leader) continue;
                float gap = Mathf.Abs(Mathf.DeltaAngle(candidate.Angle, member.Angle));
                bool together = candidate.PreviousGroup >= 0 && candidate.PreviousGroup == member.PreviousGroup;
                if (together ? gap >= splitAngle : gap > clusterAngle) return false;
            }
            return true;
        }

        private void ScanTravelers()
        {
            int count = 0;
            var travelers = TravelerRegistry.All;
            for (int i = 0; i < travelers.Count; i++)
            {
                TravelerBrain traveler = travelers[i];
                if (traveler == null || !traveler.isActiveAndEnabled || traveler.IsInside ||
                    !(traveler.IsWaiting || traveler.IsFleeing || traveler.IsCarried)) continue;
                Marker marker = Acquire(traveler, count);
                for (int j = 0; j < count; ++j)
                {
                    if (_markers[j].Group != j || !Fits(marker, j, count)) continue;
                    marker.Group = j;
                    break;
                }
                Marker leader = _markers[marker.Group];
                leader.Members++;
                leader.FlashUntil = Mathf.Max(leader.FlashUntil, marker.FlashUntil);
                count++;
            }
            HideAfter(count);
            for (int i = 0; i < count; ++i)
            {
                Marker marker = _markers[i];
                bool leader = marker.Group == i;
                if (marker.Root.gameObject.activeSelf != leader) marker.Root.gameObject.SetActive(leader);
                if (!leader || marker.LastCount == marker.Members) continue;
                marker.LastCount = marker.Members;
                marker.Count.transform.parent.gameObject.SetActive(marker.Members > 1);
                if (marker.Members > 1) marker.Count.SetText("×{0}", marker.Members);
            }
        }

        private void UpdateLanterns()
        {
            if (_ring == null) return;
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + scanInterval;
                ScanTravelers();
            }

            Marker named = null;
            float closest = nameAngle;
            for (int i = 0; i < _visible; ++i)
            {
                Marker marker = _markers[i];
                if (marker.Group == i) marker.Sum = Vector2.zero;
                if (marker.Target == null || !marker.Target.isActiveAndEnabled)
                {
                    _nextScan = 0f;
                    continue;
                }
                float angle = Angle(marker.Target.transform.position - player.transform.position);
                float radians = angle * Mathf.Deg2Rad;
                _markers[marker.Group].Sum += new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
                if (marker.Name == null || Mathf.Abs(angle) > closest) continue;
                closest = Mathf.Abs(angle);
                named = marker;
            }
            for (int i = 0; i < _visible; ++i)
            {
                Marker marker = _markers[i];
                if (marker.Group != i) continue;
                Vector2 direction = marker.Sum.normalized;
                if (direction == Vector2.zero)
                {
                    marker.Root.gameObject.SetActive(false);
                    continue;
                }
                marker.Root.anchoredPosition = direction * lanternRadius;
                if (marker.Members > 1)
                {
                    var box = (RectTransform)marker.Count.transform.parent;
                    box.anchoredPosition = new Vector2(Mathf.Sign(direction.x) * 42f, 0);
                }
                float pulse = flashSeconds > 0 ? Mathf.Clamp01((marker.FlashUntil - Time.time) / flashSeconds) : 0;
                marker.Frame.color = Color.Lerp(lanternColor, Color.white, pulse);
            }
            if (_plate.gameObject.activeSelf != (named != null)) _plate.gameObject.SetActive(named != null);
            if (named == null) return;
            if (_label.text != named.Name) _label.text = named.Name;
            _plate.anchoredPosition = _markers[named.Group].Root.anchoredPosition + Vector2.up * labelOffset;
        }

        private void LateUpdate()
        {
            if (player == null || gate == null) return;
            UpdateLanterns();
            bearing.localRotation = Quaternion.Euler(0, 0, -Angle(gate.transform.position - player.transform.position));
            if (_hitTime <= 0f && warning.alpha == 0f) return;
            _hitTime = Mathf.Max(0f, _hitTime - Time.deltaTime);
            incoming.localRotation = Quaternion.Euler(0, 0, -Angle(_threat));
            warning.alpha = _hitTime / seconds;
        }
    }
}
