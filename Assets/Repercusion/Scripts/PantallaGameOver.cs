using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Repercusion
{
    // Pantalla de game over que se arma sola en tiempo de ejecución.
    public static class PantallaGameOver
    {
        public static bool Visible { get; private set; }

        public static void Mostrar(string titulo, string subtitulo)
        {
            if (Visible) return;
            Visible = true;
            Time.timeScale = 0f;

            GameObject canvasGO = new GameObject("GameOverCanvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            GameObject fondo = Hijo("Background", canvasGO.transform);
            Estirar(fondo);
            fondo.AddComponent<UnityEngine.UI.Image>().color = new Color(0.02f, 0.02f, 0.02f, 0.92f);

            TMP_FontAsset fuente = null;
            foreach (TMP_Text t in Object.FindObjectsByType<TMP_Text>())
                if (t.font != null) { fuente = t.font; break; }

            Texto(canvasGO.transform, "Title", titulo, 96, new Color(0.85f, 0.15f, 0.15f), 90, fuente);
            Texto(canvasGO.transform, "Subtitle", subtitulo, 40, new Color(0.8f, 0.8f, 0.8f), -10, fuente);

            GameObject boton = Hijo("RetryButton", canvasGO.transform);
            RectTransform rb = boton.GetComponent<RectTransform>();
            rb.anchorMin = rb.anchorMax = new Vector2(0.5f, 0.5f);
            rb.sizeDelta = new Vector2(420, 100);
            rb.anchoredPosition = new Vector2(0, -150);
            UnityEngine.UI.Image img = boton.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.15f, 0.15f, 0.15f, 1f);
            UnityEngine.UI.Button b = boton.AddComponent<UnityEngine.UI.Button>();
            b.onClick.AddListener(() => { Visible = false; CorduraSala.Reintentar(); });
            TextMeshProUGUI tb = Texto(boton.transform, "Label", "Reintentar", 48, Color.white, 0, fuente);
            Estirar(tb.gameObject);
            EventSystem.current?.SetSelectedGameObject(boton);
        }

        private static GameObject Hijo(string n, Transform p)
        {
            GameObject g = new GameObject(n, typeof(RectTransform));
            g.transform.SetParent(p, false);
            return g;
        }

        private static void Estirar(GameObject g)
        {
            RectTransform r = g.GetComponent<RectTransform>();
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI Texto(Transform p, string n, string s, float tam, Color c, float y, TMP_FontAsset f)
        {
            GameObject g = Hijo(n, p);
            RectTransform r = g.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(1600, 140);
            r.anchoredPosition = new Vector2(0, y);
            TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
            if (f != null) t.font = f;
            t.text = s; t.fontSize = tam; t.color = c;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }
    }
}
