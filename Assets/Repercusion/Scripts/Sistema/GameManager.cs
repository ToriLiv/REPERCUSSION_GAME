using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Events;

namespace Repercusion
{
    //--ONE goes in the game scene
    [DisallowMultipleComponent]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Keys")]
        [FormerlySerializedAs("llavesNecesarias")] public int keysNeeded = 3;
        [SerializeField] [FormerlySerializedAs("llaves")] private int keys = 0;

        [Header("Back to center")]
        [Tooltip("Where Eco respawns when her light hits 0")]
        [FormerlySerializedAs("puntoCentro")] public Transform centerPoint;

        [Header("Start message")]
        [TextArea] [FormerlySerializedAs("mensajeInicial")] public string startMessage = "La salida está sellada. Encuentra las 3 llaves";
        [FormerlySerializedAs("esperaMensajeInicial")] public float startMessageDelay = 1.2f;

        [Header("Events (optional)")]
        [FormerlySerializedAs("alQuedarseSinLuz")] public UnityEvent onOutOfLight;

        //--(current keys, needed keys)
        public static event Action<int, int> OnKeysChanged;
        public static event Action<string> OnMessage;

        public int Keys => keys;
        public bool HasAllKeys => keys >= keysNeeded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            OnKeysChanged?.Invoke(keys, keysNeeded);
            if (!string.IsNullOrEmpty(startMessage)) Invoke(nameof(ShowStartMessage), startMessageDelay);
        }

        private void ShowStartMessage()
        {
            Message(startMessage);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void AddKey()
        {
            keys = Mathf.Min(keys + 1, keysNeeded);
            OnKeysChanged?.Invoke(keys, keysNeeded);

            if (HasAllKeys)
                Message("¡Tienes todas las llaves! Vuelve a la puerta del centro");
            else
                Message("Llave obtenida  " + keys + "/" + keysNeeded);
        }

        public static void Message(string text)
        {
            OnMessage?.Invoke(text);
        }

        //--message that stays longer on screen
        public static event Action<string, float> OnLongMessage;

        public static void Message(string text, float duration)
        {
            if (OnLongMessage != null) OnLongMessage.Invoke(text, duration);
            else OnMessage?.Invoke(text);
        }

        public void ReturnToCenter(GameObject player)
        {
            EchoRecorder recorder = player.GetComponent<EchoRecorder>();
            if (recorder != null) recorder.LeaveRoom(null);

            if (centerPoint != null) Teleport(player, centerPoint.position);

            onOutOfLight?.Invoke();
            Message("Tu luz se apagó... vuelves al inicio");
        }

        public static void Teleport(GameObject obj, Vector2 target)
        {
            Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = target;
                rb.linearVelocity = Vector2.zero;
            }
            obj.transform.position = new Vector3(target.x, target.y, obj.transform.position.z);
        }
    }
}
