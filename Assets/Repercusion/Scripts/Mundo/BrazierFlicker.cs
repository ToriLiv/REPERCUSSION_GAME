using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--animates a brazier
    public class BrazierFlicker : MonoBehaviour
    {
        public SpriteRenderer render;
        [FormerlySerializedAs("cuadros")] public Sprite[] frames;
        [FormerlySerializedAs("cuadrosPorSegundo")] public float framesPerSecond = 8f;
        [FormerlySerializedAs("luz")] public Light2D lamp;
        public float radioBase = 4.5f;
        [FormerlySerializedAs("intensidadBase")] public float baseIntensity = 1.1f;

        private float seed;

        private void Awake()
        {
            seed = Random.value * 100f;
            if (render == null) render = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (render != null && frames != null && frames.Length > 0)
            {
                int i = (int)((Time.time + seed) * framesPerSecond) % frames.Length;
                render.sprite = frames[i];
            }
            if (lamp != null)
            {
                float r = Mathf.PerlinNoise(Time.time * 3f, seed) - 0.5f;
                lamp.intensity = baseIntensity * (1f + r * 0.25f);
                lamp.pointLightOuterRadius = radioBase * (1f + r * 0.08f);
            }
        }
    }
}
