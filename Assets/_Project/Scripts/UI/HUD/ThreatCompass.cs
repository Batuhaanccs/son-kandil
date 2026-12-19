using SonKandil.Combat;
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

        private Vector3 _threat;
        private Color _normal;
        private float _hitTime;
        private float _gateTime;

        private void OnEnable()
        {
            _normal = gateNeedle.color;
            player.Damaged += PlayerHit;
            gate.Damaged += GateHit;
            warning.alpha = 0f;
        }

        private void OnDisable()
        {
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

        private void LateUpdate()
        {
            if (player == null || gate == null) return;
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
