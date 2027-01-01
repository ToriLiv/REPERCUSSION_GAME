using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--Eco's "life"
    [DisallowMultipleComponent]

    //--the light that Eco carries, when it runs out she dies, in UI is "cordura" 
    //--Drain/DrainWithHit reduces the light, hit feedback is played, and if it reaches 0 she dies or loses sanity. Restore increases the light, Fill sets it to max.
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

        //--reduces the light, and if it reaches 0 she dies or loses sanity
        public void Drain(float amount)
        {
            if (amount <= 0f || fadingOut || DebugTools.GodMode) return;
            lightLevel = Mathf.Max(0f, lightLevel - amount);
            Notify();
            if (lightLevel <= 0f) TurnOff();
        }

        //---reduces the light, echo hurts her
        public void DrainWithHit(float amount, bool feedback = true)
        {
            if (Time.time < invulnerableUntil) return;
            invulnerableUntil = Time.time + invulnerable;
            if (feedback && !DebugTools.GodMode) HitFeedback.Play(this);
            //--an echo hurt her (any room): red rings at her feet
            if (Cause == "eco" || Cause == "embestida" || Cause == "acechador" || Cause == "vigia")
            {
                FootMarker foot = GetComponent<FootMarker>();
                Vector2 feet = foot != null ? foot.FeetPoint : (Vector2)transform.position;
                EchoRipple.Spawn(feet, GetComponentInChildren<SpriteRenderer>(), EchoRipple.RED);
            }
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
            //--outside every room: back to the start
            if (GameManager.Instance != null) GameManager.Instance.ReturnToCenter(gameObject);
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
