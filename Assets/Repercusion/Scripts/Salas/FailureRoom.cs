using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--room 3 - failure
    [RequireComponent(typeof(BoxCollider2D))]
    public class FailureRoom : MonoBehaviour
    {
        [FormerlySerializedAs("rejaEntrada")] public Door entranceGate;
        [FormerlySerializedAs("rejaSalida")] public Door exitGate;
        [FormerlySerializedAs("puntoEntrada")] public Transform entryPoint;
        [Tooltip("Point right in front of the exit gate")]
        [FormerlySerializedAs("salida")] public Transform exit;
        [FormerlySerializedAs("llave")] public Transform key;
        [FormerlySerializedAs("lucesSala")] public Light2D[] roomLights;
        [FormerlySerializedAs("ecoFrente")] public Sprite[] echoFront;
        [FormerlySerializedAs("ecoEspalda")] public Sprite[] echoBack;
        [FormerlySerializedAs("ecoDerecha")] public Sprite[] echoRight;
        [FormerlySerializedAs("ecoIzquierda")] public Sprite[] echoLeft;

        [Header("Chase")]
        [Range(0, 10)] [FormerlySerializedAs("maxEcos")] public int maxEchoes = 6;
        [FormerlySerializedAs("intervaloEcos")] public float echoInterval = 1.3f;
        [FormerlySerializedAs("velocidadEcos")] public float echoSpeed = 3.2f;
        [Tooltip("Echoes that burst out when taking the key")]
        [FormerlySerializedAs("ecosDeGolpe")] public int echoBurst = 3;
        [FormerlySerializedAs("radioLlave")] public float keyRadius = 0.9f;
        [FormerlySerializedAs("terminaDemo")] public bool endsDemo = false;

        [Header("Room collapse")]
        [FormerlySerializedAs("intervaloDerrumbe")] public float collapseInterval = 1.8f;
        [FormerlySerializedAs("avisoDerrumbe")] public float collapseWarning = 0.8f;
        [FormerlySerializedAs("danioDerrumbe")] public float collapseDamage = 10f;
        [FormerlySerializedAs("maxRocas")] public int maxRocks = 6;
        private float nextCollapse;
        private int floorLayer, floorOrder;
        private bool gateAlreadyClosed;
        private float keyTakenAt;
        private readonly List<GameObject> roomRocks = new List<GameObject>();

        private bool inside, entranceClosed, hasKey, left;
        private float nextEcho;
        private Bounds area;
        private readonly List<EnemyEcho> echoes = new List<EnemyEcho>();

        [Header("Key (focus of the room)")]
        [FormerlySerializedAs("tamLlave")] public float keySize = 1.4f;
        private Vector3 keyBase;
        private SpriteRenderer halo;
        private Light2D keyLight;
        private float nextFlash;
        private static Sprite smooth;

        private void Start()
        {
            area = GetComponent<BoxCollider2D>().bounds;
            if (exitGate != null) { exitGate.manual = true; exitGate.SetOpen(false); }

            if (Checkpoint.Room >= 4)
            {
                //--already passed: key taken and exit open
                if (exitGate != null) exitGate.SetOpen(true);
                if (key != null) key.gameObject.SetActive(false);
                RoomSanity c = GetComponent<RoomSanity>(); if (c != null) c.enabled = false;
                enabled = false;
                return;
            }
            PrepareKey();
            HideProps();
            if (Checkpoint.Room == 3 && EcoLight.Player != null && entryPoint != null)
            {
                GameManager.Teleport(EcoLight.Player.gameObject, entryPoint.position);
                if (Camera.main != null)
                    Camera.main.transform.position = new Vector3(entryPoint.position.x, entryPoint.position.y, Camera.main.transform.position.z);
                CloseEntrance();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!enabled) return;
            EcoLight j = other.GetComponentInParent<EcoLight>();
            if (j == null || inside) return;
            inside = true;
            j.Fill();
            EnemyEcho.ClearAll();
            if (entryPoint != null) Checkpoint.Save(3, entryPoint.position);
            Goal("Toma la llave");
            StartCoroutine(Instructions());
        }

        private IEnumerator Instructions()
        {
            yield return new WaitForSeconds(RoomTitle.Duration);
            if (!hasKey) GameManager.Message("Aquí todo parece fácil.", 3f);
            yield break;
        }

        private void Update()
        {
            EcoLight j = EcoLight.Player;
            if (j == null || !inside || Time.timeScale == 0f) return;
            Vector2 feet = Feet(j);

            if (!entranceClosed && entryPoint != null && Vector2.Distance(feet, entryPoint.position) > 1.5f)
                CloseEntrance();

            if (!hasKey)
            {
                if (key != null)
                {
                    AnimateKey();
                    if (Vector2.Distance(feet, key.position) < keyRadius) StartCoroutine(TakeKey());
                }
                return;
            }

            //--echoes coming out of corners chasing her
            echoes.RemoveAll(e => e == null);
            if (!left && Time.time > nextEcho && echoes.Count < maxEchoes)
            {
                nextEcho = Time.time + echoInterval;
                EnemyEcho e = EnemyEcho.Create(j, Corner(feet), transform, echoFront, echoBack, echoRight, echoLeft);
                if (e != null) { e.speed = echoSpeed; e.damage = 15f; echoes.Add(e); }
            }

            //--rubble falls ahead of her, leaving rocks that block the way
            if (!left && Time.time > nextCollapse)
            {
                nextCollapse = Time.time + collapseInterval;
                Rigidbody2D rb = j.GetComponent<Rigidbody2D>();
                Vector2 vel = rb != null ? rb.linearVelocity : Vector2.zero;
                StartCoroutine(Collapse(feet + vel * 0.7f + Random.insideUnitCircle * 1.2f));
            }

            //--first time she gets near the exit, the gate slams shut for a moment
            if (!gateAlreadyClosed && Time.time - keyTakenAt > 5f && exit != null && Vector2.Distance(feet, exit.position) < 3f)
            {
                gateAlreadyClosed = true;
                StartCoroutine(ExitSlam());
            }

            if (!left && exit != null && Vector2.Distance(feet, exit.position) < 1.3f)
            {
                left = true;
                foreach (EnemyEcho e in echoes) if (e != null) e.FadeOut();
                RoomSanity c = GetComponent<RoomSanity>(); if (c != null) c.enabled = false;
                if (endsDemo) GameManager.Message("Escapaste. Fin de la demo.", 4f);
                else GameManager.Message("No te detengas… ¡sigue corriendo!", 2.5f);
            }
        }

        //--debug: take the key without walking to it
        public void DebugTakeKey() { if (enabled && inside && !hasKey) StartCoroutine(TakeKey()); }

        private IEnumerator TakeKey()
        {
            if (hasKey) yield break;
            hasKey = true;
            if (key != null) key.gameObject.SetActive(false);
            if (halo != null) Destroy(halo.gameObject);
            GameSounds.Play(GameSounds.Kind.Key);
            Goal("¡Huye a la salida!");
            GameManager.Message("Tenías la llave… y aun así algo salió mal.", 2.5f);
            TopDownCamera.Kick(0.35f);
            BackgroundMusic.Chase();
            if (exitGate != null) exitGate.SetOpen(true);
            //--it builds up in phases: first rubble, then echoes, then the gate
            keyTakenAt = Time.time;
            nextEcho = Time.time + 1.5f;   //--echoes come quickly: she can't just run out before they show up
            nextCollapse = Time.time + 0.8f;
            //--older scenes saved softer values: never below these
            maxEchoes = Mathf.Max(maxEchoes, 8);
            echoInterval = Mathf.Min(echoInterval, 1.3f);
            echoSpeed = Mathf.Max(echoSpeed, 3.2f);
            StartCoroutine(Wave());

            //--torches dim smoothly to half (no on/off strobe)
            float[] from = new float[roomLights.Length];
            for (int i = 0; i < roomLights.Length; i++) if (roomLights[i] != null) from[i] = roomLights[i].intensity;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f)
            {
                for (int i = 0; i < roomLights.Length; i++)
                {
                    if (roomLights[i] == null) continue;
                    float target = from[i] * ((i % 2 == 0) ? 0.35f : 0.7f);
                    float wobble = 1f + 0.12f * Mathf.Sin(t * 9f + i) * (1f - t);
                    roomLights[i].intensity = Mathf.Lerp(from[i], target, t) * wobble;
                }
                yield return null;
            }
            for (int i = 0; i < roomLights.Length; i++)
                if (roomLights[i] != null) roomLights[i].intensity = from[i] * ((i % 2 == 0) ? 0.35f : 0.7f);
            yield return new WaitForSeconds(1.8f);
            GameManager.Message("Tus fracasos vienen por ti.", 2.5f);
        }

        //--everything solid inside the room turns invisible: it only shows up when she bumps into it
        private void HideProps()
        {
            foreach (Collider2D c in Physics2D.OverlapBoxAll(area.center, area.size, 0f))
            {
                if (c.isTrigger || c is UnityEngine.Tilemaps.TilemapCollider2D || c is CompositeCollider2D) continue;
                if (c.GetComponentInParent<EcoLight>() != null || c.GetComponentInParent<Door>() != null) continue;
                if (c.GetComponentInChildren<Light2D>() != null) continue;   //--lit things (braziers) stay visible
                if (key != null && c.transform.IsChildOf(key)) continue;
                if (c.GetComponent<HiddenProp>() != null) continue;
                if (c.GetComponent<SpriteRenderer>() == null && c.transform.childCount > 0) { SplitGroup(c); continue; }
                c.gameObject.AddComponent<HiddenProp>().Hide();
            }
        }

        //--a group blocker (one wide collider, the furniture drawn as children) doesn't match the drawings,
        //--so each piece gets its own collider at its feet and shows up on its own
        private static void SplitGroup(Collider2D group)
        {
            group.enabled = false;
            foreach (Transform piece in group.transform)
            {
                SpriteRenderer sr = piece.GetComponent<SpriteRenderer>();
                if (sr == null || sr.sprite == null) continue;
                BoxCollider2D box = piece.GetComponent<BoxCollider2D>();
                if (box == null)
                {
                    box = piece.gameObject.AddComponent<BoxCollider2D>();
                    Vector2 size = sr.sprite.bounds.size;
                    box.size = new Vector2(size.x * 0.85f, Mathf.Min(0.45f, size.y * 0.3f));
                    box.offset = new Vector2(sr.sprite.bounds.center.x, sr.sprite.bounds.min.y + box.size.y * 0.5f);
                }
                piece.gameObject.AddComponent<HiddenProp>().Hide();
            }
        }

        private void PrepareKey()
        {
            if (key == null) return;
            keyBase = key.position;
            keyLight = key.GetComponentInChildren<Light2D>(true);
            if (keyLight != null) { keyLight.color = new Color(1f, 0.82f, 0.4f); keyLight.pointLightOuterRadius = Mathf.Max(keyLight.pointLightOuterRadius, 4.5f); }
            SpriteRenderer sr = key.GetComponentInChildren<SpriteRenderer>();
            //--gold halo on the floor under the key
            GameObject h = new GameObject("KeyHalo");
            h.transform.SetParent(transform, true);
            h.transform.position = keyBase + new Vector3(0f, -0.55f, 0f);
            halo = h.AddComponent<SpriteRenderer>();
            halo.sprite = Smooth();
            halo.color = new Color(1f, 0.8f, 0.35f, 0.5f);
            if (sr != null) { halo.sortingLayerID = sr.sortingLayerID; halo.sortingOrder = sr.sortingOrder - 1; }
            floorLayer = halo.sortingLayerID; floorOrder = halo.sortingOrder;
        }

        //--key floats, spins a bit, pulses and sparkles
        private void AnimateKey()
        {
            float t = Time.time;
            key.position = keyBase + new Vector3(0f, 0.18f * Mathf.Sin(t * 2f), 0f);
            key.localScale = Vector3.one * keySize * (1f + 0.08f * Mathf.Sin(t * 4f));
            key.rotation = Quaternion.Euler(0f, 0f, 8f * Mathf.Sin(t * 1.3f));
            if (halo != null)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(t * 2f);
                halo.transform.localScale = new Vector3(2.2f + 0.4f * k, (2.2f + 0.4f * k) * 0.45f, 1f);
                halo.color = new Color(1f, 0.8f, 0.35f, 0.3f + 0.25f * (1f - k));
            }
            if (keyLight != null) keyLight.intensity = 1.4f + 0.5f * Mathf.Sin(t * 4f);
            if (t > nextFlash) { nextFlash = t + Random.Range(0.25f, 0.6f); StartCoroutine(Sparkle()); }
        }

        private IEnumerator Sparkle()
        {
            if (key == null || halo == null) yield break;
            GameObject g = new GameObject("KeySparkle");
            g.transform.SetParent(transform, true);
            Vector3 p = key.position + (Vector3)(Random.insideUnitCircle * 0.6f);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = Smooth();
            sr.sortingLayerID = halo.sortingLayerID; sr.sortingOrder = halo.sortingOrder + 3;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                if (g == null) yield break;
                g.transform.position = p + new Vector3(0f, t * 0.7f, 0f);
                float s = 0.18f * Mathf.Sin(t * Mathf.PI);
                g.transform.localScale = new Vector3(s, s, 1f);
                sr.color = new Color(1f, 0.92f, 0.6f, 1f - t);
                yield return null;
            }
            Destroy(g);
        }

        private static Sprite Smooth()
        {
            if (smooth != null) return smooth;
            const int n = 64;
            Texture2D tx = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d); a *= a;
                    tx.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tx.Apply();
            smooth = Sprite.Create(tx, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return smooth;
        }

        //--a corner far from her, inside the room
        //--a burst of echoes from different corners right after taking the key
        private IEnumerator Wave()
        {
            yield return new WaitForSeconds(1f);   //--first burst almost right away
            EcoLight j = EcoLight.Player;
            if (j == null) yield break;
            Vector2[] corners =
            {
                new Vector2(area.min.x + 1f, area.min.y + 1f), new Vector2(area.max.x - 1f, area.min.y + 1f),
                new Vector2(area.min.x + 1f, area.max.y - 1f), new Vector2(area.max.x - 1f, area.max.y - 1f),
            };
            Vector2 feet = Feet(j);
            System.Array.Sort(corners, (a, b) => Vector2.Distance(b, feet).CompareTo(Vector2.Distance(a, feet)));
            int burst = Mathf.Max(echoBurst, 3);   //--at least three from the corners
            for (int i = 0; i < burst && i < corners.Length && !left; i++)
            {
                EnemyEcho e = EnemyEcho.Create(j, corners[i], transform, echoFront, echoBack, echoRight, echoLeft);
                if (e != null) { e.speed = echoSpeed; e.damage = 15f; echoes.Add(e); }
                yield return new WaitForSeconds(0.25f);
            }
            //--one more a moment later, from the corner nearest the exit: she has to keep moving
            yield return new WaitForSeconds(2f);
            if (!left && exit != null && j != null)
            {
                System.Array.Sort(corners, (a, b) => Vector2.Distance(a, exit.position).CompareTo(Vector2.Distance(b, exit.position)));
                EnemyEcho late = EnemyEcho.Create(j, corners[0], transform, echoFront, echoBack, echoRight, echoLeft);
                if (late != null) { late.speed = echoSpeed; late.damage = 15f; echoes.Add(late); }
            }
            nextEcho = Time.time + echoInterval;
        }

        private Vector2 Corner(Vector2 feet)
        {
            Vector2[] corners =
            {
                new Vector2(area.min.x + 1f, area.min.y + 1f), new Vector2(area.max.x - 1f, area.min.y + 1f),
                new Vector2(area.min.x + 1f, area.max.y - 1f), new Vector2(area.max.x - 1f, area.max.y - 1f),
            };
            Vector2 best = corners[0]; float d = -1f;
            foreach (Vector2 e in corners)
            {
                float dist2 = Vector2.Distance(e, feet) + Random.Range(0f, 3f);
                if (dist2 > d) { d = dist2; best = e; }
            }
            return best;
        }

        private IEnumerator ExitSlam()
        {
            if (exitGate == null) yield break;
            exitGate.SetOpen(false);
            TopDownCamera.Kick(0.4f);
            GameManager.Message("¿Creíste que sería tan fácil?", 2f);
            yield return new WaitForSeconds(2.5f);
            exitGate.SetOpen(true);
        }

        //--shadow grows as a warning, then the rock lands
        private IEnumerator Collapse(Vector2 p)
        {
            p.x = Mathf.Clamp(p.x, area.min.x + 1f, area.max.x - 1f);
            p.y = Mathf.Clamp(p.y, area.min.y + 1f, area.max.y - 1f);
            if (!EchoNavGrid.Free(p)) yield break;
            if (exit != null && Vector2.Distance(p, exit.position) < 2.2f) yield break;
            if (entryPoint != null && Vector2.Distance(p, entryPoint.position) < 2f) yield break;

            SpriteRenderer srJ = EcoLight.Player != null ? EcoLight.Player.GetComponentInChildren<SpriteRenderer>() : null;
            int layer = srJ != null ? srJ.sortingLayerID : 0;
            GameObject shadow = new GameObject("RubbleShadow");
            shadow.transform.SetParent(transform, true);
            shadow.transform.position = p;
            SpriteRenderer ss = shadow.AddComponent<SpriteRenderer>();
            ss.sprite = Smooth(); ss.sortingLayerID = floorLayer; ss.sortingOrder = floorOrder;
            for (float t = 0f; t < 1f; t += Time.deltaTime / collapseWarning)
            {
                float s = Mathf.Lerp(0.3f, 1.3f, t);
                shadow.transform.localScale = new Vector3(s, s * 0.55f, 1f);
                ss.color = new Color(0f, 0f, 0f, 0.25f + 0.45f * t);
                yield return null;
            }
            Destroy(shadow);
            if (left) yield break;
            TopDownCamera.Kick(0.15f);
            GameSounds.Play(GameSounds.Kind.Collapse, 0.8f);

            //--hit if she's under it
            EcoLight j = EcoLight.Player;
            bool crushedHer = j != null && Vector2.Distance(Feet(j), p) < 0.75f;
            if (crushedHer) { EcoLight.Cause = "derrumbe"; j.DrainWithHit(collapseDamage); }

            //--a rock stays (not on top of her, she'd get stuck)
            if (crushedHer) yield break;
            roomRocks.RemoveAll(r => r == null);
            if (roomRocks.Count >= maxRocks) { Destroy(roomRocks[0]); roomRocks.RemoveAt(0); }
            GameObject rock = new GameObject("FallenRock");
            rock.transform.SetParent(transform, true);
            rock.transform.position = p;
            rock.transform.localScale = Vector3.one * 1.3f;
            SpriteRenderer sr = rock.AddComponent<SpriteRenderer>();
            sr.sprite = ChaseRoom.Rock(Random.Range(0, 4));
            sr.sortingLayerID = layer;
            HeightSorting.Add(rock, -0.3f);
            BoxCollider2D bc = rock.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(0.5f, 0.3f); bc.offset = new Vector2(0f, -0.1f);
            roomRocks.Add(rock);
        }

        private void CloseEntrance()
        {
            entranceClosed = true;
            if (entranceGate != null) { entranceGate.manual = true; entranceGate.stayOpen = false; entranceGate.SetOpen(false); }
        }

        private void Goal(string text)
        {
            GameObject o = GameObject.Find("ObjectiveLabel");
            TMPro.TMP_Text t = o != null ? o.GetComponent<TMPro.TMP_Text>() : null;
            if (t != null) t.text = text;
        }

        private static Vector2 Feet(EcoLight j)
        {
            FootMarker p = j.GetComponent<FootMarker>();
            return p != null ? p.FeetPoint : (Vector2)j.transform.position;
        }
    }
}
