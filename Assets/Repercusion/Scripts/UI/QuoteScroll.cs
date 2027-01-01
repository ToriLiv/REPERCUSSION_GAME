using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Repercusion
{
    //--shows a quote on a scroll that appears
    public class QuoteScroll : MonoBehaviour
    {
        private static QuoteScroll instance;
        private static Sprite scrollSprite;

        private CanvasGroup group;
        private TextMeshProUGUI text;
        private Coroutine current;

        //--is there a quote on screen now?
        public static bool Visible => instance != null && instance.current != null;

        //--hides the quote right away (game over and ending screens)
        public static void HideNow()
        {
            if (instance == null) return;
            if (instance.current != null) instance.StopCoroutine(instance.current);
            instance.current = null;
            instance.group.alpha = 0f;
        }

        public static void Show(string quote, float duration = 4.5f)
        {
            if (instance == null) Create();
            if (instance.current != null) instance.StopCoroutine(instance.current);
            instance.text.text = quote;
            instance.current = instance.StartCoroutine(instance.Cycle(duration));
        }

        private IEnumerator Cycle(float duration)
        {
            //--never on top of an instruction card: it waits until the card is closed
            while (InstructionCard.IsOpen) { group.alpha = 0f; yield return null; }
            for (float t = group.alpha; t < 1f; t += Time.unscaledDeltaTime / 0.35f) { group.alpha = t; yield return null; }
            group.alpha = 1f;
            yield return new WaitForSecondsRealtime(duration);
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.6f) { group.alpha = t; yield return null; }
            group.alpha = 0f;
            current = null;
        }

        private static void Create()
        {
            GameObject root = new GameObject("QuoteParchment");
            Canvas c = root.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 300;
            CanvasScaler cs = root.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = GameSettings.UIReference;
            cs.matchWidthOrHeight = 0.5f;

            instance = root.AddComponent<QuoteScroll>();
            instance.group = root.AddComponent<CanvasGroup>();
            instance.group.alpha = 0f;
            instance.group.blocksRaycasts = false;
            instance.group.interactable = false;

            GameObject paper = new GameObject("Parchment", typeof(RectTransform));
            paper.transform.SetParent(root.transform, false);
            RectTransform rp = paper.GetComponent<RectTransform>();
            rp.anchorMin = rp.anchorMax = new Vector2(0.5f, 0.2f);   //--bottom: doesn't overlap messages
            rp.sizeDelta = new Vector2(1500f, 120f);
            Image img = paper.AddComponent<Image>();
            img.sprite = Scroll();
            img.raycastTarget = false;

            GameObject tx = new GameObject("Quote", typeof(RectTransform));
            tx.transform.SetParent(paper.transform, false);
            RectTransform rt = tx.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(220f, 18f); rt.offsetMax = new Vector2(-220f, -18f);
            instance.text = tx.AddComponent<TextMeshProUGUI>();
            //--same font as game messages
            GameObject message = GameObject.Find("Message");
            if (message == null) message = GameObject.Find("Mensaje");
            TMP_Text reference = message != null ? message.GetComponentInChildren<TMP_Text>(true) : null;
            if (reference == null)
            {
                GameObject label = GameObject.Find("LightLabel");
                reference = label != null ? label.GetComponent<TMP_Text>() : null;
            }
            if (reference != null) instance.text.font = reference.font;
            instance.text.fontSize = 36f;
            instance.text.enableAutoSizing = true;
            instance.text.fontSizeMin = 22f;
            instance.text.fontSizeMax = 36f;
            instance.text.alignment = TextAlignmentOptions.Center;
            instance.text.color = new Color(1f, 0.9f, 0.74f);
            instance.text.characterSpacing = 0f;
            if (reference != null) instance.text.fontStyle = reference.fontStyle;
            instance.text.raycastTarget = false;
        }

        //--dark band fading to the sides, with two
        //--shared: the in-game messages (HUD) use the same band
        public static Sprite Scroll()
        {
            if (scrollSprite != null) return scrollSprite;
            int w = 768, h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color line = new Color(0.95f, 0.68f, 0.35f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float sides = Mathf.SmoothStep(0f, 1f, Mathf.Min(u, 1f - u) / 0.28f);
                    Color col = new Color(0.03f, 0.022f, 0.015f, Mathf.Clamp01(sides * 1.4f));
                    bool isLine = y == 4 || y == 5 || y == h - 5 || y == h - 6;
                    if (isLine)
                    {
                        float glow = Mathf.SmoothStep(0f, 1f, Mathf.Min(u, 1f - u) / 0.4f);
                        col = Color.Lerp(col, new Color(line.r, line.g, line.b, 1f), 0.85f * glow);
                        col.a = Mathf.Max(col.a, 0.9f * glow);
                    }
                    tex.SetPixel(x, y, col);
                }
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            scrollSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return scrollSprite;
        }
    }
}
