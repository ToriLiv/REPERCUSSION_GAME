using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--EcoGrabadora creates it automatically
    public class GhostEcho : MonoBehaviour
    {
        [Header("Eco animator parameters")]
        [FormerlySerializedAs("paramMoviendose")] public string movingParam = "IsMoving";
        public string paramX = "MoveX";
        public string paramY = "MoveY";

        private Vector2[] positions;
        private Vector2[] directions;
        private bool[] moving;
        private float step = 0.02f;
        private float t;

        private Animator anim;
        private SpriteRenderer sr;
        private Color colorBase = Color.white;
        private bool flicker;
        private bool hasMove, hasX, hasY;

        [Header("Echo lifetime")]
        [Tooltip("Echo lifetime in seconds (0 = forever)")]
        [FormerlySerializedAs("vida")] public float life = 0f;
        [Tooltip("The echo shakes and fades in its last seconds")]
        [FormerlySerializedAs("avisoFinal")] public float finalHint = 8f;

        private float born;
        private Light2D lamp;
        private float lightIntensity;

        //--its time is over
        public bool Expired => life > 0f && Time.time - born >= life;

        //--1 = just born, 0 = about to disappear
        public float Strength
        {
            get
            {
                if (life <= 0f) return 1f;
                float left = life - (Time.time - born);
                return Mathf.Clamp01(left / Mathf.Max(0.01f, finalHint));
            }
        }

        private TextMeshPro whisper;
        private float whisperUntil;

        public bool Finished => positions == null || t / step >= positions.Length - 1;

        public void Setup(Vector2[] pos, Vector2[] dir, bool[] mov, float fixedStep,
                               Animator animator, AnimatorControllerParameter[] parameters,
                               SpriteRenderer render, Color color, bool withFlicker)
        {
            positions = pos;
            directions = dir;
            moving = mov;
            step = Mathf.Max(0.0001f, fixedStep);
            anim = animator;
            sr = render;
            colorBase = color;
            flicker = withFlicker;
            born = Time.time;
            lamp = GetComponent<Light2D>();
            if (lamp != null) lightIntensity = lamp.intensity;

            if (anim != null && parameters != null)
            {
                foreach (AnimatorControllerParameter p in parameters)
                {
                    if (p.name == movingParam) hasMove = true;
                    if (p.name == paramX) hasX = true;
                    if (p.name == paramY) hasY = true;
                }
            }
            Restart();
        }

        public void Restart()
        {
            t = 0f;
            Show(0f);
        }

        private void Update()
        {
            if (positions == null || positions.Length == 0) return;
            t += Time.deltaTime;
            Show(t / step);

            float strength = Strength;
            if (sr != null && Time.timeScale > 0f && (flicker || strength < 1f))
            {
                Color c = colorBase;
                c.a *= Mathf.Lerp(0.25f, 1f, strength);
                //--the less left, the more it shakes
                float chance = flicker ? 0.04f : 0f;
                if (strength < 1f) chance = Mathf.Max(chance, Mathf.Lerp(0.35f, 0.05f, strength));
                if (Random.value < chance) c.a *= 0.25f;
                sr.color = c;
            }
            if (lamp != null) lamp.intensity = lightIntensity * Mathf.Lerp(0.2f, 1f, strength);

            if (whisper != null)
            {
                float left = whisperUntil - Time.time;
                Color sc = whisper.color;
                sc.a = Mathf.Clamp01(left / 1f);
                whisper.color = sc;
                if (left <= 0f) { Destroy(whisper.gameObject); whisper = null; }
            }
        }

        //--a short quote floats over the echo a few seconds
        public void Whisper(string text, TMP_FontAsset source, float duration = 3.5f)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (whisper != null) Destroy(whisper.gameObject);
            GameObject go = new GameObject("Whisper");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.7f / Mathf.Max(0.01f, transform.localScale.y), 0f);
            whisper = go.AddComponent<TextMeshPro>();
            if (source != null) whisper.font = source;
            whisper.text = text;
            whisper.fontSize = 3f;
            whisper.alignment = TextAlignmentOptions.Center;
            whisper.color = new Color(0.8f, 1f, 0.96f, 1f);
            whisper.rectTransform.sizeDelta = new Vector2(8f, 1f);
            if (sr != null)
            {
                whisper.sortingLayerID = sr.sortingLayerID;
                whisper.sortingOrder = sr.sortingOrder + 10;
            }
            whisperUntil = Time.time + duration;
        }

        private void Show(float frame)
        {
            int last = positions.Length - 1;
            int i = Mathf.Clamp(Mathf.FloorToInt(frame), 0, last);
            int j = Mathf.Min(i + 1, last);
            float k = Mathf.Clamp01(frame - i);

            Vector2 p = Vector2.Lerp(positions[i], positions[j], i == j ? 0f : k);
            transform.position = new Vector3(p.x, p.y, transform.position.z);

            bool ended = i >= last;
            Animate(!ended && moving[i], directions[i]);
        }

        private void Animate(bool mov, Vector2 dir)
        {
            if (anim == null) return;
            if (hasMove) anim.SetBool(movingParam, mov);
            if (hasX) anim.SetFloat(paramX, dir.x);
            if (hasY) anim.SetFloat(paramY, dir.y);
        }
    }
}
