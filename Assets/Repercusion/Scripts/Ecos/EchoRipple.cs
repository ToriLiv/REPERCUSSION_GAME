using UnityEngine;

namespace Repercusion
{
    //--the ring left on the floor when an echo fades: it opens and disappears, like the circles of the menu
    public class EchoRipple : MonoBehaviour
    {
        private static Sprite ring;
        private static Material unlit;
        private SpriteRenderer sr;
        private float t;
        private float delay;
        private const float DURATION = 0.7f, START = 0.3f, END = 2.4f;
        private static readonly Color TURQUOISE = new Color(0.35f, 0.92f, 0.94f, 0.75f);

        public static void Spawn(Vector2 feet, SpriteRenderer echo)
        {
            //--two rings, the second a moment later: an echo of the echo
            Make(feet, echo, 0f);
            Make(feet, echo, 0.12f);
        }

        private static void Make(Vector2 feet, SpriteRenderer echo, float delay)
        {
            GameObject go = new GameObject("EchoRipple");
            go.transform.position = new Vector3(feet.x, feet.y, 0f);
            EchoRipple r = go.AddComponent<EchoRipple>();
            r.delay = delay;
            r.sr = go.AddComponent<SpriteRenderer>();
            r.sr.sprite = Ring();
            //--unlit: the ring glows on its own, also in the dark rooms
            if (unlit == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh != null) unlit = new Material(sh);
            }
            if (unlit != null) r.sr.sharedMaterial = unlit;
            if (echo != null) { r.sr.sortingLayerID = echo.sortingLayerID; r.sr.sortingOrder = echo.sortingOrder - 1; }
            r.sr.color = new Color(TURQUOISE.r, TURQUOISE.g, TURQUOISE.b, 0f);
            r.Apply(0f);
        }

        private void Update()
        {
            if (delay > 0f) { delay -= Time.deltaTime; return; }
            t += Time.deltaTime / DURATION;
            Apply(t);
            if (t >= 1f) Destroy(gameObject);
        }

        private void Apply(float k)
        {
            k = Mathf.Clamp01(k);
            float ease = 1f - (1f - k) * (1f - k);
            float size = Mathf.Lerp(START, END, ease);
            //--flat ellipse: it lies on the floor seen from above
            transform.localScale = new Vector3(size, size * 0.5f, 1f);
            Color c = TURQUOISE;
            c.a *= delay > 0f ? 0f : (1f - k);
            sr.color = c;
        }

        //--a thin soft ring drawn once in code
        private static Sprite Ring()
        {
            if (ring != null) return ring;
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.07f);
                    px[y * S + x] = new Color(1f, 1f, 1f, a * a);
                }
            tex.SetPixels(px);
            tex.Apply();
            ring = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S);
            return ring;
        }
    }
}
