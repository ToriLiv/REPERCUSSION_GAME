using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--an enemy echo
    public class EnemyEcho : MonoBehaviour
    {
        public static readonly List<EnemyEcho> All = new List<EnemyEcho>();

        [Header("Chase")]
        [FormerlySerializedAs("velocidad")] public float speed = 2.2f;
        private float nextRoute;
        private Vector2 routePoint;
        [Tooltip("Extra speed when sanity is low")]
        [FormerlySerializedAs("velocidadExtraCorduraBaja")] public float lowSanityExtraSpeed = 1.2f;
        [FormerlySerializedAs("distanciaAtaque")] public float attackDistance = 0.7f;
        [FormerlySerializedAs("danio")] public float damage = 25f;
        [FormerlySerializedAs("empuje")] public float push = 0f;   //--0 = no push

        //--three kinds: the usual one, one that charges in a straight line,
        //--and one that only moves while Eco isn't looking at it
        public enum Kind { Normal, Charger, Stalker }
        [Header("Personality")]
        [FormerlySerializedAs("tipo")] public Kind kind = Kind.Normal;
        public static float chargerChance = 0f, stalkerChance = 0f;   //--set by each room
        [FormerlySerializedAs("distanciaCarga")] public float chargeDistance = 4.5f;
        [FormerlySerializedAs("avisoCarga")] //--set by each room
        public float chargeWarning = 0.55f;
        [FormerlySerializedAs("duracionCarga")] //--set by each room
        public float chargeDuration = 0.45f;
        [FormerlySerializedAs("velocidadCarga")] //--set by each room
        public float chargeSpeed = 8.5f;
        [FormerlySerializedAs("enfriamiento")] //--set by each room
        public float cooldown = 1.3f;
        private enum Phase { Follow, Warn, Charge, Rest }
        private Phase phase = Phase.Follow;
        private float phaseUntil;
        private Vector2 chargeDir;
        private Vector3 warnBase;
        [Tooltip("Hits before it fades by itself (fire undoes it sooner). 0 = never")]
        [FormerlySerializedAs("golpesMaximos")] public int maxHits = 1;
        private int hits;
        private float pauseUntil;
        private float nextWhisper;
        private static bool firstCharge = true;
        public static void NewRoom() { firstCharge = true; }

        [Header("Spawn")]
        [FormerlySerializedAs("tiempoAparicion")] public float spawnTime = 0.8f;

        private SpriteRenderer sr;
        private Light2D lamp;
        private Color colorBase = new Color(1f, 1f, 1f, 0.9f);   //--no tint: the drawing shows as it is (red eyes included)
        private float born;
        private bool dying;
        private float deathT;
        private Vector2 feetOffset;
        private bool waitingForFire;
        private float waitTime;
        [Tooltip("Seconds the echo waits at the fire edge before fading")]
        [FormerlySerializedAs("paciencia")] public float patience = 3f;

        //--brazier or lit torch: where she recovers sanity
        public static bool InFire(Vector2 p)
        {
            return LightSource.HasLightAt(p) || TorchOrderRoom.FlameNearby(p, 1.8f) || TorchSpots.Nearby(p, 1.6f);
        }

        //--where echoes can't go: same fires, but standing torches only right next to them
        //--(the corridor of room 4 is narrow: a wide circle would make every echo vanish)
        public static bool Repels(Vector2 p)
        {
            return LightSource.HasLightAt(p) || TorchOrderRoom.FlameNearby(p, 1.8f) || TorchSpots.Nearby(p, 1.2f);
        }

        public static EnemyEcho Create(EcoLight player, Vector2 position, Transform parent, Sprite[] f = null, Sprite[] b = null, Sprite[] r = null, Sprite[] l = null)
        {
            GameObject root = new GameObject("EchoEnemy");
            if (parent != null) root.transform.SetParent(parent, true);
            if (EchoNavGrid.NearestFloor(position, out Vector2 onFloor)) position = onFloor;   //--always born on the floor
            root.transform.position = new Vector3(position.x, position.y, 0f);
            root.transform.localScale = player.transform.localScale;

            SpriteRenderer srJ = player.GetComponentInChildren<SpriteRenderer>();
            SpriteRenderer copy = null;
            if (srJ != null)
            {
                GameObject owner = root;
                if (srJ.transform != player.transform)
                {
                    owner = new GameObject(srJ.gameObject.name);
                    owner.transform.SetParent(root.transform, false);
                    owner.transform.localPosition = srJ.transform.localPosition;
                    owner.transform.localScale = srJ.transform.localScale;
                }
                copy = owner.AddComponent<SpriteRenderer>();
                copy.sprite = (f != null && f.Length > 0) ? f[0] : srJ.sprite;
                copy.sharedMaterial = srJ.sharedMaterial;
                copy.sortingLayerID = srJ.sortingLayerID;
                copy.sortingOrder = srJ.sortingOrder - 1;

                DirectionSprites ds = srJ.GetComponent<DirectionSprites>();
                if (ds != null)
                {
                    DirectionSprites d2 = owner.AddComponent<DirectionSprites>();
                    bool own = f != null && f.Length > 0;
                    d2.front = own ? f : ds.front; d2.back = own ? b : ds.back;
                    d2.right = own ? r : ds.right; d2.left = own ? l : ds.left;
                    d2.squarePerSecond = ds.squarePerSecond;
                }
            }

            if (copy != null) HeightSorting.Add(copy.gameObject, -0.9f);

            Light2D lz = LightUtil.Create(root.transform, "RedGlow");
            lz.color = new Color(0.85f, 0.25f, 0.25f);
            lz.intensity = 0.45f;
            lz.pointLightInnerRadius = 0.2f;
            lz.pointLightOuterRadius = 1.6f;

            EnemyEcho e = root.AddComponent<EnemyEcho>();
            e.sr = copy;
            e.lamp = lz;
            float random = Random.value;
            e.kind = random < chargerChance ? Kind.Charger : random < chargerChance + stalkerChance ? Kind.Stalker : Kind.Normal;
            //--each kind has its own color so the player learns to read them
            //--every echo looks the same; the charger only trembles and flickers right before it dashes
            FootMarker p = player.GetComponent<FootMarker>();
            e.feetOffset = p != null ? p.feetOffset : Vector2.zero;
            return e;
        }

        private void OnEnable() { All.Add(this); born = Time.time; }
        private void OnDisable() { All.Remove(this); }

        private bool OutOfRoom(EcoLight j)
        {
            BoxCollider2D room = transform.parent != null ? transform.parent.GetComponent<BoxCollider2D>() : null;
            if (room == null || !room.isTrigger) return false;
            //--her feet, not the middle of the sprite (near the top wall the sprite pokes out of the room)
            FootMarker fm = j.GetComponent<FootMarker>();
            Vector2 p = fm != null ? fm.FeetPoint : (Vector2)j.transform.position;
            Bounds b = room.bounds;
            return p.x < b.min.x || p.x > b.max.x || p.y < b.min.y || p.y > b.max.y;
        }

        public void FadeOut() { FadeOut(false); }

        //--afterHit = it leaves right after hitting her: the rings come out red
        public void FadeOut(bool afterHit)
        {
            if (dying) return;
            dying = true;
            deathT = 0f;
            if (baseScale == Vector3.zero) baseScale = transform.localScale;
            //--after a hit the red ring already came out (EcoLight): no second ring
            if (!afterHit) EchoRipple.Spawn((Vector2)transform.position + feetOffset, sr);
        }

        //--how it leaves: a short bad-signal flicker, then it fades growing a little (the same on any frame rate)
        private void Dying()
        {
            deathT += Time.deltaTime / 0.6f;
            float t = Mathf.Clamp01(deathT);
            float alpha = 1f - t * t;
            if (t < 0.35f && Mathf.Repeat(Time.time * 22f, 1f) < 0.45f) alpha *= 0.25f;   //--flicker
            Paint(alpha);
            transform.localScale = baseScale * (1f + 0.2f * t);
            if (deathT >= 1f) Destroy(gameObject);
        }

        private void Update()
        {
            if (dying)
            {
                Dying();
                return;
            }

            float spawn = Mathf.Clamp01((Time.time - born) / spawnTime);
            Paint(spawn);

            EcoLight j = EcoLight.Player;
            if (j == null || Time.timeScale == 0f) return;

            //--echoes belong to their room: they chase her until she walks out of it, then fade
            if (OutOfRoom(j)) { FadeOut(); return; }

            if (spawn < 1f || Time.time < pauseUntil) return;

            Vector2 feet = (Vector2)transform.position + feetOffset;
            FootMarker pj = j.GetComponent<FootMarker>();
            Vector2 goal = pj != null ? pj.FeetPoint : (Vector2)j.transform.position;
            Vector2 toward = goal - feet;
            float dist = toward.magnitude;

            if (dist <= attackDistance && !Repels(goal))
            {
                Attack(j, toward);
                return;
            }

            //--if she's next to the fire, it can't reach her: it waits and, if she stays, it fades
            if (Repels(goal))
            {
                waitingForFire = true;
                waitTime += Time.deltaTime;
                if (waitTime >= patience) FadeOut();
                return;
            }
            waitingForFire = false;
            waitTime = 0f;

            float vel = speed + lowSanityExtraSpeed * (1f - j.NormalizedLight);

            if (kind == Kind.Stalker)
            {
                //--frozen while she looks at it, faster when she turns her back
                TopDownMovement tm = j.GetComponent<TopDownMovement>();
                Vector2 looks = tm != null ? tm.LastDirection : Vector2.down;
                Vector2 towardEco = -toward / Mathf.Max(dist, 0.001f);
                if (dist < 9f && Vector2.Dot(looks.normalized, -towardEco) > 0.55f)
                {
                    return;
                }
                vel *= 1.6f;
                if (Time.time > nextWhisper && dist < 7f) { nextWhisper = Time.time + Random.Range(2.5f, 4f); GameSounds.Play(GameSounds.Kind.Whisper, 0.7f); }
            }
            else if (kind == Kind.Charger && Load(feet, toward, dist)) return;

            //--follow the floor: around walls and along corridors (props are still crossed like a ghost)
            if (Time.time > nextRoute)
            {
                nextRoute = Time.time + 0.25f;
                if (EchoNavGrid.NextStep(feet, goal, out Vector2 p)) routePoint = p;
                else routePoint = feet;   //--no way through: waits instead of crossing walls
            }
            Vector2 toRoute = routePoint - feet;
            if (toRoute.magnitude < 0.15f) { nextRoute = 0f; return; }
            if (phase == Phase.Rest) vel *= 0.35f;
            Vector3 step = (Vector3)(toRoute / Mathf.Max(toRoute.magnitude, 0.001f) * vel * Time.deltaTime);
            //--never leaves the map
            if (!EchoNavGrid.Free(feet + (Vector2)step))
            {
                Vector3 onlyX = new Vector3(step.x, 0f, 0f), onlyY = new Vector3(0f, step.y, 0f);
                if (EchoNavGrid.Free(feet + (Vector2)onlyX)) step = onlyX;
                else if (EchoNavGrid.Free(feet + (Vector2)onlyY)) step = onlyY;
                else if (EchoNavGrid.Free(feet)) step = Vector3.zero;
                //--if it is off the floor it may only move towards the floor (the route already points there)
            }
            //--doesn't go into the light (but if it was born inside, it can walk out)
            if (Repels((Vector2)(transform.position + step) + feetOffset) && !Repels(feet)) return;
            transform.position += step;
        }

        //--charger: warns (shakes and glows), then dashes straight, then rests. true = it handled the movement
        private bool Load(Vector2 feet, Vector2 toward, float dist)
        {
            switch (phase)
            {
                case Phase.Follow:
                    if (dist < chargeDistance && EchoNavGrid.Free(feet + toward * 0.5f))
                    { GameSounds.Play(GameSounds.Kind.Charger); if (sr != null) warnBase = sr.transform.localPosition; phase = Phase.Warn; phaseUntil = Time.time + chargeWarning * (firstCharge ? 2f : 1f); firstCharge = false; chargeDir = toward / Mathf.Max(dist, 0.001f); }
                    return false;
                case Phase.Warn:
                    //--warning before the dash: it trembles and flickers (no red: only Eco turns red when she is hurt)
                    if (sr != null)
                    {
                        if (Mathf.Repeat(Time.time * 8f, 1f) > 0.5f) sr.color = new Color(1f, 1f, 1f, 0.35f);
                        if (sr.transform != transform)
                            sr.transform.localPosition = warnBase + (Vector3)(Random.insideUnitCircle * 0.06f);
                    }
                    if (Time.time > phaseUntil && sr != null && sr.transform != transform) sr.transform.localPosition = warnBase;
                    if (Time.time > phaseUntil) { phase = Phase.Charge; phaseUntil = Time.time + chargeDuration; }
                    return true;
                case Phase.Charge:
                    Vector3 step = (Vector3)(chargeDir * chargeSpeed * Time.deltaTime);
                    if (!EchoNavGrid.Free(feet + (Vector2)step) || Repels(feet + (Vector2)step) || Time.time > phaseUntil)
                    { phase = Phase.Rest; phaseUntil = Time.time + cooldown; return true; }
                    transform.position += step;
                    return true;
                default:
                    if (Time.time > phaseUntil) phase = Phase.Follow;
                    return false;
            }
        }

        private void Attack(EcoLight j, Vector2 toward)
        {
            EcoLight.Cause = kind == Kind.Charger ? "embestida" : kind == Kind.Stalker ? "acechador" : "eco";
            j.DrainWithHit(damage);   //--sound, camera and flash come from HitFeedback
            //--pushes her back a bit without going through walls
            Rigidbody2D rb = j.GetComponent<Rigidbody2D>();
            Vector2 dir = toward.sqrMagnitude > 0.0001f ? toward.normalized : Vector2.down;
            FootMarker pj = j.GetComponent<FootMarker>();
            Vector2 feet = pj != null ? pj.FeetPoint : (Vector2)j.transform.position;
            float dist = push;
            foreach (RaycastHit2D h in Physics2D.RaycastAll(feet, dir, push + 0.5f))
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                if (h.collider.transform.IsChildOf(j.transform)) continue;
                dist = Mathf.Min(dist, Mathf.Max(0f, h.distance - 0.5f));
            }
            Vector2 target = (Vector2)j.transform.position + dir * dist;
            RoomSanity room = RoomSanity.Active;
            if (room != null)
            {
                Bounds b = room.GetComponent<BoxCollider2D>().bounds;
                Vector2 off = (Vector2)j.transform.position - feet;
                Vector2 p = target - off;
                p.x = Mathf.Clamp(p.x, b.min.x + 0.6f, b.max.x - 0.6f);
                p.y = Mathf.Clamp(p.y, b.min.y + 0.6f, b.max.y - 0.6f);
                target = p + off;
            }
            if (push > 0f) { if (rb != null) rb.position = target; else j.transform.position = target; }
            //--it doesn't vanish after hitting: it backs off and comes again. only fire gets rid of it
            hits++;
            if (maxHits > 0 && hits >= maxHits) { FadeOut(true); return; }
            Vector2 back = -dir * 2f;
            if (EchoNavGrid.Free((Vector2)transform.position + feetOffset + back)) transform.position += (Vector3)back;
            pauseUntil = Time.time + 1.2f;
        }

        private float handoff = 1f;
        private Vector3 baseScale;

        private void Paint(float alpha)
        {
            //--gets more transparent going through walls or objects
            bool inside = false;
            foreach (Collider2D c in Physics2D.OverlapPointAll((Vector2)transform.position + feetOffset))
                if (c != null && !c.isTrigger && EcoLight.Player != null && !c.transform.IsChildOf(EcoLight.Player.transform)) { inside = true; break; }
            handoff = Mathf.MoveTowards(handoff, inside ? 0.35f : 1f, Time.deltaTime * 3f);
            alpha *= handoff;

            //--next to the fire
            float pulse = 1f;
            if (waitingForFire)
            {
                float p = Mathf.Clamp01(waitTime / Mathf.Max(0.01f, patience));
                float frequency = Mathf.Lerp(4f, 18f, p);
                float heartbeat = (Mathf.Sin(Time.time * frequency) + 1f) * 0.5f;
                alpha *= Mathf.Lerp(1f, 0.15f, p) * Mathf.Lerp(1f, 0.4f + 0.6f * heartbeat, 0.4f + 0.6f * p);
                pulse = 1f + 0.08f * heartbeat * (0.5f + p);
            }
            if (baseScale == Vector3.zero) baseScale = transform.localScale;
            if (!dying) transform.localScale = baseScale * pulse;
            if (sr != null)
            {
                Color c = colorBase;
                c.a *= alpha;
                if (Random.value < (waitingForFire ? 0.2f : 0.06f)) c.a *= 0.3f;   //--glitch blink
                sr.color = c;
            }
            if (lamp != null) lamp.intensity = 0.45f * alpha * (waitingForFire ? 2f : 1f);
        }

        //--echoes keep a little space between them so they never overlap or cross
        private void LateUpdate()
        {
            if (dying) return;
            const float space = 1.2f;
            Vector2 me = transform.position;
            Vector2 push = Vector2.zero;
            foreach (EnemyEcho other in All)
            {
                if (other == this || other == null || other.dying) continue;
                Vector2 d = me - (Vector2)other.transform.position;
                float dist = d.magnitude;
                if (dist >= space) continue;
                if (dist < 0.01f) d = Random.insideUnitCircle;
                push += d.normalized * (space - dist);
            }
            if (push == Vector2.zero) return;
            Vector2 next = me + push * Mathf.Min(1f, Time.deltaTime * 6f);
            if (EchoNavGrid.Free(next + feetOffset)) transform.position = new Vector3(next.x, next.y, transform.position.z);
        }

        public static void ClearAll()
        {
            for (int i = All.Count - 1; i >= 0; i--)
                if (All[i] != null) Destroy(All[i].gameObject);
            All.Clear();
        }
    }
}
