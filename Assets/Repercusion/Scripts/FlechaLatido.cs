using UnityEngine;

namespace Repercusion
{
    // Flecha guía que late y se mece hacia donde apunta.
    public class FlechaLatido : MonoBehaviour
    {
        public float distancia = 0.25f;
        public float velocidad = 3f;
        private Vector3 baseLocal;
        private SpriteRenderer sr;

        private void Start() { baseLocal = transform.localPosition; sr = GetComponent<SpriteRenderer>(); }

        private void Update()
        {
            float t = (Mathf.Sin(Time.time * velocidad) + 1f) * 0.5f;
            transform.localPosition = baseLocal + transform.right * distancia * t;
            if (sr != null) { Color c = sr.color; c.a = 0.6f + 0.4f * t; sr.color = c; }
        }
    }
}
