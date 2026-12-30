using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;

namespace Repercusion
{
    //--mouse hover or keyboard select
    public class AnimatedButton : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        [FormerlySerializedAs("escala")] public float scale = 1.05f;
        [FormerlySerializedAs("velocidad")] public float speed = 12f;

        [Header("Color inversion")]
        [FormerlySerializedAs("imagen")] public UnityEngine.UI.Image image;
        public Sprite spriteNormal;
        [FormerlySerializedAs("spriteActivo")] public Sprite activeSprite;
        [FormerlySerializedAs("texto")] public TMPro.TMP_Text text;
        [FormerlySerializedAs("textoNormal")] public Color normalText = Color.white;
        [FormerlySerializedAs("textoActivo")] public Color activeText = Color.black;

        private Vector3 baseScale = Vector3.one;
        private bool active;

        private void Awake()
        {
            baseScale = transform.localScale;
            Apply();
        }

        private void OnDisable()
        {
            active = false;
            transform.localScale = baseScale;
            Apply();
        }

        private void Update()
        {
            Vector3 goal = active ? baseScale * scale : baseScale;
            transform.localScale = Vector3.Lerp(transform.localScale, goal, Time.unscaledDeltaTime * speed);
        }

        //--mouse hover = select, so mouse and keyboard
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData) { active = true; Apply(); }
        public void OnDeselect(BaseEventData eventData) { active = false; Apply(); }

        private void Apply()
        {
            if (image != null && spriteNormal != null && activeSprite != null)
                image.sprite = active ? activeSprite : spriteNormal;
            if (text != null) text.color = active ? activeText : normalText;
        }
    }
}
