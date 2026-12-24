using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>The lord's name and life across the top of the screen; the bar glows while his armour is soft.</summary>
    public sealed class LordBar : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private JourneyDirector director;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Image fill, trail;
        [SerializeField] private Color iron = new(.55f, .5f, .56f), soft = new(1f, .5f, .14f);

        private Lord _lord;
        private float _pulse, _life, _lost;

        private static void Show(Image band, float share) => band.rectTransform.anchorMax = new Vector2(share, 1f);

        private void OnEnable()
        {
            context.LordRose += OnRose;
            context.LordTurned += OnTurned;
            context.LordFell += OnFell;
            group.alpha = 0f;
        }

        private void OnDisable()
        {
            context.LordRose -= OnRose;
            context.LordTurned -= OnTurned;
            context.LordFell -= OnFell;
        }

        private void OnRose(Lord lord)
        {
            _lord = lord;
            title.text = lord.Title;
            Show(fill, _life = 0f);
            Show(trail, _lost = 0f);
            Speak(lord, 0);
        }

        private void OnTurned(Lord lord, int phase) { _pulse = 1f; Speak(lord, phase); }
        private void OnFell(Lord lord) => _lord = null;

        private void Speak(Lord lord, int phase)
        {
            string words = lord.Words(phase);
            if (!string.IsNullOrEmpty(words)) director.Tell(words);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool there = _lord != null && _lord.IsPresent;
            group.alpha = Mathf.MoveTowards(group.alpha, there ? 1f : 0f, dt * 1.6f);
            if (!there) return;
            Show(fill, _life = Mathf.MoveTowards(_life, _lord.Life, dt * .9f));
            Show(trail, _lost = Mathf.Max(_life, Mathf.MoveTowards(_lost, _life, dt * .12f)));
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt);
            Color tone = _lord.Armored ? iron : Color.Lerp(soft, Color.white, .25f + .25f * Mathf.Sin(Time.time * 12f));
            fill.color = Color.Lerp(tone, Color.white, _pulse);
        }
    }
}
