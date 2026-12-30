using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--stone tablet with a hint
    public class HintTablet : MonoBehaviour
    {
        [FormerlySerializedAs("titulo")] public string title = "Tablilla de piedra";
        [TextArea(3, 8)] [FormerlySerializedAs("texto")] public string text;
        [Tooltip("Symbols under the text (optional)")]
        [FormerlySerializedAs("simbolos")] public Sprite[] symbols;
        public float radio = 2.5f;
        [Tooltip("How fast the floating text fades in and out")]
        [FormerlySerializedAs("velocidadFundido")] public float fadeSpeed = 3f;

        [Header("Parts")]
        [FormerlySerializedAs("marcador")] public GameObject marker;
        [Tooltip("Floating text over the tablet (shows the riddle when close)")]
        [FormerlySerializedAs("aviso")] public GameObject prompt;

        public static HintTablet Nearest { get; private set; }

        private bool read;
        public bool Read => read;
        private Vector3 markerBase;
        private TMP_Text promptText;
        private Color warningColor;
        private float alpha;

        private void Start()
        {
            if (marker != null) markerBase = marker.transform.localPosition;
            if (prompt != null)
            {
                promptText = prompt.GetComponent<TMP_Text>();
                if (promptText != null)
                {
                    promptText.text = text;
                    warningColor = promptText.color;
                }
                prompt.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (Nearest == this) Nearest = null;
        }

        private void Update()
        {
            bool near = false;
            EcoLight player = EcoLight.Player;
            if (player != null)
            {
                FootMarker p = player.GetComponent<FootMarker>();
                Vector2 feet = p != null ? p.FeetPoint : (Vector2)player.transform.position;
                near = Vector2.Distance(feet, (Vector2)transform.position + Vector2.down * 0.8f) < radio;
            }
            if (near) Nearest = this;
            else if (Nearest == this) Nearest = null;

            if (marker != null)
            {
                marker.SetActive(!read);
                marker.transform.localPosition = markerBase + Vector3.up * (Mathf.Sin(Time.unscaledTime * 2.5f) * 0.12f);
            }

            //--first time: the big panel
            if (near && !read && !ReadingPanel.IsOpen && Time.timeScale > 0f &&
                Time.frameCount != ReadingPanel.LastClose)
            {
                read = true;
                ReadingPanel.Open(this);
            }

            //--after: the riddle floats over the tablet while you are
            bool show = near && read && !ReadingPanel.IsOpen;
            alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
            if (prompt != null)
            {
                prompt.SetActive(alpha > 0.01f);
                if (promptText != null)
                    promptText.color = new Color(warningColor.r, warningColor.g, warningColor.b, warningColor.a * alpha);
            }
        }
    }
}
