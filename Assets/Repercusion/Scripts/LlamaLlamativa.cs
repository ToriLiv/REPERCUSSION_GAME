using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    // Hace que un brasero llame la atención: su luz late, crece y titila como fuego vivo,
    // y un halo cálido en el piso marca la zona segura.
    public class LlamaLlamativa : MonoBehaviour
    {
        public float intensidadExtra = 0.8f;
        public float radioExtra = 1.2f;
        public float velocidad = 2.2f;

        private Light2D luz;
        private float intensidadBase, radioBase;
        private SpriteRenderer halo;
        private static Sprite spriteHalo;

        private void Start()
        {
            luz = GetComponentInChildren<Light2D>();
            if (luz != null) { intensidadBase = luz.intensity; radioBase = luz.pointLightOuterRadius; }

            // Halo en el piso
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
            float t = Time.time * velocidad;
            float latido = (Mathf.Sin(t) + 1f) * 0.5f;
            float titileo = Mathf.PerlinNoise(t * 3f, 0.37f) * 0.35f;
            if (luz != null)
            {
                luz.intensity = intensidadBase + intensidadExtra * (latido * 0.7f + titileo);
                luz.pointLightOuterRadius = radioBase + radioExtra * latido;
            }
            if (halo != null)
            {
                float s = 2.6f + 0.35f * latido;
                halo.transform.localScale = new Vector3(s, s * 0.55f, 1f);
                halo.color = new Color(1f, 0.65f, 0.3f, 0.22f + 0.18f * latido);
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
