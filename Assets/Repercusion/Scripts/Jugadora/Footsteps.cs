using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--Eco footsteps sound
    [RequireComponent(typeof(Rigidbody2D))]
    public class Footsteps : MonoBehaviour
    {
        [FormerlySerializedAs("pasos")] public AudioClip[] steps;
        [Tooltip("Seconds between steps")]
        [FormerlySerializedAs("intervalo")] public float interval = 0.34f;
        [Range(0f, 1f)] [FormerlySerializedAs("volumen")] public float volume = 0.45f;
        [Tooltip("Min speed for them to sound")]
        [FormerlySerializedAs("velocidadMinima")] public float minSpeed = 0.5f;

        private Rigidbody2D rb;
        private AudioSource source;
        private float next;
        private int last = -1;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        private void Update()
        {
            if (steps == null || steps.Length == 0 || Time.timeScale <= 0f) return;
            bool walking = rb.linearVelocity.magnitude > minSpeed;
            if (!walking)
            {
                //--first step sounds almost right away
                next = Mathf.Min(next, Time.time + 0.08f);
                return;
            }
            if (Time.time < next) return;

            int i = Random.Range(0, steps.Length);
            if (steps.Length > 1 && i == last) i = (i + 1) % steps.Length;
            last = i;
            source.pitch = Random.Range(0.92f, 1.08f);
            source.PlayOneShot(steps[i], volume * Random.Range(0.85f, 1f));
            next = Time.time + interval;
        }
    }
}
