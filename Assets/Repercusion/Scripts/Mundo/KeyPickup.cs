using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--key Eco picks up on touch
    [RequireComponent(typeof(Collider2D))]
    public class KeyPickup : MonoBehaviour
    {
        [Header("Float")]
        [FormerlySerializedAs("amplitud")] public float amplitude = 0.12f;
        [FormerlySerializedAs("velocidad")] public float speed = 2.5f;

        [Tooltip("Optional: effect on pickup")]
        [FormerlySerializedAs("efectoAlTomar")] public GameObject pickupEffect;

        private Vector3 start;
        private bool taken;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Start()
        {
            start = transform.position;
        }

        private void Update()
        {
            transform.position = start + Vector3.up * (Mathf.Sin(Time.time * speed) * amplitude);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (taken) return;
            if (other.GetComponentInParent<EcoLight>() == null) return;   //--only Eco, not her echoes

            taken = true;
            GameSounds.Play(GameSounds.Kind.Key);
            if (GameManager.Instance != null) GameManager.Instance.AddKey();
            if (pickupEffect != null) Instantiate(pickupEffect, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
