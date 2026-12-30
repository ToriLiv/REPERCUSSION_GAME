using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--bar that jumps randomly inside its parent
    [RequireComponent(typeof(UnityEngine.UI.Image))]
    public class GlitchUI : MonoBehaviour
    {
        [FormerlySerializedAs("anchoRango")] public Vector2 rangeWidth = new Vector2(120f, 520f);
        [FormerlySerializedAs("alto")] public float height = 6f;
        [FormerlySerializedAs("intervalo")] public Vector2 interval = new Vector2(0.06f, 0.45f);
        [FormerlySerializedAs("colores")] public Color[] colors =
        {
            new Color(1f, 1f, 1f, 0.7f),
            new Color(1f, 1f, 1f, 0.35f),
            new Color(0.6f, 0.6f, 0.6f, 0.5f)
        };

        private UnityEngine.UI.Image image;
        private RectTransform rt;
        private RectTransform area;
        private float next;

        private void Awake()
        {
            image = GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            rt = (RectTransform)transform;
            area = transform.parent as RectTransform;
        }

        private void Update()
        {
            if (Time.unscaledTime < next || area == null) return;
            next = Time.unscaledTime + Random.Range(interval.x, interval.y);

            Rect r = area.rect;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(Random.Range(rangeWidth.x, rangeWidth.y), height);
            rt.anchoredPosition = new Vector2(Random.Range(-r.width / 2f, r.width / 2f),
                                              Random.Range(-r.height / 2f, r.height / 2f));
            if (colors != null && colors.Length > 0) image.color = colors[Random.Range(0, colors.Length)];
            image.enabled = Random.value > 0.3f;
        }
    }
}
