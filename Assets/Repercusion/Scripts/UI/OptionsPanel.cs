using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Repercusion
{
    //--options window built in code: general volume, music, fullscreen. Opened from the main menu and the pause menu
    public class OptionsPanel : MonoBehaviour
    {
        public static bool Open { get; private set; }
        private static OptionsPanel current;

        //--Play mode can start without reloading scripts: never start "open"
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart() { Open = false; current = null; }
        private GameObject returnTo;
        private Slider first;
        private float previousTimeScale = 1f;

        public static void Show()
        {
            if (current != null) return;
            GameObject go = new GameObject("OptionsCanvas");
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 500;
            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = GameSettings.UIReference;
            cs.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            current = go.AddComponent<OptionsPanel>();
            current.returnTo = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            current.Build();
            //--the game stays frozen while the options are open
            current.previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            Open = true;
        }

        private static TMP_FontAsset Font()
        {
            foreach (TMP_FontAsset f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                if (f != null && f.name.Contains("Cormorant")) return f;
            return null;
        }

        private RectTransform Box(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            RectTransform r = g.GetComponent<RectTransform>();
            r.sizeDelta = size; r.anchoredPosition = pos;
            return r;
        }

        private TextMeshProUGUI Text(string s, Transform parent, float size, Vector2 pos, TMP_FontAsset font, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            TextMeshProUGUI t = Box("Text", parent, new Vector2(700, size * 1.5f), pos).gameObject.AddComponent<TextMeshProUGUI>();
            t.text = s; t.fontSize = size; t.alignment = align; t.color = new Color(0.9f, 0.88f, 0.84f);
            if (font != null) t.font = font;
            return t;
        }

        private void Build()
        {
            TMP_FontAsset font = Font();
            Image dim = Box("Dim", transform, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            RectTransform dr = dim.rectTransform; dr.anchorMin = Vector2.zero; dr.anchorMax = Vector2.one; dr.offsetMin = dr.offsetMax = Vector2.zero;
            //--solid black background so the options read clearly over the game
            dim.color = new Color(0f, 0f, 0f, 1f);

            RectTransform panel = Box("Panel", transform, new Vector2(760, 620), Vector2.zero);
            Text("Opciones", panel, 64, new Vector2(0, 240), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Italic;

            first = Row("Volumen general", panel, 130, GameSettings.Master, v => GameSettings.Master = v, font);
            Row("Música", panel, 40, GameSettings.Music, v => GameSettings.Music = v, font);
            Row("Brillo", panel, -50, GameSettings.Brightness, v => GameSettings.Brightness = v, font);

            //--fullscreen toggle as a text button
            Button full = Button(Screen.fullScreen ? "Pantalla completa: sí" : "Pantalla completa: no", panel, new Vector2(0, -150), font, out TextMeshProUGUI fullLabel);
            full.onClick.AddListener(() =>
            {
                Screen.fullScreen = !Screen.fullScreen;
                fullLabel.text = !Screen.fullScreen ? "Pantalla completa: sí" : "Pantalla completa: no";
            });
            Button(" Volver ", panel, new Vector2(0, -240), font, out _).onClick.AddListener(Close);

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private Slider Row(string label, Transform parent, float y, float value, System.Action<float> set, TMP_FontAsset font)
        {
            Text(label, parent, 34, new Vector2(-40, y), font);
            GameObject s = DefaultControls.CreateSlider(new DefaultControls.Resources());
            s.transform.SetParent(parent, false);
            RectTransform r = s.GetComponent<RectTransform>();
            r.sizeDelta = new Vector2(300, 24); r.anchoredPosition = new Vector2(190, y);
            Slider sl = s.GetComponent<Slider>();
            sl.value = value;
            sl.onValueChanged.AddListener(v => set(v));
            foreach (Image img in s.GetComponentsInChildren<Image>()) img.color = img.name == "Fill" ? new Color(0.85f, 0.75f, 0.55f) : new Color(0.35f, 0.35f, 0.38f);
            return sl;
        }

        private Button Button(string label, Transform parent, Vector2 pos, TMP_FontAsset font, out TextMeshProUGUI text)
        {
            RectTransform r = Box("Button", parent, new Vector2(460, 64), pos);
            Image img = r.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.06f);
            Button b = r.gameObject.AddComponent<Button>();
            ColorBlock cb = b.colors; cb.highlightedColor = new Color(1f, 1f, 1f, 3f); cb.selectedColor = new Color(1f, 1f, 1f, 3f); b.colors = cb;
            text = Text(label, r, 34, Vector2.zero, font, TextAlignmentOptions.Center);
            text.rectTransform.sizeDelta = r.sizeDelta;
            return b;
        }

        private void Update()
        {
            if (InputReader.KeyDown(KeyCode.Escape)) Close();
        }

        private void Close()
        {
            PlayerPrefs.Save();
            Open = false;
            Time.timeScale = previousTimeScale;
            current = null;
            if (EventSystem.current != null && returnTo != null) EventSystem.current.SetSelectedGameObject(returnTo);
            Destroy(gameObject);
        }
    }
}
