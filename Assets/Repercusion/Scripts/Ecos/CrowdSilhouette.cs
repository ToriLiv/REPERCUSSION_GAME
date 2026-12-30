using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--room 2: a crowd silhouette
    public class CrowdSilhouette : MonoBehaviour
    {
        [FormerlySerializedAs("frente")] public Sprite front;
        [FormerlySerializedAs("izquierda")] public Sprite left;
        [FormerlySerializedAs("derecha")] public Sprite right;
        [FormerlySerializedAs("distancia")] public float distance = 9f;

        private static readonly string[] murmurs =
        {
            "…mírala…", "…va a fallar…", "…¿quién se cree?…", "…shh, ahí está…",
            "…no puede…", "…todos lo saben…", "…qué vergüenza…", "…jajaja…",
        };

        private SpriteRenderer sr;
        private TextMeshPro text;
        private float nextMurmur, textUntil;

        public bool SeesIt { get; private set; }

        private void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            nextMurmur = Time.time + Random.Range(1f, 4f);

            GameObject g = new GameObject("Whisper");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            text = g.AddComponent<TextMeshPro>();
            GameObject e = GameObject.Find("Message");
            TMP_Text reference = e != null ? e.GetComponentInChildren<TMP_Text>(true) : null;
            if (reference != null) text.font = reference.font;
            text.fontSize = 2.6f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.85f, 0.85f, 0.95f, 0f);
            text.rectTransform.sizeDelta = new Vector2(5f, 1f);
            MeshRenderer mr = text.GetComponent<MeshRenderer>();
            if (sr != null && mr != null) { mr.sortingLayerID = sr.sortingLayerID; mr.sortingOrder = sr.sortingOrder + 5; }
        }

        private void Update()
        {
            EcoLight j = EcoLight.Player;
            SeesIt = false;
            if (j != null && sr != null)
            {
                Vector2 d = j.transform.position - transform.position;
                SeesIt = d.magnitude < distance && SpotlightPool.Lights(j.transform.position);
                Sprite s = front;
                if (SeesIt && Mathf.Abs(d.x) > 1.2f) s = d.x > 0 ? right : left;
                if (s != null) sr.sprite = s;
                Color c = sr.color;
                float goal = SeesIt ? 0.75f : 0.5f;
                c.a = Mathf.MoveTowards(c.a, goal, Time.deltaTime * 2f);
                sr.color = c;

                if (SeesIt && Time.time > nextMurmur)
                {
                    nextMurmur = Time.time + Random.Range(3f, 6f);
                    text.text = murmurs[Random.Range(0, murmurs.Length)];
                    textUntil = Time.time + 2f;
                }
            }
            if (text != null)
            {
                Color t = text.color;
                t.a = Mathf.MoveTowards(t.a, Time.time < textUntil ? 0.9f : 0f, Time.deltaTime * 3f);
                text.color = t;
            }
        }
    }
}
