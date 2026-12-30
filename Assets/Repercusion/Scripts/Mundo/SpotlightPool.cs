using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--room 2: a light pool that exposes Eco
    public class SpotlightPool : MonoBehaviour
    {
        public static readonly List<SpotlightPool> All = new List<SpotlightPool>();

        public float radio = 2f;
        [Header("Movement (optional)")]
        [FormerlySerializedAs("seMueve")] public bool isMoving = false;
        [FormerlySerializedAs("desplazamiento")] public Vector2 slide = new Vector2(6f, 0f);
        [FormerlySerializedAs("segundosPorViaje")] public float secondsPerTrip = 5f;

        private Vector3 start;
        private Light2D lamp;

        private void OnEnable() { All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        private void Start()
        {
            start = transform.position;
            lamp = GetComponent<Light2D>();
        }

        private void Update()
        {
            if (isMoving)
            {
                float t = Mathf.PingPong(Time.time / Mathf.Max(0.1f, secondsPerTrip), 1f);
                t = t * t * (3f - 2f * t);
                transform.position = start + (Vector3)(slide * t);
            }
            if (lamp != null) lamp.intensity = 1.1f + Mathf.PerlinNoise(Time.time * 1.5f, transform.position.x) * 0.25f;
        }

        public static bool Lights(Vector2 point)
        {
            foreach (SpotlightPool r in All)
                if (r != null && Vector2.Distance(point, r.transform.position) < r.radio) return true;
            return false;
        }
    }
}
