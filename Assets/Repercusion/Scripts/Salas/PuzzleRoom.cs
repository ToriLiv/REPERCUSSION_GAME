using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--marks a puzzle room area
    [RequireComponent(typeof(Collider2D))]
    public class PuzzleRoom : MonoBehaviour
    {
        [FormerlySerializedAs("nombreSala")] public string roomName = "Sala 1";
        [FormerlySerializedAs("subtitulo")] public string subtitle = "El primer eco";

        [Tooltip("Where every new attempt starts")]
        [FormerlySerializedAs("puntoInicio")] public Transform startPoint;

        [Tooltip("Max echoes at once in this room")]
        [Min(0)] [FormerlySerializedAs("maxEcos")] public int maxEchoes = 1;

        [Tooltip("Activado: el eco aparece quieto donde estás y tú sigues ahí mismo.\n" +
                 "Desactivado: el eco repite tu intento y tú vuelves al inicio.")]
        [FormerlySerializedAs("ecosQuietos")] public bool stillEchoes = true;

        [Tooltip("On: echoes spawn by themselves on the tiles, E does nothing")]
        [FormerlySerializedAs("ecosAutomaticos")] public bool autoEchoes = false;

        [Tooltip("Echo lifetime in seconds (0 = forever)")]
        [Min(0f)] [FormerlySerializedAs("vidaEco")] public float echoLife = 0f;

        public Vector2 StartPoint => startPoint != null ? (Vector2)startPoint.position : (Vector2)transform.position;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            EchoRecorder g = other.GetComponentInParent<EchoRecorder>();
            if (g != null) g.EnterRoom(this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            EchoRecorder g = other.GetComponentInParent<EchoRecorder>();
            if (g != null) g.LeaveRoom(this);
        }

        private void OnDrawGizmos()
        {
            if (startPoint == null) return;
            Gizmos.color = new Color(0.15f, 0.85f, 0.75f);
            Gizmos.DrawWireSphere(startPoint.position, 0.35f);
        }
    }
}
