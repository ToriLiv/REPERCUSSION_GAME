using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Repercusion
{
    // Muestra una frase sobre un pergamino que aparece y se desvanece.
    public class PergaminoFrase : MonoBehaviour
    {
        private static PergaminoFrase instancia;
        private static Sprite spritePergamino;

        private CanvasGroup grupo;
        private TextMeshProUGUI texto;
        private Coroutine actual;

        // ¿Hay una frase en pantalla ahora?
        public static bool Visible => instancia != null && instancia.actual != null;

        public static void Mostrar(string frase, float duracion = 4.5f)
        {
            if (instancia == null) Crear();
            if (instancia.actual != null) instancia.StopCoroutine(instancia.actual);
            instancia.texto.text = frase;
            instancia.actual = instancia.StartCoroutine(instancia.Ciclo(duracion));
        }

        private IEnumerator Ciclo(float duracion)
        {
            for (float t = grupo.alpha; t < 1f; t += Time.unscaledDeltaTime / 0.35f) { grupo.alpha = t; yield return null; }
            grupo.alpha = 1f;
            yield return new WaitForSecondsRealtime(duracion);
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.6f) { grupo.alpha = t; yield return null; }
            grupo.alpha = 0f;
            actual = null;
        }

        private static void Crear()
        {
            GameObject raiz = new GameObject("QuoteParchment");
            Canvas c = raiz.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 300;
            CanvasScaler cs = raiz.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            instancia = raiz.AddComponent<PergaminoFrase>();
            instancia.grupo = raiz.AddComponent<CanvasGroup>();
            instancia.grupo.alpha = 0f;
            instancia.grupo.blocksRaycasts = false;
            instancia.grupo.interactable = false;

            GameObject papel = new GameObject("Parchment", typeof(RectTransform));
            papel.transform.SetParent(raiz.transform, false);
            RectTransform rp = papel.GetComponent<RectTransform>();
            rp.anchorMin = rp.anchorMax = new Vector2(0.5f, 0.2f);   // abajo: no choca con los mensajes de arriba
            rp.sizeDelta = new Vector2(1500f, 120f);
            Image img = papel.AddComponent<Image>();
            img.sprite = Pergamino();
            img.raycastTarget = false;

            GameObject tx = new GameObject("Quote", typeof(RectTransform));
            tx.transform.SetParent(papel.transform, false);
            RectTransform rt = tx.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(220f, 18f); rt.offsetMax = new Vector2(-220f, -18f);
            instancia.texto = tx.AddComponent<TextMeshProUGUI>();
            // Misma letra que los mensajes del juego
            GameObject mensaje = GameObject.Find("Message");
            if (mensaje == null) mensaje = GameObject.Find("Mensaje");
            TMP_Text referencia = mensaje != null ? mensaje.GetComponentInChildren<TMP_Text>(true) : null;
            if (referencia == null)
            {
                GameObject etiqueta = GameObject.Find("LightLabel");
                referencia = etiqueta != null ? etiqueta.GetComponent<TMP_Text>() : null;
            }
            if (referencia != null) instancia.texto.font = referencia.font;
            instancia.texto.fontSize = 36f;
            instancia.texto.enableAutoSizing = true;
            instancia.texto.fontSizeMin = 22f;
            instancia.texto.fontSizeMax = 36f;
            instancia.texto.alignment = TextAlignmentOptions.Center;
            instancia.texto.color = new Color(1f, 0.9f, 0.74f);
            instancia.texto.characterSpacing = 0f;
            if (referencia != null) instancia.texto.fontStyle = referencia.fontStyle;
            instancia.texto.raycastTarget = false;
        }

        // Franja oscura que se desvanece hacia los lados, con dos líneas finas color brasa
        // arriba y abajo (va con la estética oscura del juego)
        private static Sprite Pergamino()
        {
            if (spritePergamino != null) return spritePergamino;
            int w = 768, h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color linea = new Color(0.95f, 0.68f, 0.35f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float lados = Mathf.SmoothStep(0f, 1f, Mathf.Min(u, 1f - u) / 0.28f);
                    Color col = new Color(0.03f, 0.022f, 0.015f, Mathf.Clamp01(lados * 1.4f));
                    bool esLinea = y == 4 || y == 5 || y == h - 5 || y == h - 6;
                    if (esLinea)
                    {
                        float brillo = Mathf.SmoothStep(0f, 1f, Mathf.Min(u, 1f - u) / 0.4f);
                        col = Color.Lerp(col, new Color(linea.r, linea.g, linea.b, 1f), 0.85f * brillo);
                        col.a = Mathf.Max(col.a, 0.9f * brillo);
                    }
                    tex.SetPixel(x, y, col);
                }
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            spritePergamino = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return spritePergamino;
        }
    }
}
