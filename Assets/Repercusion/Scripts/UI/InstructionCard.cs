using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Repercusion
{
    //--a small dark parchment with the instructions of a moment (a room, the broken key...).
    //--the game pauses while it is open; any key or click closes it ("Entendido").
    //--each card shows once per run: a retry doesn't repeat it
    public class InstructionCard : MonoBehaviour
    {
        private static InstructionCard instance;
        private static readonly HashSet<string> seen = new HashSet<string>();
        private static Sprite paperSprite;

        //--every Play starts clean (the project doesn't reload scripts between plays in the editor)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCards()
        {
            seen.Clear();
            Disabled = false;
            instance = null;
        }

        private CanvasGroup group;
        private TextMeshProUGUI title, body, footer;
        private RectTransform paperRT;
        private int lineCount;
        private float previousScale = 1f;
        private float openFor;   //--real seconds since it opened (the game is paused)
        private bool open;

        //--is a card on screen? (other scripts can wait for it)
        public static bool IsOpen => instance != null && instance.open;
        //--the playtest bot turns the cards off (nobody is there to close them)
        public static bool Disabled;
        //--frame when the last card closed (the pause menu ignores that key press)
        public static int ClosedFrame { get; private set; } = -1;

        //--"Jugar" from the main menu: a new game, so every card can show again
        public static void NewGame() { seen.Clear(); }

        //--id: a name for this card, so it only shows once. lines: one instruction each
        //--returns false if it wasn't shown (already seen this run, or turned off)
        public static bool Show(string id, string cardTitle, params string[] lines)
        {
            return ShowChapter(id, null, cardTitle, lines);
        }

        //--a room card: "CAPÍTULO II" small over the title. It replaces the old chapter banner
        public static bool ShowChapter(string id, string chapter, string cardTitle, params string[] lines)
        {
            if (Disabled || seen.Contains(id)) return false;
            seen.Add(id);
            if (instance == null) Create();
            instance.Open(cardTitle, lines);
            if (!string.IsNullOrEmpty(chapter))
                instance.title.text = "<size=55%><color=#A88C5E>CAPÍTULO " + chapter + "</color></size>\n" + instance.title.text;
            return true;
        }

        private void Open(string cardTitle, string[] lines)
        {
            title.text = cardTitle.ToUpperInvariant();
            body.text = "";
            foreach (string l in lines) body.text += "<color=#F2C46D>•</color>  " + l + "\n";
            lineCount = lines.Length;
            body.maxVisibleLines = 0;   //--the lines appear one by one (see Update)
            footer.text = "";
            previousScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            open = true;
            openFor = 0f;
            group.blocksRaycasts = true;
            GameSounds.Play(GameSounds.Kind.Tile, 0.6f);
        }

        private void Close()
        {
            open = false;
            ClosedFrame = Time.frameCount;
            Time.timeScale = previousScale;
            group.blocksRaycasts = false;
        }

        private void Update()
        {
            //--capped step: the first frames after a room loads can be very long and would skip the animation
            float step = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            group.alpha = Mathf.MoveTowards(group.alpha, open ? 1f : 0f, step * 5f);
            if (!open) return;
            openFor += step;

            //--short entrance: the paper grows a little into place (ease out), then each line shows up after the other
            float grow = Mathf.Clamp01(openFor / 0.35f);
            float eased = 1f - (1f - grow) * (1f - grow) * (1f - grow);
            if (paperRT != null) paperRT.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, eased);
            int visible = Mathf.Clamp(Mathf.FloorToInt((openFor - 0.25f) / 0.18f) + 1, 0, lineCount);
            if (body.maxVisibleLines != visible)
            {
                body.maxVisibleLines = visible;
                if (visible > 0) GameSounds.Play(GameSounds.Kind.Tile, 0.25f);   //--a soft tick per line
            }
            if (InputReader.AnyKey() && visible < lineCount && openFor > 0.3f) { openFor = 0.25f + lineCount * 0.18f; return; }   //--a key shows everything at once
            //--a short wait before it can close (after all the lines are in), so a key held while walking doesn't skip it
            if (openFor < 0.45f + lineCount * 0.18f) return;
            footer.text = "ENTENDIDO  —  cualquier tecla";
            if (InputReader.AnyKey()) Close();
        }

        private static void Create()
        {
            GameObject root = new GameObject("InstructionCard");
            DontDestroyOnLoad(root);
            Canvas c = root.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 400;   //--over the HUD and the quote scroll
            CanvasScaler cs = root.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = GameSettings.UIReference;
            cs.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            instance = root.AddComponent<InstructionCard>();
            instance.group = root.AddComponent<CanvasGroup>();
            instance.group.alpha = 0f;
            instance.group.blocksRaycasts = false;

            //--the game behind darkens a bit
            GameObject dim = new GameObject("Dim", typeof(RectTransform));
            dim.transform.SetParent(root.transform, false);
            RectTransform rd = dim.GetComponent<RectTransform>();
            rd.anchorMin = Vector2.zero; rd.anchorMax = Vector2.one; rd.offsetMin = rd.offsetMax = Vector2.zero;
            dim.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

            //--the parchment
            GameObject paper = new GameObject("Paper", typeof(RectTransform));
            paper.transform.SetParent(root.transform, false);
            RectTransform rp = paper.GetComponent<RectTransform>();
            rp.anchorMin = rp.anchorMax = new Vector2(0.5f, 0.5f);
            rp.sizeDelta = new Vector2(980f, 480f);
            Image img = paper.AddComponent<Image>();
            instance.paperRT = rp;
            img.sprite = Paper();
            img.type = Image.Type.Sliced;

            TMP_FontAsset font = GameFont();
            instance.title = MakeText(paper.transform, "Title", font, 40f, new Color(0.95f, 0.77f, 0.43f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(880f, 100f), TextAlignmentOptions.Center);
            instance.title.enableAutoSizing = true;
            instance.title.fontSizeMin = 26f;
            instance.title.fontSizeMax = 40f;
            instance.body = MakeText(paper.transform, "Body", font, 30f, new Color(0.96f, 0.93f, 0.88f), new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(840f, 250f), TextAlignmentOptions.Left);
            instance.body.lineSpacing = 18f;
            instance.body.enableAutoSizing = true;
            instance.body.fontSizeMin = 20f;
            instance.body.fontSizeMax = 30f;
            instance.footer = MakeText(paper.transform, "Footer", font, 22f, new Color(0.7f, 0.68f, 0.64f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(880f, 40f), TextAlignmentOptions.Center);
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name, TMP_FontAsset font, float size, Color color,
                                                Vector2 anchor, Vector2 position, Vector2 box, TextAlignmentOptions align)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            RectTransform r = g.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = new Vector2(0.5f, anchor.y);
            r.anchoredPosition = position;
            r.sizeDelta = box;
            TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        //--same font as the game messages
        private static TMP_FontAsset GameFont()
        {
            GameObject message = GameObject.Find("Message");
            TMP_Text reference = message != null ? message.GetComponentInChildren<TMP_Text>(true) : null;
            return reference != null ? reference.font : null;
        }

        //--dark paper with a thin gold frame (made in code, like the quote scroll)
        private static Sprite Paper()
        {
            if (paperSprite != null) return paperSprite;
            const int S = 64, B = 6;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color paper = new Color(0.05f, 0.04f, 0.03f, 0.96f), gold = new Color(0.95f, 0.72f, 0.38f, 1f);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    tex.SetPixel(x, y, edge == 2 ? gold : edge < 2 ? Color.clear : paper);
                }
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            paperSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(B, B, B, B));
            return paperSprite;
        }
    }
}
