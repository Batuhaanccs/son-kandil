using SonKandil.Waves;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    public sealed class WallBatteryView : MonoBehaviour
    {
        [SerializeField] private WallBattery battery;
        [SerializeField] private TMP_Text label;
        private int _crew, _seconds = -1;
        private bool _automatic;
        private float _until;
        private string _notice;

        private void OnEnable() => battery.Report += OnReport;
        private void OnDisable() => battery.Report -= OnReport;

        private void OnReport(int count)
        {
            _notice = count == -2 ? "Atış açısı kapalı" : count < 0 ? "Atış hattında hedef yok" : count == 0 ? "Gülle boşa düştü" : $"{count} düşman vuruldu";
            _until = Time.time + 2;
            _seconds = -1;
        }

        private void LateUpdate()
        {
            label.enabled = battery.Active && !battery.Surveying;
            if (!battery.Active) { _seconds = -1; _notice = null; _crew = battery.Crew; return; }
            if (_automatic != battery.Automatic)
            {
                _automatic = battery.Automatic;
                _notice = _automatic ? "Topçular hedef arıyor" : "Emrini bekliyorlar";
                _until = Time.time + 2;
                _seconds = -1;
            }
            if (_crew != battery.Crew)
            {
                _crew = battery.Crew;
                _notice = $"Barut desteği   /   {_crew} yolcu";
                _until = Time.time + 3;
                _seconds = -1;
            }
            if (_notice != null && Time.time >= _until) { _notice = null; _seconds = -1; }
            int remaining = Mathf.CeilToInt(battery.Remaining);
            if (_seconds == remaining) return;
            _seconds = remaining;
            string key = remaining == 0 ? "[Q]   TOP ATEŞİ" : $"{remaining} sn   TOP DOLUYOR";
            string mode = _automatic ? "Otomatik" : "Elle";
            string detail = _notice ?? $"[T] {mode}    ·    [Tab] Harita";
            label.text = $"<color=#FFD18C>{key}</color>\n<size=80%>{detail}</size>";
        }
    }
}
