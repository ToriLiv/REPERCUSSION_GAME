using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--trap plate: if Eco steps on it, she loses light
    [RequireComponent(typeof(PressurePlate))]
    public class TrapPlate : MonoBehaviour
    {
        [FormerlySerializedAs("luzQueQuita")] public float lightDrain = 20f;
        [TextArea] [FormerlySerializedAs("mensaje")] public string message = "La piedra junto al fuego mintió...";

        private PressurePlate plate;
        private Collider2D zone;
        private bool wasStepped;

        private void Awake()
        {
            plate = GetComponent<PressurePlate>();
            zone = GetComponent<Collider2D>();
        }

        private void FixedUpdate()
        {
            EcoLight lamp = EcoLight.Player;
            bool stepped = false;
            if (lamp != null && zone != null)
            {
                FootMarker p = lamp.GetComponent<FootMarker>();
                Vector2 feet = p != null ? p.FeetPoint : (Vector2)lamp.transform.position;
                stepped = zone.OverlapPoint(feet);
            }
            if (stepped && !wasStepped)
            {
                lamp.Drain(lightDrain);
                GameSounds.Play(GameSounds.Kind.Trap);
                if (!string.IsNullOrEmpty(message)) GameManager.Message(message);
            }
            wasStepped = stepped;
        }
    }
}
