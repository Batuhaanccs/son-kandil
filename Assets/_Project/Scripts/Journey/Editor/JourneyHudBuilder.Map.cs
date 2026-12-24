using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using F = SonKandil.Journey.EditorTools.JourneyForge;

namespace SonKandil.Journey.EditorTools
{
    public static partial class JourneyHudBuilder
    {
        /// <summary>Lays the chapter map into the main menu of the open watch scene, replacing an older one.</summary>
        public static string BuildMap()
        {
            Letters();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != "Kervansaray" || scene.isDirty) return "Open a saved Kervansaray first";
            var entrance = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<JourneyEntrance>(true)).Single();
            var menus = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SonKandil.UI.GameFlowMenus>(true)).Single();
            var menu = (GameObject)new SerializedObject(menus).FindProperty("mainMenuPanel").objectReferenceValue;
            Transform sheet = menu.transform.Find("SafeArea/Sheet"), top = menu.transform.parent;
            foreach (ChapterMap old in top.GetComponentsInChildren<ChapterMap>(true)) Object.DestroyImmediate(old);
            foreach (Transform old in new[] { top.Find("ChapterMap"), sheet.Find("MapButton") }) if (old != null) Object.DestroyImmediate(old.gameObject);

            Vector2 mid = new(.5f, .5f), up = new(.5f, 1f), low = new(.5f, 0f);
            CanvasGroup page = Page("ChapterMap", top, new Color(.02f, .008f, .012f, 1f));
            page.transform.SetSiblingIndex(menu.transform.GetSiblingIndex() + 1);
            Text(Rect("Title", page.transform, mid, mid, new Vector2(0f, 440f), new Vector2(1500f, 110f)), "Yol", 88f, new Color(1f, .82f, .5f), TextAlignmentOptions.Center, true);
            (string scene, string art, string numeral, string title, float focus)[] road =
            {
                ("Bolum1", "c_1", "I", "Kül Bozkırı", .26f), ("Bolum2", "c_2", "II", "Derin Şehir", .74f),
                ("Bolum4", "c_4", "III", "Ergenekon", .47f), ("Bolum3", "c_3", "IV", "Erlik'in Sarayı", .69f),
                ("Bolum5", "c_5", "V", "Şafak", .37f)
            };
            const float width = 340f, height = 640f, gap = 24f, share = (width - 10f) / 500f / (16f / 9f);
            // The road itself runs behind the cards.
            Box(Rect("Road", page.transform, mid, mid, new Vector2(0f, 20f), new Vector2(road.Length * (width + gap), 6f)), Brass * .55f);
            var cards = new ChapterCard[road.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                var r = road[i];
                RectTransform frame = Rect("Card" + r.numeral, page.transform, mid, mid, new Vector2((i - (cards.Length - 1) * .5f) * (width + gap), 20f), new Vector2(width, height));
                Image edge = Box(frame, Brass, true);
                RectTransform inner = Fill("Inner", frame);
                inner.offsetMin = Vector2.one * 5f;
                inner.offsetMax = Vector2.one * -5f;
                Box(inner, new Color(.065f, .032f, .03f, 1f));
                RawImage painting = Picture(Rect("Painting", inner, up, up, Vector2.zero, new Vector2(width - 10f, 500f)), r.art, new Rect(r.focus - share * .5f, 0f, share, 1f));
                Box(Rect("Rule", inner, up, up, new Vector2(0f, -500f), new Vector2(width - 10f, 4f)), Brass);
                Text(Rect("Numeral", inner, up, up, new Vector2(0f, -14f), new Vector2(200f, 70f)), r.numeral, 54f, new Color(1f, .82f, .5f), TextAlignmentOptions.Center, true);
                Text(Rect("Title", inner, low, low, new Vector2(0f, 62f), new Vector2(width - 30f, 56f)), r.title, 38f, Cream, TextAlignmentOptions.Center, true);
                TMP_Text record = Text(Rect("Record", inner, low, low, new Vector2(0f, 20f), new Vector2(width - 30f, 40f)), "", 28f, Cream * .7f, TextAlignmentOptions.Center, true);
                var button = frame.gameObject.AddComponent<Button>();
                button.targetGraphic = edge;
                button.transition = Selectable.Transition.None;
                cards[i] = frame.gameObject.AddComponent<ChapterCard>();
                F.Set(cards[i], "scene", r.scene, "painting", painting, "frame", edge, "record", record);
            }
            Button back = Press("Geri", page.transform, new Vector2(0f, -420f), out _);
            for (int i = 0; i < cards.Length; i++)
            {
                Navigation n = new() { mode = Navigation.Mode.Explicit, selectOnDown = back };
                if (i > 0) n.selectOnLeft = cards[i - 1].GetComponent<Button>();
                if (i < cards.Length - 1) n.selectOnRight = cards[i + 1].GetComponent<Button>();
                cards[i].GetComponent<Button>().navigation = n;
            }
            back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = cards[0].GetComponent<Button>() };
            F.Set(page.gameObject.AddComponent<SonKandil.UI.FocusPanel>(), "first", cards[0].GetComponent<Button>());
            page.gameObject.SetActive(false);

            // A narrow button beside the journey's own.
            var journey = (RectTransform)sheet.Find("JourneyButton");
            var copy = (RectTransform)Object.Instantiate(sheet.Find("QuitButton").gameObject, sheet).transform;
            copy.name = "MapButton";
            copy.SetSiblingIndex(journey.GetSiblingIndex() + 1);
            copy.anchorMin = journey.anchorMin;
            copy.anchorMax = journey.anchorMax;
            copy.pivot = journey.pivot;
            copy.anchoredPosition = journey.anchoredPosition + new Vector2(journey.sizeDelta.x + 14f, 0f);
            copy.sizeDelta = new Vector2(150f, journey.sizeDelta.y);
            TMP_Text label = copy.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == "Label");
            label.text = "Yol";
            label.alignment = TextAlignmentOptions.Center;
            label.margin = Vector4.zero;
            // The copied label was as wide as the button it came from.
            RectTransform words = label.rectTransform;
            words.anchorMin = Vector2.zero;
            words.anchorMax = Vector2.one;
            words.offsetMin = words.offsetMax = Vector2.zero;
            var open = copy.GetComponent<Button>();
            open.onClick = new Button.ButtonClickedEvent();
            F.Set(top.gameObject.AddComponent<ChapterMap>(), "entrance", entrance, "open", open, "back", back, "menu", menu, "page", page.gameObject, "cards", cards);
            EditorSceneManager.MarkSceneDirty(scene);
            return "map ok, saved " + EditorSceneManager.SaveScene(scene) + ", journey " + journey.anchoredPosition + journey.sizeDelta + ", quit clicks " + open.onClick.GetPersistentEventCount();
        }
    }
}
