using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--fullscreen panel to read tablets
    public class ReadingPanel : MonoBehaviour
    {
        [FormerlySerializedAs("grupo")] public CanvasGroup group;
        [FormerlySerializedAs("titulo")] public TMP_Text title;
        [FormerlySerializedAs("texto")] public TMP_Text text;
        [FormerlySerializedAs("simbolos")] public UnityEngine.UI.Image[] symbols;
        [FormerlySerializedAs("letrasPorSegundo")] public float lettersPerSecond = 70f;
        [FormerlySerializedAs("cierreAutomatico")] public float autoClose = 15f;
        [FormerlySerializedAs("pie")] public TMP_Text foot;

        public static bool IsOpen { get; private set; }
        public static int LastClose { get; private set; } = -1;

        private static ReadingPanel instance;
        private float previousScale = 1f;
        private int openThisFrame;
        private float openTime;

        private void Awake()
        {
            instance = this;
            IsOpen = false;
            if (group != null)
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                if (IsOpen) Time.timeScale = 1f;
                IsOpen = false;
            }
        }

        public static void Open(HintTablet t)
        {
            if (instance == null) { GameManager.Message(t.text, 9f); return; }
            instance.Show(t);
        }

        private void Show(HintTablet t)
        {
            if (title != null) title.text = t.title.ToUpperInvariant();
            if (text != null)
            {
                text.text = t.text;
                text.maxVisibleCharacters = 0;
            }
            for (int i = 0; symbols != null && i < symbols.Length; i++)
            {
                bool any = t.symbols != null && i < t.symbols.Length && t.symbols[i] != null;
                symbols[i].gameObject.SetActive(any);
                if (any) symbols[i].sprite = t.symbols[i];
            }
            previousScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            IsOpen = true;
            openThisFrame = Time.frameCount;
            openTime = 0f;
            if (group != null) group.blocksRaycasts = true;
            GameSounds.Play(GameSounds.Kind.Tile, 0.6f);
        }

        private void Close()
        {
            IsOpen = false;
            LastClose = Time.frameCount;
            Time.timeScale = previousScale;
            if (group != null) group.blocksRaycasts = false;
        }

        private void Update()
        {
            if (group != null)
                group.alpha = Mathf.MoveTowards(group.alpha, IsOpen ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (!IsOpen) return;

            openTime += Time.unscaledDeltaTime;
            if (text != null) text.maxVisibleCharacters = Mathf.FloorToInt(openTime * lettersPerSecond);

            float left = autoClose - openTime;
            if (foot != null) foot.text = "CUALQUIER TECLA  —  CERRAR    ·    " + Mathf.CeilToInt(Mathf.Max(0f, left));
            if (left <= 0f) { Close(); return; }

            if (Time.frameCount > openThisFrame + 1 && openTime > 0.4f && InputReader.AnyKey())
            {
                //--first tap: finish typing
                if (text != null && text.maxVisibleCharacters < text.text.Length)
                    openTime = Mathf.Max(openTime, text.text.Length / lettersPerSecond);
                else
                    Close();
            }
        }
    }
}
