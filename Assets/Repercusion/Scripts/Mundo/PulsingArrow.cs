using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--guide arrow that pulses and sways where it points
    public class PulsingArrow : MonoBehaviour
    {
        [FormerlySerializedAs("distancia")] public float distance = 0.25f;
        [FormerlySerializedAs("velocidad")] public float speed = 3f;
        private Vector3 baseLocal;
        private SpriteRenderer sr;

        private void Start() { baseLocal = transform.localPosition; sr = GetComponent<SpriteRenderer>(); }

        private void Update()
        {
            float t = (Mathf.Sin(Time.time * speed) + 1f) * 0.5f;
            transform.localPosition = baseLocal + transform.right * distance * t;
            if (sr != null) { Color c = sr.color; c.a = 0.6f + 0.4f * t; sr.color = c; }
        }
    }
}
