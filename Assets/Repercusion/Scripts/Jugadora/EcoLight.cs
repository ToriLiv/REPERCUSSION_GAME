using System;
using UnityEngine;
using UnityEngine.Serialization;

//--╔══════════════════════════════════════════════════════════════════════════╗
//--║  EcoLight                                                                ║
//--╠══════════════════════════════════════════════════════════════════════════╣
//--║  OBJECT: Player                                                          ║
//--╟──────────────────────────────────────────────────────────────────────────╢
//--║  WORKS WITH:                                                             ║
//--║    FootMarker ............ feet point                                    ║
//--║    HitFeedback ........... blink when hurt                               ║
//--║    RoomSanity ............ what happens at 0                             ║
//--║    HUD ................... the bar                                       ║
//--╟──────────────────────────────────────────────────────────────────────────╢
//--║  WHAT IT DOES: Eco's "life"                                              ║
//--║    In code it's called light, in the game (UI) it's "cordura"            ║
//--║    · Drain / DrainWithHit ... lower it                                   ║
//--║    · Restore ................ raises it                                  ║
//--║    · Fill ................... sets it to the max                         ║
//--║    · at 0 she loses the room (or goes back to the start)                 ║
//--╟──────────────────────────────────────────────────────────────────────────╢
//--║  EcoLight.Player = Eco's sanity, reachable from any script               ║
//--╚══════════════════════════════════════════════════════════════════════════╝

namespace Repercusion
{
    //--Unity won't let you add this script twice to the same object
    [DisallowMultipleComponent]
    public class EcoLight : MonoBehaviour
    {
        [Header("Sanity")]
        [FormerlySerializedAs("luzMaxima")] public float maxLight = 100f;
        [SerializeField] [FormerlySerializedAs("luz")] private float lightLevel = 100f;

        [Tooltip("Seconds she can't be hurt again after a hit")]
        public float invulnerable = 0.5f;

        private const float minInvulnerable = 1f;

        //--causes that come from an echo: those hits show red rings at her feet
        private static readonly string[] echoCauses = { "eco", "embestida", "acechador", "vigia" };

        //--event: the HUD listens to it to move the bar. It sends a value from 0 to 1
        public static event Action<float> OnLightChanged;

        //--the player's sanity, so any script can find it (EcoLight.Player)
        public static EcoLight Player { get; private set; }

        //--last thing that hurt her; the game over screen shows a hint from it
        public static string Cause = "";

        //--read-only values for other scripts
        public float LightLevel => lightLevel;
        public float NormalizedLight => maxLight > 0f ? lightLevel / maxLight : 0f;   //--0 to 1

        private float invulnerableLimit;   //--Time.time when she can be hurt again
        private bool fadingOut;            //--already at 0 and losing: nothing else can hurt her

        //--OnEnable / OnDisable: when the object turns on/off. Keeps Player pointing at her
        private void OnEnable() { Player = this; }
        private void OnDisable() { if (Player == this) Player = null; }

        //--Awake: Unity calls it once, before start, when scene loads. Sets the Rigidbody to never sleep, so it always notices her, and sets invulnerable to at least 1 second 
        private void Awake()
        {
            //--a Rigidbody can "sleep" when she stands still and then triggers stop noticing her
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null) rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            invulnerable = Mathf.Max(invulnerable, minInvulnerable);
        }

        //--Start: Unity calls it once, after Awake, when the scene starts. Sets the light to max and tells the HUD
        private void Start()
        {
            lightLevel = maxLight;
            Notify();
        }

        //--lowers the sanity (time passing, a mistake...). At 0 she loses, without hit of an enemy
        public void Drain(float amount)
        {
            if (amount <= 0f || fadingOut || DebugTools.GodMode) return;
            lightLevel = Mathf.Max(0f, lightLevel - amount);
            Notify();
            if (lightLevel <= 0f) Stop();
        }

        //--lowers the sanity because something HIT her: blink + sound, red rings if it was an echo,
        //--then a short time where she can't be hurt again
        public void DrainWithHit(float amount, bool feedback = true)
        {
            if (Time.time < invulnerableLimit) return;
            invulnerableLimit = Time.time + invulnerable;
            if (feedback && !DebugTools.GodMode) HitFeedback.Play(this);
            //--if the hit was from an echo, show red rings at her feet
            if (HurtByEcho()) EchoRipple.Spawn(Feet(), GetComponentInChildren<SpriteRenderer>(), EchoRipple.RED);
            Drain(amount);
        }

        //--raises the sanity (never over the max)
        public void Restore(float amount)
        {
            if (amount <= 0f) return;
            lightLevel = Mathf.Min(maxLight, lightLevel + amount);
            Notify();
        }

        //--full sanity (entering a room, a retry)
        public void Fill()
        {
            fadingOut = false;
            lightLevel = maxLight;
            Notify();
        }

        //--sanity reached 0
        private void Stop()
        {
            fadingOut = true;
            //--inside a room (or in a doorway between rooms): game over, and the retry starts that same room
            RoomSanity room = RoomSanity.Active != null ? RoomSanity.Active : RoomSanity.Last;
            if (room != null)
            {
                room.LoseSanity();
                return;
            }
            //--outside every room: back to the start, full again
            if (GameManager.Instance != null) GameManager.Instance.ReturnToCenter(gameObject);
            Fill();
        }

        //--returns true if the last thing that hurt her was an echo (or a hit from an echo)
        private static bool HurtByEcho()
        {
            return Array.IndexOf(echoCauses, Cause) >= 0;
        }

        //--the point at her feet (FootMarker), or the object position if there is none
        private Vector2 Feet()
        {
            FootMarker foot = GetComponent<FootMarker>();
            return foot != null ? foot.FeetPoint : (Vector2)transform.position;
        }

        //--tells the HUD (and anyone listening) the new value
        private void Notify()
        {
            OnLightChanged?.Invoke(NormalizedLight);
        }
    }
}
