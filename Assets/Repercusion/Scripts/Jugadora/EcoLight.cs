using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--Eco's "life"
    [DisallowMultipleComponent]
    public class EcoLight : MonoBehaviour
    {
        [FormerlySerializedAs("luzMaxima")] public float maxLight = 100f;
        [SerializeField] [FormerlySerializedAs("luz")] private float lightLevel = 100f;

        [Tooltip("Invulnerable seconds after entering a danger")]
        public float invulnerable = 0.5f;

        //--value 0 to 1 for the HUD bar
        public static event Action<float> OnLightChanged;

        public float LightLevel => lightLevel;

        //--player light
        public static EcoLight Player { get; private set; }

        private void OnEnable() { Player = this; }
        private void OnDisable() { if (Player == this) Player = null; }
        public float NormalizedLight => maxLight > 0f ? lightLevel / maxLight : 0f;

        private float invulnerableUntil;
        private bool fadingOut;

        private void Awake()
        {
            //--if the Rigidbody "sleeps" when she stands still
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null) rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            //--a full second to react after a hit (the scene had 0.5)
            invulnerable = Mathf.Max(invulnerable, 1f);
        }

        private void Start()
        {
            lightLevel = maxLight;
            Notify();
        }

        //--last thing that hurt her, shown as a hint on the game over screen
        public static string Cause = "";

        public void Drain(float amount)
        {
            if (amount <= 0f || fadingOut || DebugTools.GodMode) return;
            lightLevel = Mathf.Max(0f, lightLevel - amount);
            Notify();
            if (lightLevel <= 0f) TurnOff();
        }

        public void DrainWithHit(float amount, bool feedback = true)
        {
            if (Time.time < invulnerableUntil) return;
            invulnerableUntil = Time.time + invulnerable;
            if (feedback && !DebugTools.GodMode) HitFeedback.Play(this);
            Drain(amount);
        }

        public void Restore(float amount)
        {
            if (amount <= 0f) return;
            lightLevel = Mathf.Min(maxLight, lightLevel + amount);
            Notify();
        }

        private void TurnOff()
        {
            fadingOut = true;
            //--in a sanity room running out is game over
            //--also if she was on a doorway between rooms: always game over and retry the same room
            RoomSanity room = RoomSanity.Active != null ? RoomSanity.Active : RoomSanity.Last;
            if (room != null)
            {
                room.LoseSanity();
                return;
            }
            //--inside a room
            EchoRecorder recorder = GetComponent<EchoRecorder>();
            if (recorder != null && recorder.InRoom)
            {
                recorder.RestartRoom();
                GameManager.Message("Tu luz se apagó... tus ecos se desvanecen");
            }
            else if (GameManager.Instance != null) GameManager.Instance.ReturnToCenter(gameObject);
            lightLevel = maxLight;
            fadingOut = false;
            Notify();
        }

        public void Fill() { fadingOut = false; lightLevel = maxLight; Notify(); }

        private void Notify()
        {
            OnLightChanged?.Invoke(NormalizedLight);
        }
    }
}
