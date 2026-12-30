using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--makes a brazier stand out
    public class BrazierHighlight : MonoBehaviour
    {
        [FormerlySerializedAs("intensidadExtra")] public float extraIntensity = 0.8f;
        public float radioExtra = 1.2f;
        [FormerlySerializedAs("velocidad")] public float speed = 2.2f;

        private Light2D lamp;
        private float baseIntensity, radioBase;
        private SpriteRenderer halo;
        private static Sprite spriteHalo;

        private void Start()
        {
            lamp = GetComponentInChildren<Light2D>();
            if (lamp != null) { baseIntensity = lamp.intensity; radioBase = lamp.pointLightOuterRadius; }

            //--floor halo
            GameObject g = new GameObject("SafeGlow");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0f, -0.6f, 0f);
            halo = g.AddComponent<SpriteRenderer>();
            halo.sprite = Halo();
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null) { halo.sortingLayerID = sr.sortingLayerID; halo.sortingOrder = sr.sortingOrder - 1; }
        }

        private void Update()
        {
            float t = Time.time * speed;
            float heartbeat = (Mathf.Sin(t) + 1f) * 0.5f;
            float twinkle = Mathf.PerlinNoise(t * 3f, 0.37f) * 0.35f;
            if (lamp != null)
            {
                lamp.intensity = baseIntensity + extraIntensity * (heartbeat * 0.7f + twinkle);
                lamp.pointLightOuterRadius = radioBase + radioExtra * heartbeat;
            }
            if (halo != null)
            {
                float s = 2.6f + 0.35f * heartbeat;
                halo.transform.localScale = new Vector3(s, s * 0.55f, 1f);
                halo.color = new Color(1f, 0.65f, 0.3f, 0.22f + 0.18f * heartbeat);
            }
        }

        private static Sprite Halo()
        {
            if (spriteHalo != null) return spriteHalo;
            int n = 128;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            spriteHalo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 128f);
            return spriteHalo;
        }
    }
}
