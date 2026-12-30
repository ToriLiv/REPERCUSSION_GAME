using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--room guide
    [RequireComponent(typeof(Collider2D))]
    public class RoomGuide : MonoBehaviour
    {
        [Header("Room parts")]
        [Tooltip("Tiles that show the E prompt (add all so it doesn't give away the good ones)")]
        [FormerlySerializedAs("placasBuenas")] public PressurePlate[] goodPlates;
        [FormerlySerializedAs("reja")] public Door gate;

        [Header("Messages")]
        [TextArea] [FormerlySerializedAs("alEntrar1")] public string onEnter1 = "Está oscuro: la oscuridad gasta tu luz. Los braseros la recargan";
        [TextArea] [FormerlySerializedAs("alEntrar2")] public string onEnter2 = "Acércate a la tablilla que brilla en el muro";
        [Tooltip("Empty = says nothing")]
        [TextArea] [FormerlySerializedAs("enPlacaBuena")] public string onGoodPlate = "";
        [TextArea] [FormerlySerializedAs("trasPrimerEco")] public string afterFirstEcho = "Al pisar una losa, tu eco se queda en ella… pero no por mucho. Sigue el orden de la tablilla";
        [TextArea] [FormerlySerializedAs("trasSegundoEco")] public string afterSecondEcho = "La reja se abrió. Ve por la llave";
        [TextArea] [FormerlySerializedAs("rejaSigueCerrada")] public string gateStillClosed = "";
        [TextArea] [FormerlySerializedAs("alReiniciar")] public string onRestart = "";
        [TextArea] [FormerlySerializedAs("rejaAbierta")] public string gateOpen = "La reja se abrió";
        [TextArea] [FormerlySerializedAs("ordenEquivocado")] public string wrongOrder = "";
        [FormerlySerializedAs("duracion")] public float duration = 4.5f;

        private readonly Queue<string> tail = new Queue<string>();
        private float next;
        private Collider2D zone;
        private bool inside;
        private int echoesBefore;
        private bool saidGate;
        private float nextPlateHint;
        private bool saidOrder;
        private float checkGateAt = -1f;

        private void Awake()
        {
            zone = GetComponent<Collider2D>();
        }

        private void OnEnable() { EchoRecorder.OnEchoesChanged += RefreshEchoes; }
        private void OnDisable() { EchoRecorder.OnEchoesChanged -= RefreshEchoes; }

        private bool PlayerHere()
        {
            EcoLight lamp = EcoLight.Player;
            if (lamp == null || zone == null) return false;
            Bounds b = zone.bounds;
            b.Expand(3f);   //--when entering, Eco can still be
            return b.Contains(lamp.transform.position);
        }

        private void RefreshEchoes(int current, int max, bool inRoom)
        {
            bool here = inRoom && PlayerHere();

            if (here && !inside)
            {
                //--room name shows first
                tail.Clear();
                next = Time.time + 3f;
                tail.Enqueue(onEnter1);
                tail.Enqueue(onEnter2);
                saidGate = false;
            }
            else if (here)
            {
                if (current == 1 && echoesBefore == 0) Say(afterFirstEcho);
                //--no promise with the second echo
                else if (max > 0 && current >= max) checkGateAt = Time.time + 0.35f;   //--also when replacing an echo
                else if (current == 0 && echoesBefore > 0) Say(onRestart);
            }

            inside = here;
            echoesBefore = here ? current : 0;
        }

        private void Say(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            //--new stuff matters more than the queued one
            tail.Clear();
            tail.Enqueue(text);
            next = Mathf.Min(next, Time.time);
        }

        private void Update()
        {
            if (inside)
            {
                //--standing on a good plate and still has echoes
                if (!string.IsNullOrEmpty(onGoodPlate) && Time.time >= nextPlateHint && OnGoodPlate())
                {
                    Say(onGoodPlate);
                    nextPlateHint = Time.time + 8f;
                }
                if (checkGateAt > 0f && Time.time >= checkGateAt)
                {
                    checkGateAt = -1f;
                    if (gate == null || gate.IsOpen) { saidGate = true; Say(afterSecondEcho); }
                    else if (gate.WrongOrder) { saidOrder = true; Say(wrongOrder); }
                    else Say(gateStillClosed);
                }
                bool checking = checkGateAt > 0f;
                if (!checking && gate != null && gate.WrongOrder && !saidOrder)
                {
                    saidOrder = true;
                    Say(wrongOrder);
                }
                if (gate != null && !gate.WrongOrder) saidOrder = false;
                if (gate != null && !gate.IsOpen) saidGate = false;
                if (!checking && gate != null && gate.IsOpen && !saidGate)
                {
                    saidGate = true;
                    Say(gateOpen);
                }
            }

            if (tail.Count > 0 && Time.time >= next)
            {
                GameManager.Message(tail.Dequeue(), duration);
                next = Time.time + duration + 0.3f;
            }
        }

        private bool OnGoodPlate()
        {
            EcoLight lamp = EcoLight.Player;
            if (lamp == null || goodPlates == null) return false;
            FootMarker p = lamp.GetComponent<FootMarker>();
            Vector2 feet = p != null ? p.FeetPoint : (Vector2)lamp.transform.position;
            foreach (PressurePlate plate in goodPlates)
            {
                if (plate == null) continue;
                Collider2D c = plate.GetComponent<Collider2D>();
                if (c != null && c.OverlapPoint(feet)) return true;
            }
            return false;
        }
    }
}
