using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using F = SonKandil.Journey.EditorTools.JourneyForge;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>Lays out the journey's screens and wires them to the rig.</summary>
    public static class JourneyHudBuilder
    {
        private static TMP_FontAsset _digits, _title;
        private static Material _digitsOutline, _titleOutline;
        private static readonly Color Ink = new(.05f, .03f, .025f, .82f), Brass = new(.78f, .56f, .28f), Cream = new(1f, .93f, .78f);

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = at;
            r.sizeDelta = size;
            return r;
        }

        private static RectTransform Fill(string name, Transform parent)
        {
            RectTransform r = Rect(name, parent, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        private static Image Box(RectTransform r, Color c, bool ray = false)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.color = c;
            i.raycastTarget = ray;
            return i;
        }

        private static TMP_Text Text(RectTransform r, string text, float size, Color c, TextAlignmentOptions align, bool title = false)
        {
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = title ? _title : _digits;
            t.fontSharedMaterial = title ? _titleOutline : _digitsOutline;
            t.fontSize = size;
            t.color = c;
            t.alignment = align;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        private static RawImage Picture(RectTransform r, string sheet, Rect uv)
        {
            var i = r.gameObject.AddComponent<RawImage>();
            i.texture = F.Load<Texture2D>(F.Art + sheet + ".png");
            i.uvRect = uv;
            i.raycastTarget = false;
            return i;
        }

        private static Rect Cell(int n) => new(n % 4 * .25f, .75f - n / 4 * .25f, .25f, .25f);

        /// <summary>Dark plate with a thin brass frame.</summary>
        private static RectTransform Plate(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size)
        {
            RectTransform frame = Rect(name, parent, corner, corner, at, size);
            Box(frame, Brass * new Color(.75f, .75f, .75f, .9f));
            RectTransform inner = Fill("Inner", frame);
            inner.offsetMin = Vector2.one * 3f;
            inner.offsetMax = Vector2.one * -3f;
            Box(inner, new Color(.06f, .035f, .03f, .94f));
            return inner;
        }

        private static CanvasGroup Page(string name, Transform parent, Color back)
        {
            RectTransform r = Fill(name, parent);
            Box(r, back, true);
            return r.gameObject.AddComponent<CanvasGroup>();
        }

        /// <summary>A 16:9 picture that covers the screen whatever its shape.</summary>
        private static RawImage Painting(string name, Transform parent)
        {
            var i = Fill(name, parent).gameObject.AddComponent<RawImage>();
            i.raycastTarget = false;
            var fit = i.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
            return i;
        }

        private static Button Press(string label, Transform parent, Vector2 at, out TMP_Text text)
        {
            RectTransform r = Rect(label, parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), at, new Vector2(420f, 74f));
            Image back = Box(r, new Color(.13f, .07f, .05f, .96f), true);
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = back;
            ColorBlock c = b.colors;
            c.normalColor = Color.white;
            c.highlightedColor = c.selectedColor = new Color(3.2f, 2.4f, 1.6f);
            c.pressedColor = new Color(4f, 2.6f, 1.2f);
            b.colors = c;
            RectTransform line = Rect("Line", r, new Vector2(.5f, 0f), new Vector2(.5f, 0f), Vector2.zero, new Vector2(420f, 3f));
            Box(line, Brass);
            text = Text(Fill("Label", r), label, 38f, Cream, TextAlignmentOptions.Center, true);
            return b;
        }

        public static void Build(GameObject rig, JourneyContext context, Arsenal arsenal, Satchel satchel, Yatagan yatagan, Camera view)
        {
            const string fonts = "Assets/_Project/Art/UI/Fonts/";
            _digits = F.Load<TMP_FontAsset>(fonts + "PixelifySans SDF.asset");
            _title = F.Load<TMP_FontAsset>(fonts + "Lalezar SDF.asset");
            _digitsOutline = F.Load<Material>(fonts + "PixelifySans SDF - Outline.mat");
            _titleOutline = F.Load<Material>(fonts + "Lalezar SDF - Outline.mat");

            var flow = new GameObject("Flow");
            flow.transform.SetParent(rig.transform, false);
            var director = flow.AddComponent<JourneyDirector>();
            Transform player = context.Player;
            var input = AssetDatabase.FindAssets("t:InputReader").Select(g => AssetDatabase.LoadAssetAtPath<SonKandil.Input.InputReader>(AssetDatabase.GUIDToAssetPath(g))).First();
            F.Set(director, "context", context, "input", input, "motor", player.GetComponent<SonKandil.Player.PlayerMotor>(), "look", player.GetComponent<SonKandil.Player.PlayerLook>(),
                "arsenal", arsenal, "satchel", satchel);

            AudioSource Track(string name, string clip)
            {
                var go = new GameObject(name);
                go.transform.SetParent(flow.transform, false);
                var a = go.AddComponent<AudioSource>();
                a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Music/" + clip);
                a.loop = true;
                a.playOnAwake = false;
                a.spatialBlend = 0f;
                a.ignoreListenerPause = true;
                a.outputAudioMixerGroup = F.Mixer("Music");
                a.priority = 0;
                return a;
            }
            F.Set(flow.AddComponent<JourneyMusic>(), "director", director, "context", context, "calm", Track("Calm", "MUS_Lose_EvilTemple.ogg"), "fight", Track("Fight", "MUS_Night_HeatedLands.mp3"),
                "lord", Track("Lord", "MUS_Boss_Colossus.mp3"), "dawn", Track("Dawn", "MUS_Dawn_RiseOfTheEarlyDawn.mp3"));
            var bed = Track("Bed", null);
            bed.outputAudioMixerGroup = F.Mixer("Ambience");
            bed.ignoreListenerPause = false;
            bed.playOnAwake = true;

            var canvasGo = new GameObject("JourneyScreens", typeof(RectTransform)) { layer = 5 };
            canvasGo.transform.SetParent(rig.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            Transform top = canvasGo.transform;

            // ---- Instruments ----
            RectTransform hudRoot = Fill("Hud", top);
            var hudGroup = hudRoot.gameObject.AddComponent<CanvasGroup>();
            hudGroup.blocksRaycasts = hudGroup.interactable = false;
            Image hurtVeil = Box(Fill("HurtVeil", hudRoot), Color.clear), healVeil = Box(Fill("HealVeil", hudRoot), Color.clear);
            // Blood and warmth gather at the edges; the middle of the view stays clear.
            hurtVeil.sprite = healVeil.sprite = F.Load<Sprite>(F.Art + "ui_veil.png");

            var bl = new Vector2(0f, 0f);
            RectTransform facePlate = Plate("Face", hudRoot, bl, new Vector2(34f, 34f), new Vector2(166f, 166f));
            RawImage face = Picture(Fill("Watchman", facePlate), "faces", new Rect(0f, .5f, .25f, .5f));
            RectTransform healthRow = Plate("Health", hudRoot, bl, new Vector2(206f, 92f), new Vector2(196f, 108f));
            TMP_Text health = Text(Fill("Value", healthRow), "100", 92f, Cream, TextAlignmentOptions.Center);
            RectTransform flamePlate = Plate("Flame", hudRoot, bl, new Vector2(206f, 34f), new Vector2(340f, 52f));
            RectTransform fill = Fill("Fill", flamePlate);
            Image flame = Box(fill, new Color(1f, .62f, .2f));
            for (int i = 1; i < 4; i++) Box(Rect("Notch", flamePlate, new Vector2(i * .25f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(4f, 46f)), Ink);
            Picture(Rect("Ember", flamePlate, new Vector2(0f, .5f), new Vector2(.5f, .5f), new Vector2(26f, 6f), new Vector2(66f, 66f)), "pickups", Cell(9));
            Image mark = Box(Rect("BurstReady", flamePlate, new Vector2(1f, .5f), new Vector2(0f, .5f), new Vector2(10f, 0f), new Vector2(14f, 14f)), new Color(1f, .8f, .35f));
            mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            RectTransform ward = Rect("Ward", hudRoot, bl, bl, new Vector2(414f, 92f), new Vector2(150f, 108f));
            Picture(Rect("Eye", ward, new Vector2(0f, .5f), new Vector2(0f, .5f), Vector2.zero, new Vector2(72f, 72f)), "pickups", Cell(2));
            TMP_Text wardText = Text(Rect("Value", ward, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(76f, 0f), new Vector2(90f, 60f)), "0", 50f, new Color(.6f, .82f, 1f), TextAlignmentOptions.Left);

            var br = new Vector2(1f, 0f);
            RectTransform ammoPlate = Plate("Ammo", hudRoot, br, new Vector2(-34f, 34f), new Vector2(230f, 124f));
            TMP_Text ammo = Text(Fill("Value", ammoPlate), "50", 98f, Cream, TextAlignmentOptions.Center);
            TMP_Text arm = Text(Rect("Name", hudRoot, br, br, new Vector2(-34f, 160f), new Vector2(420f, 52f)), "", 40f, new Color(1f, .8f, .46f), TextAlignmentOptions.BottomRight, true);
            int[] cells = { 12, 13, 14, 15, 8 };
            var slots = new RawImage[arsenal.Arms.Count];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = Picture(Rect("Slot" + (i + 1), hudRoot, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2((i - (slots.Length - 1) * .5f) * 104f, 22f), new Vector2(96f, 96f)), "pickups", Cell(cells[i]));

            RawImage sun = Picture(Rect("SunKey", hudRoot, br, br, new Vector2(-34f, 222f), new Vector2(76f, 76f)), "pickups", Cell(10));
            RawImage skull = Picture(Rect("SkullKey", hudRoot, br, br, new Vector2(-114f, 222f), new Vector2(76f, 76f)), "pickups", Cell(11));

            var mid = new Vector2(.5f, .5f);
            RectTransform cross = Rect("Crosshair", hudRoot, mid, mid, Vector2.zero, Vector2.zero);
            var ticks = new Graphic[5];
            Vector2[] tickSizes = { new(4f, 12f), new(4f, 12f), new(12f, 4f), new(12f, 4f), new(4f, 4f) };
            for (int i = 0; i < 5; i++)
            {
                ticks[i] = Box(Rect("Tick" + i, cross, mid, mid, Vector2.zero, tickSizes[i]), new Color(1f, .93f, .76f, .9f));
                ticks[i].gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, .8f);
            }
            RectTransform hit = Rect("HitMark", hudRoot, mid, mid, Vector2.zero, Vector2.zero);
            var hitGroup = hit.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                RectTransform r = Rect("Line", hit, mid, mid, Quaternion.Euler(0, 0, a) * Vector3.right * 26f, new Vector2(16f, 4f));
                r.localRotation = Quaternion.Euler(0, 0, a);
                Box(r, new Color(1f, .45f, .2f));
            }
            RectTransform arrow = Rect("HurtArrow", hudRoot, mid, mid, Vector2.zero, Vector2.zero);
            for (int i = -2; i <= 2; i++)
            {
                RectTransform r = Rect("Shard", arrow, mid, mid, Quaternion.Euler(0, 0, i * -6f) * Vector3.up * 190f, new Vector2(17f, 14f - Mathf.Abs(i) * 3f));
                r.localRotation = Quaternion.Euler(0, 0, i * -6f);
                Box(r, new Color(.95f, .16f, .08f, .85f));
            }

            RectTransform message = Rect("Message", hudRoot, new Vector2(.5f, .8f), mid, Vector2.zero, new Vector2(1180f, 120f));
            var messageGroup = message.gameObject.AddComponent<CanvasGroup>();
            TMP_Text messageText = Text(Fill("Text", message), "", 42f, Cream, TextAlignmentOptions.Center, true);
            RectTransform got = Rect("Got", hudRoot, new Vector2(.5f, .34f), mid, Vector2.zero, new Vector2(700f, 60f));
            var gotGroup = got.gameObject.AddComponent<CanvasGroup>();
            TMP_Text gotText = Text(Fill("Text", got), "", 38f, new Color(1f, .8f, .46f), TextAlignmentOptions.Center, true);

            var hud = canvasGo.AddComponent<JourneyHud>();
            F.Set(hud, "context", context, "director", director, "arsenal", arsenal, "satchel", satchel, "yatagan", yatagan, "view", view,
                "face", face, "healthText", health, "wardText", wardText, "wardGroup", ward.gameObject, "flameFill", flame, "flameBurstMark", mark,
                "ammoText", ammo, "armText", arm, "slots", slots, "sunKey", sun, "skullKey", skull, "messageGroup", messageGroup, "pickupGroup", gotGroup,
                "messageText", messageText, "pickupText", gotText, "hurtVeil", hurtVeil, "healVeil", healVeil, "hurtArrow", arrow, "crosshair", ticks, "hitMark", hitGroup);

            // ---- The lord's bar ----
            RectTransform lordRoot = Rect("Lord", hudRoot, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -34f), new Vector2(980f, 96f));
            var lordGroup = lordRoot.gameObject.AddComponent<CanvasGroup>();
            TMP_Text lordName = Text(Rect("Name", lordRoot, new Vector2(.5f, 1f), new Vector2(.5f, 1f), Vector2.zero, new Vector2(980f, 56f)), "", 52f, new Color(1f, .5f, .3f), TextAlignmentOptions.Center, true);
            RectTransform lordPlate = Plate("Life", lordRoot, new Vector2(.5f, 0f), Vector2.zero, new Vector2(980f, 34f));
            Image lordTrail = Box(Fill("Trail", lordPlate), new Color(.55f, .1f, .06f)), lordFill = Box(Fill("Fill", lordPlate), Color.white);
            foreach (float x in new[] { .33f, .66f }) Box(Rect("Notch", lordPlate, new Vector2(x, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(5f, 28f)), Ink);
            F.Set(hudRoot.gameObject.AddComponent<LordBar>(), "context", context, "director", director, "group", lordGroup, "title", lordName, "fill", lordFill, "trail", lordTrail);

            // ---- Pages ----
            var curtain = Page("Curtain", top, Color.black);
            curtain.blocksRaycasts = curtain.interactable = false;
            var low = new Vector2(.5f, 0f);
            RectTransform cardRoot = Fill("ChapterCard", top);
            var card = cardRoot.gameObject.AddComponent<CanvasGroup>();
            Box(Fill("Back", cardRoot), Color.black);
            RawImage cardPainting = Painting("Painting", cardRoot);
            RectTransform band = Rect("Band", cardRoot, new Vector2(.5f, 0f), new Vector2(.5f, 0f), Vector2.zero, new Vector2(3000f, 430f));
            Box(band, new Color(.02f, .01f, .01f, .66f));
            TMP_Text numeral = Text(Rect("Numeral", cardRoot, low, mid, new Vector2(0f, 385f), new Vector2(800f, 70f)), "I", 52f, Brass, TextAlignmentOptions.Center, true);
            TMP_Text title = Text(Rect("Title", cardRoot, low, mid, new Vector2(0f, 285f), new Vector2(1600f, 150f)), "", 124f, new Color(1f, .82f, .5f), TextAlignmentOptions.Center, true);
            TMP_Text epigraph = Text(Rect("Epigraph", cardRoot, low, mid, new Vector2(0f, 140f), new Vector2(1400f, 120f)), "", 38f, Cream, TextAlignmentOptions.Center, true);

            var shade = new Color(.02f, .008f, .008f, .86f);
            CanvasGroup pause = Page("Pause", top, shade), death = Page("Death", top, new Color(.12f, .008f, .005f, .9f)), report = Page("Report", top, shade);
            Text(Rect("Title", pause.transform, mid, mid, new Vector2(0f, 220f), new Vector2(1200f, 130f)), "Soluklan", 104f, new Color(1f, .82f, .5f), TextAlignmentOptions.Center, true);
            Button resume = Press("Yola dön", pause.transform, new Vector2(0f, 40f), out _), leave = Press("Kervansaraya dön", pause.transform, new Vector2(0f, -60f), out _);
            Text(Rect("Keys", pause.transform, mid, mid, new Vector2(0f, -270f), new Vector2(1500f, 170f)),
                "WASD yürü   Shift atıl   Boşluk zıpla   Sol tık ateş   Sağ tık alev savur\nF yatağan   1-5 ya da tekerlek silah değiştir", 32f, Cream * .85f, TextAlignmentOptions.Center, true);
            Text(Rect("Title", death.transform, mid, mid, new Vector2(0f, 200f), new Vector2(1400f, 150f)), "Kandil söndü", 124f, new Color(1f, .4f, .25f), TextAlignmentOptions.Center, true);
            Text(Rect("Line", death.transform, mid, mid, new Vector2(0f, 95f), new Vector2(1400f, 60f)), "Ama ocakta hâlâ bir köz var.", 40f, Cream, TextAlignmentOptions.Center, true);
            Button rise = Press("Ocakta uyan", death.transform, new Vector2(0f, -30f), out _), leaveDead = Press("Kervansaraya dön", death.transform, new Vector2(0f, -130f), out _);
            TMP_Text reportTitle = Text(Rect("Title", report.transform, mid, mid, new Vector2(0f, 280f), new Vector2(1500f, 140f)), "", 108f, new Color(1f, .82f, .5f), TextAlignmentOptions.Center, true);
            TMP_Text reportText = Text(Rect("Numbers", report.transform, mid, mid, new Vector2(0f, 60f), new Vector2(1000f, 300f)), "", 50f, Cream, TextAlignmentOptions.Center, true);
            Button next = Press("Yola devam", report.transform, new Vector2(0f, -210f), out TMP_Text nextLabel);

            CanvasGroup epilogue = Page("Epilogue", top, Color.black);
            RawImage closing = Painting("Painting", epilogue.transform);
            Box(Rect("Band", epilogue.transform, low, low, Vector2.zero, new Vector2(3000f, 400f)), new Color(.02f, .01f, .01f, .62f));
            TMP_Text epilogueText = Text(Rect("Words", epilogue.transform, low, mid, new Vector2(0f, 262f), new Vector2(1600f, 220f)), "", 44f, Cream, TextAlignmentOptions.Center, true);
            Button end = Press("Kervansaraya dön", epilogue.transform, Vector2.zero, out _);
            var endRect = (RectTransform)end.transform;
            endRect.anchorMin = endRect.anchorMax = low;
            endRect.anchoredPosition = new Vector2(0f, 74f);
            curtain.transform.SetAsLastSibling();

            F.Set(canvasGo.AddComponent<JourneyMenus>(), "epiloguePage", epilogue, "epilogueText", epilogueText, "cardPainting", cardPainting, "epiloguePainting", closing, "end", end, "director", director, "hud", hudGroup, "card", card, "pausePage", pause, "deathPage", death, "reportPage", report, "curtain", curtain,
                "cardNumeral", numeral, "cardTitle", title, "cardEpigraph", epigraph, "reportTitle", reportTitle, "reportText", reportText, "continueLabel", nextLabel,
                "resume", resume, "leave", leave, "rise", rise, "leaveAfterDeath", leaveDead, "next", next);

            var events = new GameObject("EventSystem");
            events.transform.SetParent(rig.transform, false);
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
        }
    }
}
