using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Repercusion
{
    //--demo end screen
    public class EndScreen : MonoBehaviour
    {
        public static bool Visible { get; private set; }
        private string scene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart() { Visible = false; }

        public static void Show(string menuScene)
        {
            if (Visible) return;
            Visible = true;
            GameObject go = new GameObject("EndingCanvas");
            EndScreen p = go.AddComponent<EndScreen>();
            p.scene = menuScene;
            p.StartCoroutine(p.Animate());
        }

        private IEnumerator Animate()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            CanvasScaler cs = gameObject.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            TMP_FontAsset source = null;
            //--always Cormorant (the first text found was random and sometimes gave another font)
            foreach (TMP_FontAsset f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                if (f != null && f.name.Contains("Cormorant")) { source = f; break; }
            if (source == null)
                foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
                    if (t.font != null) { source = t.font; break; }

            GameObject backgroundGO = Child("Background", transform); Stretch(backgroundGO);
            Image background = backgroundGO.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0f);

            CanvasGroup group = Child("Content", transform).AddComponent<CanvasGroup>();
            Stretch(group.gameObject);
            group.alpha = 0f; group.interactable = false;
            Frame(group.transform, new Color(0.35f, 0.22f, 0.12f, 0.45f));
            Illustration(group.transform, "end_victory", 300f);
            MakeText(group.transform, "Title", "Escapaste", 110, new Color(0.35f, 0.22f, 0.12f), 170, source);
            MakeText(group.transform, "Subtitle", "Por primera vez, Eco no miró atrás.\nEl único lugar del que nadie puede huir era ella misma.\nPero los ecos de lo que pudo haber sido aún la esperan.", 34, new Color(0.3f, 0.27f, 0.25f), 50, source);
            int m = RunStats.Deaths;
            MakeText(group.transform, "Stats", "Tiempo  " + RunStats.FormattedTime() + "      Caídas  " + m, 32, new Color(0.42f, 0.32f, 0.22f), -40, source);
            MakeText(group.transform, "DemoEnd", "— Fin de la demo —", 30, new Color(0.5f, 0.45f, 0.4f), -110, source);
            //--music license asks for this credit
            MakeText(group.transform, "MusicCredit", "Música: Kevin MacLeod (incompetech.com) · CC BY 4.0\nSonidos: Freesound (CC0)", 22, new Color(0.5f, 0.45f, 0.4f), -300, source);

            GameObject button = Child("MenuButton", group.transform);
            RectTransform rb = button.GetComponent<RectTransform>();
            rb.anchorMin = rb.anchorMax = new Vector2(0.5f, 0.5f);
            rb.sizeDelta = new Vector2(460, 100);
            rb.anchoredPosition = new Vector2(0, -200 + textY);
            button.AddComponent<Image>().color = new Color(0.3f, 0.22f, 0.15f, 1f);
            Button b = button.AddComponent<Button>();
            b.onClick.AddListener(BackToMenu);
            TextMeshProUGUI tb = MakeText(button.transform, "Label", "Volver al menú", 46, Color.white, 0, source);
            Stretch(tb.gameObject);

            //--1) fade to black
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 2.2f)
            {
                background.color = new Color(1f, 0.97f, 0.9f, t * t);
                yield return null;
            }
            background.color = new Color(1f, 0.97f, 0.9f, 1f);
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(0.5f);
            //--2) texts appear
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.5f)
            {
                group.alpha = t;
                yield return null;
            }
            group.alpha = 1f; group.interactable = true;
            EventSystem.current?.SetSelectedGameObject(button);
        }

        private void BackToMenu()
        {
            Time.timeScale = 1f;
            Visible = false;
            Checkpoint.Forget();
            if (!string.IsNullOrEmpty(scene) && Application.CanStreamedLevelBeLoaded(scene))
                UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        //--her drawing on top; texts move down under it
        private static float textY;
        private static void Illustration(Transform p, string file, float height)
        {
            Texture2D tex = Resources.Load<Texture2D>("Ilustraciones/" + file);
            textY = tex != null ? -100f : 0f;
            if (tex == null) return;
            GameObject g = Child("Illustration", p);
            RectTransform r = g.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(height * tex.width / tex.height, height);
            r.anchoredPosition = new Vector2(0f, 290f);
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
            r.sizeDelta = new Vector2(1600, 160);
            r.anchoredPosition = new Vector2(0, y + textY);
            TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
            if (f != null) t.font = f;
            t.text = s; t.fontSize = size; t.color = c;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }
    }
}
