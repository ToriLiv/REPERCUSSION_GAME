using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--room 2: a memory picked up by walking over it. when Eco gets close it slips a little away
    //--(just a step, a couple of times) and hides when a watcher sees her
    public class MemoryPickup : MonoBehaviour
    {
        [TextArea] [FormerlySerializedAs("frase")] public string quote;
        [FormerlySerializedAs("sala")] public InsecurityRoom room;
        public float radio = 0.8f;

        [Header("Flee")]
        [FormerlySerializedAs("huye")] public bool flees = true;
        [FormerlySerializedAs("radioMiedo")] public float fearRadius = 2.6f;
        [FormerlySerializedAs("velocidadHuida")] public float fleeSpeed = 2.6f;   //--Eco walks at 4
        [FormerlySerializedAs("aguante")] public float endurance = 1.4f;          //--seconds running before getting tired
        [FormerlySerializedAs("descanso")] public float rest = 1.3f;         //--seconds tired (stands still)
        public float hopDistance = 1.1f;   //--how far it slips each time
        public int maxHops = 2;            //--after this it lets her take it
        public float minGap = 2f;          //--closest it can end up to another memory

        private static readonly System.Collections.Generic.List<MemoryPickup> All = new System.Collections.Generic.List<MemoryPickup>();
        private bool taken, hiding;
        private Vector3 scale;
        private float tiredUntil;
        private int hops;
        private bool hopping, hasArea;
        private SpriteRenderer sr;
        private Bounds area;
        private Rect roomRect;   //--hops never leave this (room box, a bit inside the walls)

        [Header("Hint: gold ring")]
        [Tooltip("Until the first memory is picked up, the one closest to Eco shows a gold ring under it")]
        public bool showHint = true;
        private static readonly Color GOLD = new Color(1f, 0.82f, 0.35f, 0.9f);
        private static bool firstTaken;       //--once she picks one, she understood: no more rings
        private SpriteRenderer hintRing;

        //--a new game (or a retry reloads the scene): the hint is back
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHint()
        {
            firstTaken = false;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) => firstTaken = false;
        }

        private void OnEnable() { All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        private void Start()
        {
            scale = transform.localScale;
            sr = GetComponent<SpriteRenderer>();
            //--its room limits: the assigned one, or the room it sits in
            BoxCollider2D box = room != null ? room.GetComponent<BoxCollider2D>() : GetComponentInParent<RoomSanity>() != null ? GetComponentInParent<RoomSanity>().GetComponent<BoxCollider2D>() : null;
            if (box != null)
            {
                area = box.bounds; area.Expand(-1.2f); hasArea = true;
                Bounds b = box.bounds;
                roomRect = Rect.MinMaxRect(b.min.x + 0.5f, b.min.y + 0.5f, b.max.x - 0.5f, b.max.y - 0.5f);
            }
            CreateHintRing();
        }

        //--gold ring on the floor under the paper (unlit: it glows in the dark), hidden until needed
        private void CreateHintRing()
        {
            if (!showHint) return;
            GameObject g = new GameObject("HintRing");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = Vector3.zero;
            hintRing = g.AddComponent<SpriteRenderer>();
            hintRing.sprite = EchoRipple.Ring();
            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh != null) hintRing.sharedMaterial = new Material(sh);
            if (sr != null) { hintRing.sortingLayerID = sr.sortingLayerID; hintRing.sortingOrder = sr.sortingOrder - 1; }
            hintRing.color = GOLD;
            hintRing.enabled = false;
        }

        //--only the memory closest to Eco shows its ring, while she is in the room and hasn't picked any yet
        private void UpdateHint(Vector2 feet)
        {
            if (hintRing == null) return;
            bool show = !firstTaken && !hiding && (!hasArea || roomRect.Contains(feet)) && IsClosest(feet);
            hintRing.enabled = show;
            if (!show) return;
            //--the ring breathes slowly; its size doesn't follow the paper's own pulse
            float k = 1f + 0.12f * Mathf.Sin(Time.time * 2.5f);
            float size = 1.6f / Mathf.Max(0.01f, transform.localScale.x);
            hintRing.transform.localScale = new Vector3(size * k, size * k, 1f);
            hintRing.color = new Color(GOLD.r, GOLD.g, GOLD.b, GOLD.a * (0.7f + 0.3f * Mathf.Sin(Time.time * 2.5f)));
        }

        private bool IsClosest(Vector2 feet)
        {
            float mine = Vector2.Distance(feet, transform.position);
            foreach (MemoryPickup other in All)
                if (other != this && !other.taken && other.isActiveAndEnabled && other.room == room && Vector2.Distance(feet, other.transform.position) < mine) return false;
            return true;
        }

        private void Update()
        {
            if (taken || hiding) return;
            bool tired = hops >= maxHops;
            //--tired = pulses faster, so the player reads "now!"
            float l = 1f + (tired ? 0.18f * Mathf.Sin(Time.time * 12f) : 0.12f * Mathf.Sin(Time.time * 3f));
            transform.localScale = scale * l;

            EcoLight j = EcoLight.Player;
            if (j == null || Time.timeScale == 0f) return;
            FootMarker p = j.GetComponent<FootMarker>();
            Vector2 feet = p != null ? p.FeetPoint : (Vector2)j.transform.position;
            float dist = Vector2.Distance(feet, transform.position);
            UpdateHint(feet);
            if (dist < radio)
            {
                taken = true;
                firstTaken = true;
                GameSounds.Play(GameSounds.Kind.Memory);
                if (room != null) room.MemoryTaken(this);
                gameObject.SetActive(false);
                return;
            }

            //--a small step away, never a chase
            if (!flees || hopping || hops >= maxHops || Time.time < tiredUntil) return;
            if (dist < fearRadius) StartCoroutine(Hop(feet));
        }

        private IEnumerator Hop(Vector2 feet)
        {
            Vector2 here = transform.position;
            Vector2 away = (here - feet).normalized;
            Vector2 target = here;
            //--straight away first, then a bit to the sides if a wall is in the way
            foreach (float ang in new[] { 0f, 35f, -35f, 70f, -70f })
            {
                Vector2 p = here + (Vector2)(Quaternion.Euler(0f, 0f, ang) * away) * hopDistance;
                if (CanMoveTo(p)) { target = p; break; }
            }
            if (target == here) { tiredUntil = Time.time + 0.5f; yield break; }   //--boxed in: try again in a moment
            hops++;
            hopping = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
            {
                transform.position = Vector2.Lerp(here, target, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            transform.position = target;
            tiredUntil = Time.time + 0.6f;   //--a short pause so it doesn't hop twice in a row
            hopping = false;
        }

        private bool CanMoveTo(Vector2 p)
        {
            //--never out of the room (2D check: the room box z is not the paper z)
            if (hasArea && !roomRect.Contains(p)) return false;
            //--keeps its distance from the other memories so they don't bunch up
            foreach (MemoryPickup other in All)
                if (other != this && other.isActiveAndEnabled && Vector2.Distance(p, other.transform.position) < Mathf.Max(minGap, 4f)) return false;   //--at least 4 apart
            foreach (Collider2D c in Physics2D.OverlapCircleAll(p, 0.3f))
                if (Blocks(c)) return false;   //--not on a wall or a prop
            foreach (RaycastHit2D h in Physics2D.LinecastAll(transform.position, p))
                if (Blocks(h.collider)) return false;   //--nothing solid on the way
            return !UnderProp(p);
        }

        //--a drawing in front of the paper (shelf, table, statue...) would hide it: not there
        public bool UnderProp(Vector2 p)
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            int myOrder = sr != null ? sr.sortingOrder : 0;
            foreach (SpriteRenderer other in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (other == sr || !other.enabled || other.sprite == null) continue;
                if (other.transform.IsChildOf(transform)) continue;
                if (other.GetComponentInParent<EcoLight>() != null || other.GetComponentInParent<EnemyEcho>() != null || other.GetComponentInParent<WatcherEcho>() != null) continue;
                if (other.GetComponentInParent<MemoryPickup>() != null) continue;
                Bounds b = other.bounds;
                if (b.size.x * b.size.y > 20f) continue;   //--floors and big backgrounds don't count
                if (other.sortingLayerID == (sr != null ? sr.sortingLayerID : 0) && other.sortingOrder < myOrder) continue;   //--drawn under the paper
                if (p.x > b.min.x - 0.2f && p.x < b.max.x + 0.2f && p.y > b.min.y - 0.2f && p.y < b.max.y + 0.2f) return true;
            }
            return false;
        }

        //--walls and props block it; the paper itself and Eco don't
        private bool Blocks(Collider2D c)
        {
            if (c == null || c.isTrigger) return false;
            if (c.transform.IsChildOf(transform)) return false;
            if (c.GetComponentInParent<EcoLight>() != null) return false;
            return true;
        }

        //--a watcher saw Eco: the memory fades and shows up somewhere else in the room
        public void Hide()
        {
            if (taken || hiding || !gameObject.activeInHierarchy || room == null) return;
            StartCoroutine(Relocate());
        }

        private IEnumerator Relocate()
        {
            hiding = true;
            Color c = sr != null ? sr.color : Color.white;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                if (sr != null) sr.color = new Color(c.r, c.g, c.b, 1f - t);
                yield return null;
            }
            EcoLight j = EcoLight.Player;
            Vector2 farFrom = j != null ? (Vector2)j.transform.position : (Vector2)transform.position;
            for (int i = 0; i < 30; i++)
            {
                Vector2 p = new Vector2(Random.Range(area.min.x, area.max.x), Random.Range(area.min.y, area.max.y));
                if (CanMoveTo(p) && Vector2.Distance(p, farFrom) > 4f) { transform.position = p; break; }
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                if (sr != null) sr.color = new Color(c.r, c.g, c.b, t);
                yield return null;
            }
            if (sr != null) sr.color = c;
            hiding = false;
        }
    }
}
