using System.Collections.Generic;
using SonKandil.AI.Agents.Traveler;
using SonKandil.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Keep the gate bearing visible beside its health. A second arrow points towards incoming hits.</summary>
    public sealed class ThreatCompass : MonoBehaviour
    {
        [SerializeField] private Health player;
        [SerializeField] private Health gate;
        [SerializeField] private RectTransform bearing;
        [SerializeField] private RectTransform incoming;
        [SerializeField] private CanvasGroup warning;
        [SerializeField] private Graphic gateNeedle;
        [SerializeField] private Color alarm = new Color32(255, 69, 53, 255);
        [SerializeField, Min(0.1f)] private float seconds = 1.25f;

        [Header("Travelers")]
        [SerializeField] private Image lanternTemplate;
        [SerializeField] private Color lanternColor = new Color32(255, 209, 92, 255);
        [SerializeField, Min(1f)] private float lanternRadius = 42f;
        [SerializeField, Min(1f)] private float ringSpacing = 30f;
        [SerializeField, Range(0f, 180f)] private float clusterAngle = 30f;
        [SerializeField, Min(0.05f)] private float scanInterval = 0.2f;

        private sealed class Marker
        {
            public Image Icon;
            public TMP_Text Label;
            public TravelerBrain Target;
            public float Angle;
            public int Ring;
        }

        private readonly List<Marker> _markers = new();
        private int _visible;
        private float _nextScan;

        private Vector3 _threat;
        private Color _normal;
        private float _hitTime;
        private float _gateTime;

        private void OnEnable()
        {
            if (lanternTemplate != null) lanternTemplate.gameObject.SetActive(false);
            _nextScan = 0f;
            _normal = gateNeedle.color;
            player.Damaged += PlayerHit;
            gate.Damaged += GateHit;
            warning.alpha = 0f;
        }

        private void OnDisable()
        {
            HideAfter(0);
            if (player != null) player.Damaged -= PlayerHit;
            if (gate != null) gate.Damaged -= GateHit;
            if (gateNeedle != null) gateNeedle.color = _normal;
        }

        private void PlayerHit(DamageInfo hit)
        {
            _threat = Vector3.ProjectOnPlane(-hit.Direction, Vector3.up);
            if (_threat.sqrMagnitude < 0.001f && hit.Source != null)
                _threat = Vector3.ProjectOnPlane(hit.Source.transform.position - player.transform.position, Vector3.up);
            _hitTime = _threat.sqrMagnitude > 0.001f ? seconds : 0f;
        }

        private void GateHit(DamageInfo _) => _gateTime = seconds;

        private Quaternion Bearing(Vector3 direction)
        {
            Vector3 local = player.transform.InverseTransformDirection(direction);
            return Quaternion.Euler(0, 0, -Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg);
        }

        private void HideAfter(int count)
        {
            while (_visible > count)
            {
                Marker marker = _markers[--_visible];
                marker.Target = null;
                if (marker.Icon != null) marker.Icon.gameObject.SetActive(false);
            }
        }

        private Marker CreateMarker()
        {
            Image icon = Instantiate(lanternTemplate, lanternTemplate.transform.parent);
            icon.color = lanternColor;
            icon.raycastTarget = false;
            TMP_Text label = icon.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.color = lanternColor;
                label.raycastTarget = false;
            }
            return new Marker { Icon = icon, Label = label };
        }

        private static string ShortName(TravelerBrain traveler)
        {
            if (traveler.IsAnonymous) return string.Empty;
            string full = traveler.DisplayName;
            if (string.IsNullOrWhiteSpace(full)) return string.Empty;
            int space = full.IndexOf(' ');
            return space < 0 ? full : full.Substring(space + 1);
        }

        private void ScanTravelers()
        {
            int count = 0;
            var travelers = TravelerRegistry.All;
            for (int i = 0; i < travelers.Count; i++)
            {
                TravelerBrain traveler = travelers[i];
                if (traveler == null || traveler.IsInside ||
                    !(traveler.IsWaiting || traveler.IsFleeing || traveler.IsCarried)) continue;
                if (count == _markers.Count) _markers.Add(CreateMarker());
                Marker marker = _markers[count++];
                if (marker.Target != traveler)
                {
                    marker.Target = traveler;
                    if (marker.Label != null) marker.Label.text = ShortName(traveler);
                }
                if (!marker.Icon.gameObject.activeSelf) marker.Icon.gameObject.SetActive(true);
                marker.Angle = Bearing(traveler.transform.position - player.transform.position).eulerAngles.z;
                marker.Ring = 0;
                for (int j = 0; j < count - 1; j++)
                {
                    Marker other = _markers[j];
                    if (Mathf.Abs(Mathf.DeltaAngle(marker.Angle, other.Angle)) <= clusterAngle)
                        marker.Ring = Mathf.Max(marker.Ring, other.Ring + 1);
                }
            }
            HideAfter(count);
            _visible = count;
        }

        private void UpdateLanterns()
        {
            if (lanternTemplate == null) return;
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + scanInterval;
                ScanTravelers();
            }
            for (int i = 0; i < _visible; i++)
            {
                Marker marker = _markers[i];
                if (marker.Target == null || !marker.Target.isActiveAndEnabled)
                {
                    marker.Icon.gameObject.SetActive(false);
                    _nextScan = 0f;
                    continue;
                }
                Quaternion heading = Bearing(marker.Target.transform.position - player.transform.position);
                marker.Icon.rectTransform.anchoredPosition = heading * Vector3.up * (lanternRadius + marker.Ring * ringSpacing);
            }
        }

        private void LateUpdate()
        {
            if (player == null || gate == null) return;
            UpdateLanterns();
            bearing.localRotation = Bearing(gate.transform.position - player.transform.position);
            if (_gateTime > 0f)
            {
                _gateTime = Mathf.Max(0f, _gateTime - Time.deltaTime);
                gateNeedle.color = Color.Lerp(_normal, alarm, Mathf.Clamp01(2f * _gateTime / seconds));
            }
            if (_hitTime <= 0f && warning.alpha == 0f) return;
            _hitTime = Mathf.Max(0f, _hitTime - Time.deltaTime);
            incoming.localRotation = Bearing(_threat);
            warning.alpha = Mathf.Clamp01(2f * _hitTime / seconds);
        }
    }
}
