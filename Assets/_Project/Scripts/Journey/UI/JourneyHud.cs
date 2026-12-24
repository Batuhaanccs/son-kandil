using System.Collections.Generic;
using SonKandil.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.Journey
{
    /// <summary>
    /// The journey's instruments: the watchman's face (it looks around, grins, bleeds), health, ward,
    /// the flame of the kandil, ammunition, keys, and the lines the world speaks.
    /// </summary>
    public sealed class JourneyHud : MonoBehaviour
    {
        private const int Calm = 0, LookLeft = 1, LookRight = 2, Grin = 3, Scratched = 4, Hurt = 5, Broken = 6, Gone = 7;

        [Header("Sources")]
        [SerializeField] private JourneyContext context;
        [SerializeField] private JourneyDirector director;
        [SerializeField] private Arsenal arsenal;
        [SerializeField] private Satchel satchel;
        [SerializeField] private Yatagan yatagan;
        [SerializeField] private Camera view;

        [Header("Watchman")]
        [SerializeField] private RawImage face;
        [SerializeField] private TMP_Text healthText, wardText;
        [SerializeField] private GameObject wardGroup;

        [Header("Kandil")]
        [SerializeField] private Image flameFill, flameBurstMark;
        [SerializeField] private RectTransform[] flameNotches = System.Array.Empty<RectTransform>();
        [SerializeField] private Color flameColor = new(1f, .62f, .2f), flameLow = new(.85f, .16f, .08f), sunColor = new(1f, .93f, .62f);

        [Header("Weapon")]
        [SerializeField] private TMP_Text ammoText, armText;
        [SerializeField] private RawImage[] slots;

        [Header("World")]
        [SerializeField] private RawImage sunKey, skullKey;
        [SerializeField] private CanvasGroup messageGroup, pickupGroup;
        [SerializeField] private TMP_Text messageText, pickupText;
        [SerializeField] private Image hurtVeil, healVeil;
        [SerializeField] private RectTransform hurtArrow;
        [SerializeField] private Graphic[] crosshair;
        [SerializeField] private CanvasGroup hitMark;

        private readonly Queue<(string text, float seconds)> _lines = new();
        private float _faceUntil, _glanceAt, _messageUntil, _pickupUntil, _hurt, _heal, _hit, _kick, _arrowUntil, _shownHealth;
        private int _mood = Calm;
        private string _question;
        private bool _empty;
        private Vector3 _hurtFrom;

        private void OnEnable()
        {
            context.PlayerHealth.Damaged += OnDamaged;
            context.PlayerHealth.Changed += OnHealthChanged;
            context.Lamp.FlameChanged += OnFlame;
            context.Lamp.SunChanged += PlaceNotches;
            context.FiendDied += OnKill;
            arsenal.Changed += OnArms;
            arsenal.Fired += OnFired;
            arsenal.HitConfirmed += OnHit;
            arsenal.CastBegan += OnCast;
            satchel.Changed += OnSatchel;
            context.Boons.Changed += PlaceNotches;
            satchel.Taken += OnTaken;
            yatagan.Finished += OnFinisher;
            director.Told += Say;
            director.Asked += OnAsked;
            director.Noted += OnNoted;
            Inscription.Spoken += OnSpoken;
            context.LordFell += OnLordFell;
            SlidingDoor.Refused += OnRefused;
        }

        private void OnDisable()
        {
            context.PlayerHealth.Damaged -= OnDamaged;
            context.PlayerHealth.Changed -= OnHealthChanged;
            context.Lamp.FlameChanged -= OnFlame;
            context.Lamp.SunChanged -= PlaceNotches;
            context.FiendDied -= OnKill;
            arsenal.Changed -= OnArms;
            arsenal.Fired -= OnFired;
            arsenal.HitConfirmed -= OnHit;
            arsenal.CastBegan -= OnCast;
            satchel.Changed -= OnSatchel;
            context.Boons.Changed -= PlaceNotches;
            satchel.Taken -= OnTaken;
            yatagan.Finished -= OnFinisher;
            director.Told -= Say;
            director.Asked -= OnAsked;
            director.Noted -= OnNoted;
            Inscription.Spoken -= OnSpoken;
            context.LordFell -= OnLordFell;
            SlidingDoor.Refused -= OnRefused;
        }

        private void Start()
        {
            _shownHealth = context.PlayerHealth.Current;
            OnHealthChanged(context.PlayerHealth.Current, context.PlayerHealth.Max);
            OnFlame(context.Lamp.Normalized);
            OnArms();
            OnSatchel();
            PlaceNotches();
            messageGroup.alpha = pickupGroup.alpha = hitMark.alpha = 0f;
        }

        // ---- Events ------------------------------------------------------------------------------

        private void OnCast()
        {
            pickupText.text = "Mermi bitti. Közden kurşun dökülüyor";
            _pickupUntil = Time.time + 2.6f;
        }

        private void OnDamaged(DamageInfo info)
        {
            _hurt = Mathf.Clamp01(_hurt + info.Amount / 35f);
            Mood(Hurt, .8f);
            if (info.Source == null || info.Source == context.Lamp.gameObject) return;
            _hurtFrom = info.Source.transform.position;
            _arrowUntil = Time.time + 1.1f;
        }

        private void OnHealthChanged(float now, float max)
        {
            if (now > _shownHealth + .5f) _heal = Mathf.Clamp01(_heal + .5f);
            _shownHealth = now;
            healthText.text = Mathf.CeilToInt(now).ToString();
            healthText.color = now > max * .35f ? new Color(1f, .93f, .78f) : new Color(1f, .3f, .2f);
        }

        private void PlaceNotches()
        {
            float step = context.Lamp.BurstCost / context.Lamp.MaxFlame;
            for (int i = 0; i < flameNotches.Length; i++)
            {
                float at = step * (i + 1);
                flameNotches[i].gameObject.SetActive(step > 0f && at < .99f); // the sun costs nothing
                flameNotches[i].anchorMin = flameNotches[i].anchorMax = new Vector2(at, .5f);
            }
            OnFlame(context.Lamp.Flame / context.Lamp.MaxFlame);
        }

        private void OnFlame(float k)
        {
            flameFill.rectTransform.anchorMax = new Vector2(k, 1f);
            bool ready = context.Lamp.Flame >= context.Lamp.BurstCost;
            flameFill.color = context.Lamp.Sun >= 1f ? sunColor : ready ? flameColor : flameLow;
            flameBurstMark.enabled = ready;
        }

        private void OnArms()
        {
            if (_empty) return;
            ArmData arm = arsenal.Current;
            if (arm == null) return;
            int n = arsenal.CurrentAmmo;
            ammoText.text = n.ToString();
            ammoText.color = n < arm.ammoPerShot * 5 ? new Color(1f, .35f, .2f) : new Color(1f, .93f, .78f);
            armText.text = arm.displayName;
            for (int i = 0; i < slots.Length; i++)
            {
                bool owned = arsenal.Owns(i);
                slots[i].gameObject.SetActive(owned);
                if (!owned) continue;
                bool empty = arsenal.AmmoOf(arsenal.Arms[i].ammo) < arsenal.Arms[i].ammoPerShot;
                slots[i].color = i == arsenal.CurrentIndex ? Color.white : new Color(1f, 1f, 1f, empty ? .18f : .42f);
            }
        }

        private void OnSatchel()
        {
            if (_empty) return;
            wardGroup.SetActive(satchel.Ward > 0);
            wardText.text = satchel.Ward.ToString();
            sunKey.gameObject.SetActive(satchel.Has(PickupKind.SunKey));
            skullKey.gameObject.SetActive(satchel.Has(PickupKind.SkullKey));
        }

        private void OnTaken(Pickup p)
        {
            pickupText.text = p.Kind switch
            {
                PickupKind.Vigor => "Can +" + p.Amount,
                PickupKind.Kimiz => "Kımız  +" + p.Amount,
                PickupKind.Bullets => "Kurşun  +" + p.Amount,
                PickupKind.Shells => "Saçma  +" + p.Amount,
                PickupKind.Bolts => "Ok  +" + p.Amount,
                PickupKind.Bombs => "Humbara  +" + p.Amount,
                PickupKind.Storm => "Fırtına  +" + p.Amount,
                PickupKind.Flame => "Köz",
                PickupKind.Nazarlik => "Nazarlık  +" + p.Amount,
                PickupKind.SunKey => "Güneş anahtarı",
                PickupKind.SkullKey => "Kemik anahtar",
                PickupKind.Weapon => p.Arm.displayName,
                _ => "Emanet"
            };
            _pickupUntil = Time.time + 1.6f;
            if (p.Kind == PickupKind.Weapon) Mood(Grin, 2.2f);
        }

        private void OnKill(Fiend f)
        {
            _hit = 1.6f;
            if (f.Data.maxHealth > 150f) Mood(Grin, 1.6f);
        }

        private void OnFinisher() { Mood(Grin, 1.2f); _heal = 1f; }
        private void OnFired(ArmData arm) => _kick = Mathf.Min(1.4f, _kick + .35f + arm.viewPunch * .12f);
        private void OnHit(bool critical) => _hit = Mathf.Max(_hit, 1f);
        private void OnRefused(SlidingDoor door) => Say(door.Key == PickupKind.SunKey ? "Bu kapı güneş anahtarı ister" : "Bu kapı kemik anahtar ister");

        private void OnAsked(string question)
        {
            _question = question;
            _pickupUntil = 0f;
            if (question != null) pickupText.text = question;
        }

        private void OnNoted(string words)
        {
            if (_question != null) return;
            pickupText.text = words;
            _pickupUntil = Time.time + 2.2f;
        }

        /// <summary>He has put everything down: only words are left on the screen.</summary>
        public void LayDown()
        {
            _empty = true;
            _lines.Clear();
            _messageUntil = 0f;
            foreach (Transform part in messageGroup.transform.parent)
                if (part != messageGroup.transform && part != pickupGroup.transform) part.gameObject.SetActive(false);
        }

        /// <summary>The dead do not go on speaking.</summary>
        private void OnLordFell(Lord lord)
        {
            _lines.Clear();
            _messageUntil = Mathf.Min(_messageUntil, Time.time + .4f);
        }

        // Stones have nothing to add once the lamp stands on its hearth.
        private void OnSpoken(string text, float seconds)
        {
            if (!_empty) Say(text, seconds);
        }

        public void Say(string text) => Say(text, 3f);

        private void Say(string text, float seconds)
        {
            foreach ((string queued, float _) in _lines) if (queued == text) return;
            _lines.Enqueue((text, seconds));
        }

        private void Mood(int frame, float seconds)
        {
            _mood = frame;
            _faceUntil = Time.time + seconds;
        }

        // ---- Frame -------------------------------------------------------------------------------

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateFace();

            _hurt = Mathf.MoveTowards(_hurt, 0f, dt * 1.6f);
            _heal = Mathf.MoveTowards(_heal, 0f, dt * 2f);
            float low = 1f - Mathf.Clamp01(context.PlayerHealth.Normalized / .3f);
            hurtVeil.color = new Color(.62f, .02f, .01f, Mathf.Max(_hurt * .85f, low * (.5f + .16f * Mathf.Sin(Time.time * 5f))));
            healVeil.color = new Color(1f, .75f, .3f, _heal * .45f);

            _hit = Mathf.MoveTowards(_hit, 0f, dt * 7f);
            hitMark.alpha = Mathf.Clamp01(_hit);
            hitMark.transform.localScale = Vector3.one * (1f + Mathf.Max(0f, _hit - .5f) * .5f);
            _kick = Mathf.MoveTowards(_kick, 0f, dt * 4f);
            // Order: top, bottom, left, right, dot.
            float gap = 9f + _kick * 14f;
            crosshair[0].rectTransform.anchoredPosition = new Vector2(0f, gap);
            crosshair[1].rectTransform.anchoredPosition = new Vector2(0f, -gap);
            crosshair[2].rectTransform.anchoredPosition = new Vector2(-gap, 0f);
            crosshair[3].rectTransform.anchoredPosition = new Vector2(gap, 0f);

            bool arrow = !_empty && Time.time < _arrowUntil;
            hurtArrow.gameObject.SetActive(arrow);
            if (arrow)
            {
                Vector3 to = view.transform.InverseTransformDirection(_hurtFrom - view.transform.position);
                hurtArrow.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            }

            if (Time.time > _messageUntil && _lines.Count > 0)
            {
                (string text, float seconds) = _lines.Dequeue();
                messageText.text = text;
                _messageUntil = Time.time + seconds + .4f;
            }
            messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, Time.time < _messageUntil - .4f ? 1f : 0f, dt * 3.5f);
            pickupGroup.alpha = Mathf.MoveTowards(pickupGroup.alpha, _question != null || Time.time < _pickupUntil ? 1f : 0f, dt * 5f);
        }

        private void UpdateFace()
        {
            float health = context.PlayerHealth.Normalized;
            int frame;
            if (health <= 0f) frame = Gone;
            else if (Time.time < _faceUntil) frame = _mood;
            else if (health < .3f) frame = Broken;
            else
            {
                if (Time.time > _glanceAt) _glanceAt = Time.time + Random.Range(2.5f, 5f);
                float left = _glanceAt - Time.time;
                frame = left < .5f ? LookLeft : left is > 1f and < 1.5f ? LookRight : health < .65f ? Scratched : Calm;
            }
            face.uvRect = new Rect(frame % 4 * .25f, frame < 4 ? .5f : 0f, .25f, .5f);
        }
    }
}
