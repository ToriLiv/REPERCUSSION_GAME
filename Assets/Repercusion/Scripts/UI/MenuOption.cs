using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;

namespace Repercusion
{
    //--menu option like "01  --  JUGAR"
    public class MenuOption : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        [FormerlySerializedAs("numero")] public TMP_Text number;
        [FormerlySerializedAs("texto")] public TMP_Text text;
        [FormerlySerializedAs("linea")] public RectTransform line;

        public Color colorNormal = new Color32(140, 140, 140, 255);
        [FormerlySerializedAs("colorActivo")] public Color activeColor = new Color32(245, 245, 245, 255);
        [FormerlySerializedAs("numeroNormal")] public Color numberNormal = new Color32(107, 107, 107, 255);
        //--hover color: the turquoise of the logo (text, number and line)
        public Color hoverColor = new Color32(90, 235, 240, 255);
        [FormerlySerializedAs("desplazamiento")] public float slide = 84f;
        [FormerlySerializedAs("velocidad")] public float speed = 10f;

        private float textX;
        private float t;
        private bool active;

        private void Awake()
        {
            if (text != null) textX = text.rectTransform.anchoredPosition.x;
            Apply();
        }

        private void OnDisable()
        {
            active = false;
            t = 0f;
            Apply();
        }

        private void Update()
        {
            float goal = active ? 1f : 0f;
            if (Mathf.Approximately(t, goal)) return;
            t = Mathf.MoveTowards(t, goal, Time.unscaledDeltaTime * speed);
            Apply();
        }

        private void Apply()
        {
            float smooth = t * t * (3f - 2f * t);
            if (line != null)
            {
                line.localScale = new Vector3(smooth, 1f, 1f);
                UnityEngine.UI.Graphic g = line.GetComponent<UnityEngine.UI.Graphic>();
                if (g != null) g.color = hoverColor;
            }
            if (text != null)
            {
                Vector2 p = text.rectTransform.anchoredPosition;
                text.rectTransform.anchoredPosition = new Vector2(textX + slide * smooth, p.y);
                text.color = Color.Lerp(colorNormal, hoverColor, smooth);
                text.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
            }
            if (number != null) number.color = Color.Lerp(numberNormal, hoverColor, smooth * 0.8f);
        }

        //--mouse hover = select, so mouse and keyboard
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData) { active = true; }
        public void OnDeselect(BaseEventData eventData) { active = false; }
    }
}
