using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--room 2: an echo patrolling with a light cone
    public class WatcherEcho : MonoBehaviour
    {
        [FormerlySerializedAs("ronda")] public Vector2[] patrol;
        [FormerlySerializedAs("velocidadRonda")] public float patrolSpeed = 1.8f;
        [FormerlySerializedAs("velocidadPersecucion")] public float chaseSpeed = 3.3f;
        [FormerlySerializedAs("distanciaVista")] public float sightDistance = 5f;
        [FormerlySerializedAs("anguloVista")] public float viewAngle = 60f;
        [Tooltip("Seconds in the cone before she's spotted")]
        [FormerlySerializedAs("reaccion")] public float reaction = 0.45f;
        [FormerlySerializedAs("castigoVista")] public float sightPenalty = 10f;
        [FormerlySerializedAs("castigoGolpe")] public float hitPenalty = 15f;
        [FormerlySerializedAs("sala")] public InsecurityRoom room;

        private enum State { Patrol, Chase, Return, Investigate }
        private State state = State.Patrol;
        public bool IsChasing => state == State.Chase;   //--read by the playtest bot
        private int point;
        private Vector2 gaze = Vector2.down;
        private float chasingSince, lastPenalty = -10f;
        private Light2D cone;
        private Vector2 suspicion;
        private float ignoreUntil;
        private float investigateUntil;
        private float alertUntil;
        private float doubt;   //--time watching her before the "!"
        private TextMeshPro prompt;
        private SpriteRenderer sr;

        public bool Chasing => state == State.Chase;

        //--when everyone looks at her it chases even without seeing
        public void Alert(float seconds)
        {
            alertUntil = Time.time + seconds;
            ignoreUntil = 0f;
            state = State.Chase;
            chasingSince = Time.time;
        }

        //--crowd whispers send it to check where Eco is
        public void Investigate(Vector2 point)
        {
            if (state == State.Chase) return;
            suspicion = point;
            investigateUntil = -1f;
            state = State.Investigate;
        }

        public void Prepare(Sprite[] f, Sprite[] b, Sprite[] r, Sprite[] l, int layer, int order)
        {
            GameObject body = new GameObject("Body");
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            sr = body.AddComponent<SpriteRenderer>();
            sr.sortingLayerID = layer;
            sr.sortingOrder = order;
            if (f != null && f.Length > 0)
            {
                sr.sprite = f[0];
                DirectionSprites ds = body.AddComponent<DirectionSprites>();
                ds.front = f; ds.back = b; ds.right = r; ds.left = l;
            }
            sr.color = new Color(1f, 1f, 1f, 0.9f);
            HeightSorting.Add(body, -0.9f);
        }

        private Bounds roomArea;
        private bool hasRoom, leaving;

        private void Start()
        {
            BoxCollider2D roomBox = GetComponentInParent<RoomSanity>() != null ? GetComponentInParent<RoomSanity>().GetComponent<BoxCollider2D>() : null;
            if (roomBox != null) { roomArea = roomBox.bounds; hasRoom = true; }
            if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.color = new Color(0.62f, 0.62f, 0.75f, 0.85f);

            //--vision cone
            GameObject g = new GameObject("VisionCone");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            cone = g.AddComponent<Light2D>();
            cone.lightType = Light2D.LightType.Point;
            cone.pointLightInnerRadius = 0f;
            cone.pointLightOuterRadius = sightDistance;
            cone.pointLightOuterAngle = viewAngle;
            cone.pointLightInnerAngle = viewAngle * 0.7f;
            cone.falloffIntensity = 0.6f;

            //--"?" / "!" over the head
            GameObject a = new GameObject("Alert");
            a.transform.SetParent(transform, false);
            a.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            prompt = a.AddComponent<TextMeshPro>();
            GameObject m = GameObject.Find("Message");
            TMP_Text reference = m != null ? m.GetComponentInChildren<TMP_Text>(true) : null;
            if (reference != null) prompt.font = reference.font;
            prompt.fontSize = 5f;
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.rectTransform.sizeDelta = new Vector2(2f, 1.5f);
            prompt.text = "";
            MeshRenderer mr = prompt.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 30000;

            if (patrol == null || patrol.Length == 0) patrol = new[] { (Vector2)transform.position };
        }

        private void Update()
        {
            if (Time.timeScale == 0f || leaving) return;
            EcoLight j = EcoLight.Player;
            Vector2 yo = transform.position;
            Vector2 feet = yo;
            if (j != null)
            {
                FootMarker p = j.GetComponent<FootMarker>();
                feet = p != null ? p.FeetPoint : (Vector2)j.transform.position;
            }

            //--the fire is a breather, like in the other rooms: a watcher that walks into a flame burns
            //--(it fades and comes back to its post), and while she stands by a flame nobody can spot her
            if (Time.time > burnCooldown && EnemyEcho.InFire(yo)) { Burn(); return; }
            herInFire = j != null && EnemyEcho.InFire(feet);
            if (herInFire && state == State.Chase) { state = State.Return; alertUntil = 0f; }

            switch (state)
            {
                case State.Patrol:
                    Move(patrol[point], patrolSpeed);
                    if (Vector2.Distance(yo, patrol[point]) < 0.1f) point = (point + 1) % patrol.Length;
                    Watch(j, feet);
                    break;

                case State.Chase:
                    //--she left the room: the watcher can't follow, it fades and goes back to its spot
                    if (hasRoom && !roomArea.Contains(new Vector3(feet.x, feet.y, roomArea.center.z))) { StartCoroutine(FadeHome()); return; }
                    Move(feet, chaseSpeed);
                    if (j != null && Vector2.Distance(yo, feet) < 0.7f)
                    {
                        EcoLight.Cause = "vigia";
                        j.DrainWithHit(hitPenalty, false);   //--room 2 keeps its own hit
                        GameSounds.Play(GameSounds.Kind.Trap, 0.8f);
                        TopDownCamera.Kick(0.2f);
                        HitFeedback.BlinkOnly(j);
                        //--like the other rooms: a hit lets an echo out
                        if (RoomSanity.Active != null) RoomSanity.Active.ReleaseEcho();
                        ignoreUntil = Time.time + 2f;   //--after hitting her it leaves her alone a while
                        state = State.Return;
                        alertUntil = 0f;
                    }
                    //--loses her if she hides behind a wall or goes away (chases a bit longer than before)
                    if (Time.time > alertUntil && Time.time - chasingSince > 3.5f && !InCone(feet, 1.4f) && Vector2.Distance(yo, feet) > 4.5f)
                        state = State.Return;
                    if (Time.time > alertUntil && Time.time - chasingSince > 8f) state = State.Return;
                    break;

                case State.Investigate:
                    Move(suspicion, patrolSpeed * 1.5f);
                    Watch(j, feet);
                    if (state != State.Investigate) break;
                    if (investigateUntil < 0f && Vector2.Distance(yo, suspicion) < 0.2f) investigateUntil = Time.time + 2f;
                    if (investigateUntil > 0f)
                    {
                        gaze = Quaternion.Euler(0f, 0f, 120f * Time.deltaTime) * gaze;   //--looks around
                        if (Time.time > investigateUntil) state = State.Return;
                    }
                    break;

                case State.Return:
                    Move(patrol[point], patrolSpeed * 1.3f);
                    Watch(j, feet);
                    if (state == State.Return && Vector2.Distance(yo, patrol[point]) < 0.1f) state = State.Patrol;
                    break;
            }

            UpdateCone();
        }

        private bool herInFire;
        private float burnCooldown;   //--after coming back it can't burn again at once (its post may be near a flame)

        //--burned by a flame: red ring, then it fades and reappears at its post (FadeHome)
        private void Burn()
        {
            EchoRipple.Spawn(transform.position, sr, EchoRipple.RED);
            burnCooldown = Time.time + 4f;
            StartCoroutine(FadeHome());
        }

        //--inside the cone
        private void Watch(EcoLight j, Vector2 feet)
        {
            if (j == null) return;
            if (herInFire) { doubt = Mathf.MoveTowards(doubt, 0f, Time.deltaTime * 0.8f); return; }   //--the fire hides her
            bool near = Vector2.Distance(transform.position, feet) < 1.2f && Time.time >= ignoreUntil;
            if (InCone(feet, 1f) || near)
            {
                doubt += Time.deltaTime * (near ? 3f : 1f);
                if (doubt >= reaction) Discover(j);
            }
            else doubt = Mathf.MoveTowards(doubt, 0f, Time.deltaTime * 0.8f);
        }

        private void UpdateCone()
        {
            if (cone != null)
            {
                float ang = Mathf.Atan2(gaze.y, gaze.x) * Mathf.Rad2Deg - 90f;
                cone.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                bool chases = state == State.Chase;
                Color normal = new Color(1f, 0.85f, 0.45f), alert = new Color(1f, 0.2f, 0.15f);
                cone.color = chases ? alert : Color.Lerp(normal, alert, Mathf.Clamp01(doubt / Mathf.Max(0.01f, reaction)));
                cone.intensity = chases ? 1.1f : 0.9f;
                cone.pointLightOuterAngle = chases ? 360f : viewAngle;
                cone.pointLightOuterRadius = chases ? 2f : sightDistance;
            }
            if (prompt != null)
            {
                if (state == State.Chase) { prompt.text = "!"; prompt.color = new Color(1f, 0.25f, 0.2f); }
                else if (doubt > 0.05f || state == State.Investigate) { prompt.text = "?"; prompt.color = new Color(1f, 0.9f, 0.5f); }
                else prompt.text = "";
            }
        }

        private System.Collections.IEnumerator FadeHome()
        {
            leaving = true;
            Color c = sr != null ? sr.color : Color.white;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                if (sr != null) sr.color = new Color(c.r, c.g, c.b, c.a * (1f - t));
                yield return null;
            }
            transform.position = patrol[point];
            state = State.Patrol;
            alertUntil = 0f;
            doubt = 0f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                if (sr != null) sr.color = new Color(c.r, c.g, c.b, c.a * t);
                yield return null;
            }
            if (sr != null) sr.color = c;
            leaving = false;
        }

        private void Move(Vector2 target, float vel)
        {
            Vector2 yo = transform.position;
            Vector2 d = target - yo;
            if (d.sqrMagnitude < 0.0001f) return;
            gaze = Vector2.Lerp(gaze, d.normalized, Time.deltaTime * 6f).normalized;
            transform.position = Vector2.MoveTowards(yo, target, vel * Time.deltaTime);
        }

        //--inside the cone?
        private bool InCone(Vector2 feet, float factor)
        {
            if (Time.time < ignoreUntil) return false;
            Vector2 yo = transform.position;
            Vector2 toward = feet - yo;
            float dist = toward.magnitude;
            if (dist > sightDistance * factor) return false;
            if (dist > 0.5f && Vector2.Angle(gaze, toward) > viewAngle * 0.5f) return false;
            foreach (RaycastHit2D h in Physics2D.RaycastAll(yo, toward.normalized, dist))
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (EcoLight.Player != null && h.collider.transform.IsChildOf(EcoLight.Player.transform)) continue;
                return false;
            }
            return true;
        }

        private void Discover(EcoLight j)
        {
            state = State.Chase;
            chasingSince = Time.time;
            doubt = 0f;
            if (Time.time - lastPenalty > 3f)
            {
                lastPenalty = Time.time;
                GameSounds.Play(GameSounds.Kind.Spotted);
                EcoLight.Cause = "vigia";
                j.Drain(sightPenalty);
                if (room != null) room.Spotted();
            }
        }
    }
}
