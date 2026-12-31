using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Repercusion
{
    //--game over screen built at runtime
    public static class GameOverScreen
    {
        public static bool Visible { get; private set; }

        public static void Hide() { Visible = false; }

        //--Play mode can start without reloading scripts: a screen left open last time must not block this one
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart() { Visible = false; }

        public static void Show(string title, string subtitle, string hint = null)
        {
            if (Visible) return;
            Visible = true;
            Time.timeScale = 0f;
            QuoteScroll.HideNow();   //--no quote left on top of the screen

            GameObject canvasGO = new GameObject("GameOverCanvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = GameSettings.UIReference;
            cs.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            GameObject background = Child("Background", canvasGO.transform);
            Stretch(background);
            background.AddComponent<UnityEngine.UI.Image>().color = new Color(0.02f, 0.02f, 0.02f, 1f);

            TMP_FontAsset source = null;
            //--same font as the rest of the game (Cormorant), the first one found as backup
            foreach (TMP_FontAsset f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                if (f != null && f.name.Contains("Cormorant")) { source = f; break; }
            if (source == null)
                foreach (TMP_Text t in Object.FindObjectsByType<TMP_Text>())
                    if (t.font != null) { source = t.font; break; }

            Frame(canvasGO.transform, new Color(0.45f, 0.48f, 0.55f, 0.5f));
            Illustration(canvasGO.transform, "end_defeat", 300f);
            MakeText(canvasGO.transform, "Title", title, 96, new Color(0.85f, 0.15f, 0.15f), 90, source);
            MakeText(canvasGO.transform, "Subtitle", subtitle, 40, new Color(0.8f, 0.8f, 0.8f), -10, source);
            if (!string.IsNullOrEmpty(hint)) MakeText(canvasGO.transform, "Hint", "Pista: " + hint, 30, new Color(0.95f, 0.75f, 0.4f), -70, source);

            GameObject button = Child("RetryButton", canvasGO.transform);
            RectTransform rb = button.GetComponent<RectTransform>();
            rb.anchorMin = rb.anchorMax = new Vector2(0.5f, 0.5f);
            rb.sizeDelta = new Vector2(420, 100);
            rb.anchoredPosition = new Vector2(0, -170 + textY);
            UnityEngine.UI.Image img = button.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.15f, 0.15f, 0.15f, 1f);
            UnityEngine.UI.Button b = button.AddComponent<UnityEngine.UI.Button>();
            b.onClick.AddListener(() => { Visible = false; RoomSanity.Retry(); });
            TextMeshProUGUI tb = MakeText(button.transform, "Label", "Reintentar", 48, Color.white, 0, source);
            Stretch(tb.gameObject);
            EventSystem.current?.SetSelectedGameObject(button);
            //--esc goes back to the main menu
            //--bottom-right corner, inside the frame: never crosses the line or the button, whatever the window size
            TextMeshProUGUI menuHint = MakeText(canvasGO.transform, "MenuHint", "<size=80%>[ESC]</size>  Menú principal", 26, new Color(0.6f, 0.6f, 0.62f), 0, source);
            RectTransform mh = menuHint.rectTransform;
            mh.anchorMin = mh.anchorMax = mh.pivot = new Vector2(1f, 0f);
            mh.sizeDelta = new Vector2(400f, 40f);
            mh.anchoredPosition = new Vector2(-70f, 62f);
            menuHint.alignment = TextAlignmentOptions.Right;
            canvasGO.AddComponent<GameOverKeys>();
        }

        //--her drawing on top; texts move down under it
        private static float textY;
        private static void Illustration(Transform p, string file, float height)
        {
            Texture2D tex = Resources.Load<Texture2D>("Ilustraciones/" + file);
            textY = tex != null ? -120f : 0f;
            if (tex == null) return;
            GameObject g = Child("Illustration", p);
            RectTransform r = g.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(height * tex.width / tex.height, height);
            r.anchoredPosition = new Vector2(0f, 235f);
            UnityEngine.UI.Image img = g.AddComponent<UnityEngine.UI.Image>();
            img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        //--thin frame around the screen
        private static void Frame(Transform p, Color c)
        {
            Vector2[] mins = { new Vector2(0, 1), new Vector2(0, 0), new Vector2(0, 0), new Vector2(1, 0) };
            Vector2[] maxs = { new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            for (int i = 0; i < 4; i++)
            {
                RectTransform r = Child("FrameLine", p).GetComponent<RectTransform>();
                r.anchorMin = mins[i]; r.anchorMax = maxs[i];
                bool flat = i < 2;
                float inset = 48f;
                r.sizeDelta = flat ? new Vector2(-inset * 2f, 2f) : new Vector2(2f, -inset * 2f);
                r.anchoredPosition = flat ? new Vector2(0, i == 0 ? -inset : inset) : new Vector2(i == 2 ? inset : -inset, 0);
                UnityEngine.UI.Image img = r.gameObject.AddComponent<UnityEngine.UI.Image>();
                img.color = c;
                img.raycastTarget = false;
            }
        }

        private static GameObject Child(string n, Transform p)
        {
            GameObject g = new GameObject(n, typeof(RectTransform));
            g.transform.SetParent(p, false);
            return g;
        }

        private static void Stretch(GameObject g)
        {
            RectTransform r = g.GetComponent<RectTransform>();
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI MakeText(Transform p, string n, string s, float size, Color c, float y, TMP_FontAsset f)
        {
            GameObject g = Child(n, p);
            RectTransform r = g.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(1600, 140);
            r.anchoredPosition = new Vector2(0, y + textY);
            TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
            if (f != null) t.font = f;
            t.text = s; t.fontSize = size; t.color = c;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }
    }

    //--listens for esc while the game over screen is up
    public class GameOverKeys : MonoBehaviour
    {
        private void Update()
        {
            if (!InputReader.KeyDown(KeyCode.Escape)) return;
            Time.timeScale = 1f;
            GameOverScreen.Hide();
            Checkpoint.Forget();
            UnityEngine.SceneManagement.SceneManager.LoadScene("MenuPrincipal");
        }
    }
}
