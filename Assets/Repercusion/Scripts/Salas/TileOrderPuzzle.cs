using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--tiles that leave an echo alone
    public class TileOrderPuzzle : MonoBehaviour
    {
        [FormerlySerializedAs("losas")] public PressurePlate[] tiles;
        [FormerlySerializedAs("reja")] public Door gate;
        [FormerlySerializedAs("esperaReinicio")] public float restartDelay = 1.5f;
        [Tooltip("Seconds standing on a tile before the echo shows (walking over doesn't count)")]
        [FormerlySerializedAs("tiempoParada")] public float stopTime = 0.45f;
        [TextArea] [FormerlySerializedAs("mensajeOrdenEquivocado")] public string wrongOrderMessage = "Ese no era el orden… tus ecos se desvanecen. Inténtalo otra vez";
        [TextArea] [FormerlySerializedAs("mensajeEcoDesvanecido")] public string echoFadedMessage = "Tu eco se desvaneció… los ecos no duran para siempre. Date prisa";

        [Header("Echo whispers")]
        [FormerlySerializedAs("fuenteSusurro")] public TMP_FontAsset whisperSource;
        [TextArea] [FormerlySerializedAs("susurros")] public string[] whispers =
        {
            "Esta vez sí va a funcionar…",
            "Solo un ajuste más.",
            "¿Dónde me equivoqué?",
            "Casi lo tenía…",
        };

        //--which echo holds each tile
        private readonly Dictionary<PressurePlate, GhostEcho> withEcho = new Dictionary<PressurePlate, GhostEcho>();
        //--tiles Eco was on when restarting
        private readonly HashSet<PressurePlate> waitingToLeave = new HashSet<PressurePlate>();
        //--since when Eco stands on each tile
        private readonly Dictionary<PressurePlate, float> steppingSince = new Dictionary<PressurePlate, float>();
        private EchoRecorder recorder;
        private float restartAt = -1f;
        private int nextWhisperIndex;
        private bool fadeHintGiven;

        //--how many times she failed
        public int Misses { get; private set; }

        private void OnEnable()
        {
            EchoRecorder.OnEchoesChanged += RefreshEchoes;
            EchoRecorder.OnEchoFaded += OnFaded;
        }

        private void OnDisable()
        {
            EchoRecorder.OnEchoesChanged -= RefreshEchoes;
            EchoRecorder.OnEchoFaded -= OnFaded;
        }

        private void RefreshEchoes(int current, int max, bool inRoom)
        {
            if (current == 0) withEcho.Clear();   //--light went out, room restarted
            if (!inRoom) fadeHintGiven = false;
        }

        private void OnFaded()
        {
            if (gate != null && gate.IsOpen) return;
            if (recorder == null || recorder.CurrentRoom == null) return;
            Misses++;
            if (fadeHintGiven || string.IsNullOrEmpty(echoFadedMessage)) return;
            fadeHintGiven = true;
            GameManager.Message(echoFadedMessage, 4f);
        }

        private void Update()
        {
            EcoLight player = EcoLight.Player;
            if (player == null || tiles == null) return;
            if (recorder == null) recorder = player.GetComponent<EchoRecorder>();
            if (recorder == null || recorder.CurrentRoom == null) return;

            //--tiles with a faded echo are free again
            List<PressurePlate> free = null;
            foreach (KeyValuePair<PressurePlate, GhostEcho> pair in withEcho)
            {
                if (pair.Value != null) continue;
                if (free == null) free = new List<PressurePlate>();
                free.Add(pair.Key);
            }
            if (free != null) foreach (PressurePlate l in free) withEcho.Remove(l);

            //--auto restart when the order is wrong
            if (gate != null && gate.WrongOrder && restartAt < 0f)
                restartAt = Time.time + restartDelay;
            if (restartAt > 0f && Time.time >= restartAt)
            {
                restartAt = -1f;
                Misses++;
                withEcho.Clear();
                waitingToLeave.Clear();
                foreach (PressurePlate l in tiles) if (l != null) waitingToLeave.Add(l);
                recorder.ClearRoomEchoes();
                GameSounds.Play(GameSounds.Kind.Trap, 0.7f);
                if (!string.IsNullOrEmpty(wrongOrderMessage)) GameManager.Message(wrongOrderMessage, 4f);
                return;
            }
            if (restartAt > 0f) return;

            FootMarker p = player.GetComponent<FootMarker>();
            Vector2 feet = p != null ? p.FeetPoint : (Vector2)player.transform.position;
            Vector2 offset = p != null ? p.feetOffset : Vector2.zero;

            foreach (PressurePlate tile in tiles)
            {
                if (tile == null || withEcho.ContainsKey(tile)) continue;
                Collider2D zone = tile.GetComponent<Collider2D>();
                bool stepping = zone != null && zone.OverlapPoint(feet);
                if (!stepping) { waitingToLeave.Remove(tile); steppingSince.Remove(tile); continue; }
                if (waitingToLeave.Contains(tile)) continue;

                //--you need to stop for a bit
                if (!steppingSince.TryGetValue(tile, out float since)) { steppingSince[tile] = Time.time; continue; }
                if (Time.time - since < stopTime) continue;
                steppingSince.Remove(tile);

                //--echo appears with feet right on the tile center
                GhostEcho echo = recorder.DropEchoAt((Vector2)tile.transform.position - offset);
                if (echo == null) continue;
                withEcho[tile] = echo;
                if (whispers != null && whispers.Length > 0)
                {
                    echo.Whisper(whispers[nextWhisperIndex % whispers.Length], whisperSource);
                    nextWhisperIndex++;
                }
            }
        }
    }
}
