using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--rings born in the center of the circles
    public class EchoWaves : MonoBehaviour
    {
        [FormerlySerializedAs("anillos")] public UnityEngine.UI.Image[] rings;
        [Tooltip("Seconds for each wave to reach max size")]
        [FormerlySerializedAs("duracion")] public float duration = 7f;
        [FormerlySerializedAs("tamanoInicial")] public float startSize = 30f;
        [FormerlySerializedAs("tamanoMaximo")] public float maxSize = 1500f;
        [Range(0f, 1f)] [FormerlySerializedAs("alfaMaxima")] public float maxAlpha = 0.3f;

        private void Update()
        {
            if (rings == null || rings.Length == 0) return;
            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i] == null) continue;
                //--each wave is offset so they never come out together
                float f = Mathf.Repeat(Time.unscaledTime / duration + (float)i / rings.Length, 1f);
                float side = Mathf.Lerp(startSize, maxSize, f);
                rings[i].rectTransform.sizeDelta = new Vector2(side, side);

                float appear = Mathf.Clamp01(f * 8f);   //--smooth in
                Color c = rings[i].color;
                c.a = maxAlpha * appear * (1f - f);   //--fades as it grows
                rings[i].color = c;
            }
        }
    }
}
