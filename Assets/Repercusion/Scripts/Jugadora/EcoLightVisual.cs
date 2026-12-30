using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--light Eco carries
    [RequireComponent(typeof(Light2D))]
    public class EcoLightVisual : MonoBehaviour
    {
        [FormerlySerializedAs("radioMinimo")] public float minRadius = 1.8f;
        [FormerlySerializedAs("radioMaximo")] public float maxRadius = 7f;
        [FormerlySerializedAs("intensidad")] public float intensity = 1f;
        [Range(0f, 1f)] [FormerlySerializedAs("umbralParpadeo")] public float flickerThreshold = 0.25f;

        private Light2D light2D;
        private EcoLight ecoLight;
        private float shown = 1f;

        private void Awake()
        {
            light2D = GetComponent<Light2D>();
            ecoLight = GetComponentInParent<EcoLight>();
        }

        private void Update()
        {
            float goal = ecoLight != null ? ecoLight.NormalizedLight : 1f;
            shown = Mathf.Lerp(shown, goal, Time.deltaTime * 4f);

            bool low = shown < flickerThreshold;
            float noise = Mathf.PerlinNoise(Time.time * (low ? 9f : 2f), 0.3f) - 0.5f;
            float flicker = noise * (low ? 0.6f : 0.08f);

            float radio = Mathf.Lerp(minRadius, maxRadius, shown) * (1f + flicker);
            light2D.pointLightOuterRadius = Mathf.Max(0.5f, radio);
            light2D.pointLightInnerRadius = light2D.pointLightOuterRadius * 0.3f;
            light2D.intensity = intensity * (0.55f + 0.45f * shown) * (1f + flicker);
        }
    }
}
