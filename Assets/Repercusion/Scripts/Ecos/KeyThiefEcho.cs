using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--room 3: the echo that steals half of the key. It doesn't hurt her: it follows her from a distance.
    //--the moment she reaches a flame, the fire burns it (wherever it is) and the half flies back to her
    public class KeyThiefEcho : MonoBehaviour
    {
        [Tooltip("Speed while following her (Eco walks at 4)")]
        public float followSpeed = 2.6f;
        [Tooltip("Speed when she stands by a flame: it is pulled into the fire")]
        public float pulledSpeed = 6f;
        [Tooltip("Speed while wandering, when she is far")]
        public float wanderSpeed = 1.1f;
        [Tooltip("If she is closer than this (m), it follows her (30 = anywhere in the room)")]
        public float noticeDistance = 30f;
        [Tooltip("Distance (m) it keeps from her while she is away from the fire")]
        public float keepDistance = 2.2f;
        [Tooltip("Distance (m) to a fire that burns it")]
        public float burnDistance = 1.6f;

        private Bounds area;                  //--the room: it never leaves it
        private SpriteRenderer sr;
        private Transform halfView;           //--the stolen half, floating over its head
        private Action<Vector2> onBurned;     //--the room is told where the half fell
        private Vector2 wanderTarget;
        private float nextWander;
        private bool burned;
        private float bornAt;                 //--a short grace: it never burns the moment it appears

        //--creates the thief: a copy of an echo, with the half over its head
        public static KeyThiefEcho Create(EcoLight player, Vector2 position, Transform parent, Bounds room,
                                          Sprite[] front, Sprite[] back, Sprite[] right, Sprite[] left,
                                          Sprite half, float halfSize, Action<Vector2> burned)
        {
            //--reuse the normal echo look (sprites, glow, height sorting), then remove its chasing brain
            EnemyEcho look = EnemyEcho.Create(player, position, parent, front, back, right, left);
            GameObject root = look.gameObject;
            root.name = "KeyThiefEcho";
            SpriteRenderer body = root.GetComponentInChildren<SpriteRenderer>();
            Light2D glow = root.GetComponentInChildren<Light2D>();
            if (glow != null) glow.color = new Color(1f, 0.8f, 0.35f);   //--gold glow: "this one is different"
            DestroyImmediate(look);   //--no chasing, no hitting

            KeyThiefEcho thief = root.AddComponent<KeyThiefEcho>();
            thief.area = room;
            thief.sr = body;
            thief.onBurned = burned;
            thief.wanderTarget = position;
            thief.bornAt = Time.time;

            //--the half, floating over its head so the player knows who has it
            GameObject h = new GameObject("StolenHalf");
            h.transform.SetParent(root.transform, false);
            h.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            SpriteRenderer hs = h.AddComponent<SpriteRenderer>();
            hs.sprite = half;
            if (body != null) { hs.sharedMaterial = body.sharedMaterial; hs.sortingLayerID = body.sortingLayerID; }
            hs.sortingOrder = 29000;
            h.transform.localScale = Vector3.one * halfSize / Mathf.Max(0.01f, root.transform.localScale.x);
            thief.halfView = h.transform;
            return thief;
        }

        private void Update()
        {
            if (burned || Time.timeScale == 0f) return;
            EcoLight player = EcoLight.Player;
            Vector2 me = transform.position;

            //--next to a fire, or she reached a flame (wherever it is): it burns at once and gives the half back
            bool herInFireNow = player != null && EnemyEcho.InFire(player.transform.position);
            if (Time.time - bornAt > 2f && (EnemyEcho.InFire(me) || herInFireNow)) { Burn(); return; }

            Vector2 move = Vector2.zero;
            float speed = wanderSpeed;
            Vector2 her = player != null ? (Vector2)player.transform.position : me;
            float dist = Vector2.Distance(me, her);
            if (player != null && dist < noticeDistance)
            {
                //--it follows her, keeping a little distance... unless she stands by a flame:
                //--then it is drawn to her and walks into the fire
                bool herInFire = EnemyEcho.InFire(her);
                if (herInFire || dist > keepDistance) move = (her - me).normalized;
                //--she reached a flame: it is pulled in fast and burns (about a second), it never touches her harmfully
                speed = herInFire ? pulledSpeed : followSpeed;
            }
            else
            {
                //--she is far: it wanders slowly to random points of the room
                if (Time.time > nextWander || Vector2.Distance(me, wanderTarget) < 0.3f)
                {
                    nextWander = Time.time + UnityEngine.Random.Range(2f, 4f);
                    wanderTarget = new Vector2(UnityEngine.Random.Range(area.min.x + 1f, area.max.x - 1f),
                                               UnityEngine.Random.Range(area.min.y + 1f, area.max.y - 1f));
                }
                move = (wanderTarget - me).normalized;
            }

            //--its sprite turns by itself: DirectionSprites reads the movement
            Vector2 next = me + move * speed * Time.deltaTime;
            //--stays inside the room (1 m from the walls), so a cornered thief slides toward the corner torches
            next.x = Mathf.Clamp(next.x, area.min.x + 0.8f, area.max.x - 0.8f);
            next.y = Mathf.Clamp(next.y, area.min.y + 0.8f, area.max.y - 0.8f);
            transform.position = new Vector3(next.x, next.y, 0f);

            //--the stolen half bobs over its head
            if (halfView != null) halfView.localPosition = new Vector3(0f, 1.6f + 0.1f * Mathf.Sin(Time.time * 3f), 0f);
        }

        //--the fire gets it: gold ring, the half flies back to her, the echo fades
        private void Burn()
        {
            burned = true;
            Vector2 at = transform.position;
            //--gold ring and the memory sound: it reads as "you got something back", never as a hit
            //--(the red ring and the collapse sound are what the game uses when she gets hurt)
            EchoRipple.Spawn(at, sr, new Color(1f, 0.85f, 0.4f, 0.9f));
            GameSounds.Play(GameSounds.Kind.Memory, 0.6f);
            if (halfView != null) Destroy(halfView.gameObject);
            onBurned?.Invoke(at);
            Destroy(gameObject);
        }

        //--the half over its head: hidden while the flying half is still on its way
        public void SetHalfVisible(bool visible) { if (halfView != null) halfView.gameObject.SetActive(visible); }

        //--the bot (and debugging) can push it into the nearest fire
        public void DebugBurn() { if (!burned) Burn(); }
    }
}
