using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--red zone that drains Eco's light
    [RequireComponent(typeof(Collider2D))]
    public class DangerZone : MonoBehaviour
    {
        [Tooltip("Light lost on enter")]
        [FormerlySerializedAs("golpeAlEntrar")] public float hitOnEnter = 10f;

        [Tooltip("Light lost per second while Eco stays inside")]
        [FormerlySerializedAs("perdidaPorSegundo")] public float lossPerSecond = 15f;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            EcoLight lamp = other.GetComponentInParent<EcoLight>();
            if (lamp != null) lamp.DrainWithHit(hitOnEnter);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            EcoLight lamp = other.GetComponentInParent<EcoLight>();
            if (lamp != null) lamp.Drain(lossPerSecond * Time.deltaTime);
        }
    }
}
