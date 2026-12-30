using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--shows a message when Eco enters the area
    [RequireComponent(typeof(Collider2D))]
    public class MessageZone : MonoBehaviour
    {
        [TextArea] [FormerlySerializedAs("mensaje")] public string message = "Pista: ¿y si te ayudas a ti misma? Presiona R";
        [FormerlySerializedAs("soloUnaVez")] public bool onlyOnce = true;
        [Tooltip("Seconds on screen (0 = default)")]
        [FormerlySerializedAs("duracion")] public float duration = 0f;

        private bool shown;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (shown && onlyOnce) return;
            if (other.GetComponentInParent<EcoLight>() == null) return;
            shown = true;
            if (duration > 0f) GameManager.Message(message, duration);
            else GameManager.Message(message);
        }
    }
}
