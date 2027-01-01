using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--room 4 - the chase
    [RequireComponent(typeof(BoxCollider2D))]
    public class ChaseRoom : MonoBehaviour
    {
        [FormerlySerializedAs("rejaEntrada")] public Door entranceGate;
        [FormerlySerializedAs("puertaFinal")] public Door finalDoor;
        [FormerlySerializedAs("puntoEntrada")] public Transform entryPoint;
        [Tooltip("Point in front of the final door")]
        [FormerlySerializedAs("meta")] public Transform goal;
        [FormerlySerializedAs("luces")] public Light2D[] lights;
        [FormerlySerializedAs("ecoFrente")] public Sprite[] echoFront;
        [FormerlySerializedAs("ecoEspalda")] public Sprite[] echoBack;
        [FormerlySerializedAs("ecoDerecha")] public Sprite[] echoRight;
        [FormerlySerializedAs("ecoIzquierda")] public Sprite[] echoLeft;

        [Header("Echo wall")]
        [FormerlySerializedAs("velocidadInicial")] public float startSpeed = 2.3f;
        [FormerlySerializedAs("velocidadFinal")] public float finalSpeed = 3.3f;
        [Tooltip("Never falls further behind than this")]
        [FormerlySerializedAs("distanciaMaxima")] public float maxDistance = 9f;
        [FormerlySerializedAs("danioPorSegundo")] public float damagePerSecond = 30f;

        [Header("Loose echoes")]
        [FormerlySerializedAs("intervaloEcos")] public float echoInterval = 1.8f;
        [FormerlySerializedAs("maxEcos")] public int maxEchoes = 4;
        [FormerlySerializedAs("velocidadEcos")] public float echoSpeed = 3f;

        [Header("Rubble")]
        [FormerlySerializedAs("intervaloEscombros")] public float rubbleInterval = 1.2f;
        [FormerlySerializedAs("danioEscombro")] public float rubbleDamage = 10f;

        [Header("Ending")]
        [FormerlySerializedAs("escenaAlTerminar")] public string sceneOnFinish = "MenuPrincipal";

        [Header("Don't look back")]
        [Tooltip("Extra shadow speed while Eco looks back")]
        [FormerlySerializedAs("castigoMirarAtras")] public float lookBackPenalty = 2.5f;
        private bool lookHint, finalStretch;
        private float nextRain;
        private Light2D goalLight;

        private bool inside, entranceClosed, finished;
        private float wallStart;
        private float front, nextEcho, nextRubble, nextHit;
        private Bounds area;
        private SpriteRenderer wall;
        private readonly List<SpriteRenderer> horde = new List<SpriteRenderer>();
        private readonly List<Vector3> hordeBase = new List<Vector3>();
        private readonly List<float> hordeSize = new List<float>();
        private Light2D hordeGlow;
        private SpriteRenderer fill;
        private static Sprite white;
        private static Material noLight;
        private int layer, floorOrder;
        private static Sprite circle, gradient;
        private readonly List<EnemyEcho> echoes = new List<EnemyEcho>();

        private void Start()
        {
            area = GetComponent<BoxCollider2D>().bounds;
            TorchCollider();
            if (finalDoor != null) { finalDoor.manual = true; finalDoor.SetOpen(false); }

            if (Checkpoint.Room == 4 && EcoLight.Player != null && entryPoint != null)
            {
                GameManager.Teleport(EcoLight.Player.gameObject, entryPoint.position);
                if (Camera.main != null)
                    Camera.main.transform.position = new Vector3(entryPoint.position.x, entryPoint.position.y, Camera.main.transform.position.z);
                CloseEntrance();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            EcoLight j = other.GetComponentInParent<EcoLight>();
            if (j == null || inside) return;
            inside = true;
            j.Fill();
            if (entryPoint != null) Checkpoint.Save(4, entryPoint.position);
            //--first the rules (the game waits until she closes the card), then the chapter banner
            InstructionCard.ShowChapter("room4", "IV", "La aceptación",
                "Corre por el pasillo hasta la puerta del fondo.",
                "Los ecos le temen al fuego.",
                "No mires atrás.");
            //--the old chapter banner is no longer used: the card carries the chapter

            SpriteRenderer sr = j.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) { layer = sr.sortingLayerID; floorOrder = sr.sortingOrder - 2; }
            //--the shadow starts further back so there's time to react (also after a retry)
            front = Mathf.Min(area.min.x - 2f, Feet(j).x - 7f);
            CreateWall();
            TopDownCamera.Shake = 0.035f;
            TopDownCamera.Kick(0.4f);
            BackgroundMusic.Chase();
            wallStart = Time.time + 1.5f;
            nextEcho = Time.time + 2.5f;
            nextRubble = Time.time + 3f;
            nextRain = Time.time + 6f;
            //--a warm light at the exit: the goal is always visible
            Vector3 exitP = finalDoor != null ? finalDoor.transform.position : (goal != null ? goal.position : area.max);
            goalLight = LightUtil.Create(transform, "ExitGlow");
            if (goalLight != null) { goalLight.transform.position = exitP; goalLight.color = new Color(1f, 0.85f, 0.6f); goalLight.intensity = 0.4f; goalLight.pointLightOuterRadius = 3f; }
            StartCoroutine(Messages());
        }

        private IEnumerator Messages()
        {
            yield return new WaitForSeconds(RoomTitle.Duration * 0.7f);
            //--the entry card already says it: no message on top
            yield break;
        }

        private int quotesSaid;   //--story quotes already shown in this run of the corridor

        private void Update()
        {
            EcoLight j = EcoLight.Player;
            if (j == null || !inside || finished || Time.timeScale == 0f) return;
            Vector2 feet = Feet(j);

            if (!entranceClosed && entryPoint != null && feet.x > entryPoint.position.x + 2f) CloseEntrance();

            //--the wall speeds up the further she goes (and waits a moment at the start)
            float progress = Mathf.InverseLerp(area.min.x, area.max.x, feet.x);
            float wallSpeed = Mathf.Lerp(startSpeed, finalSpeed, progress);

            //--"don't look back": facing the shadow makes it rush forward
            TopDownMovement tm = j.GetComponent<TopDownMovement>();
            bool looks = tm != null && tm.LastDirection.x < -0.5f;
            if (looks && Time.time > wallStart)
            {
                wallSpeed += lookBackPenalty;
                TopDownCamera.Shake = 0.08f;
                if (!lookHint) { lookHint = true; }   //--"No mires atrás" is on the entry card
            }
            else TopDownCamera.Shake = finalStretch ? 0.05f : 0.035f;

            //--story quotes along the corridor (acceptance), one at a third and one at two thirds
            if (quotesSaid == 0 && progress > 0.3f) { quotesSaid = 1; QuoteScroll.Show("<i>No puedes cambiar lo que fuiste.</i>", 3.5f); }
            if (quotesSaid == 1 && progress > 0.6f) { quotesSaid = 2; QuoteScroll.Show("<i>Pero puedes dejar de huir de ello.</i>", 3.5f); }

            //--last stretch: everything speeds up, the exit light grows
            if (!finalStretch && progress > 0.8f)
            {
                finalStretch = true;
                rubbleInterval *= 0.7f;
                GameManager.Message("Ya casi…", 1.5f);
            }
            if (finalStretch) wallSpeed += 0.6f;
            if (goalLight != null) { goalLight.intensity = Mathf.Lerp(0.4f, 1.6f, progress); goalLight.pointLightOuterRadius = Mathf.Lerp(3f, 7f, progress); }

            if (Time.time > wallStart) front += wallSpeed * Time.deltaTime;
            front = Mathf.Max(front, feet.x - Mathf.Min(maxDistance, 6.5f));
            PlaceShadow();
            MoveHorde();

            if (feet.x < front + 0.4f)
            {
                EcoLight.Cause = "muro";
                j.Drain(damagePerSecond * Time.deltaTime);
                //--the shadow touching her sounds and blinks like any other hit (not every frame)
                if (Time.time > nextHit)
                {
                    nextHit = Time.time + 0.9f;
                    TopDownCamera.Kick(0.2f);
                    GameSounds.Play(GameSounds.Kind.Trap, 0.9f);
                    HitFeedback.BlinkOnly(j);
                    //--red rings: the shadow hurt her, same as any echo
                    EchoRipple.Spawn(feet, j.GetComponentInChildren<SpriteRenderer>(), EchoRipple.RED);
                }
            }

            echoes.RemoveAll(e => e == null);
            if (Time.time > nextEcho && echoes.Count < Mathf.Min(maxEchoes, 3))
            {
                nextEcho = Time.time + echoInterval;
                //--they come from ahead, so she has to dodge instead of just holding right
                float x = Mathf.Min(feet.x + Random.Range(6f, 8f), area.max.x - 1.5f);
                Vector2 p = new Vector2(x, Random.Range(area.min.y + 1f, area.max.y - 1f));
                if (goal != null && Vector2.Distance(p, goal.position) < 3f) p = new Vector2(front + 0.5f, p.y);
                //--torches stand by the top wall: if it would be born next to one, it comes out by the bottom wall instead
                if (EnemyEcho.InFire(p)) p.y = area.min.y + 1.2f;
                EnemyEcho e = EnemyEcho.Create(j, p, transform, echoFront, echoBack, echoRight, echoLeft);
                if (e != null) { e.speed = echoSpeed; echoes.Add(e); }
            }

            if (Time.time > nextRubble)
            {
                nextRubble = Time.time + rubbleInterval * Random.Range(0.7f, 1.3f);
                Vector2 p = Inside(new Vector2(feet.x + Random.Range(2f, 5f), Random.Range(area.min.y + 1f, area.max.y - 2.2f)));
                if (AwayFromTorches(ref p)) StartCoroutine(Rubble(p));
            }

            //--every so often a row of rubble with a single gap: read it and pick the gap
            if (Time.time > nextRain && feet.x + 5f < area.max.x - 2f)
            {
                nextRain = Time.time + (finalStretch ? 4f : 6f);
                float height = area.size.y - 3f;
                int lanes = Mathf.Clamp(Mathf.FloorToInt(height / 1.3f), 2, 5);
                int gap = Random.Range(0, lanes);
                float rowX = feet.x + 5f;
                for (int i = 0; i < lanes; i++)
                {
                    if (i == gap) continue;
                    Vector2 q = new Vector2(rowX, area.min.y + 1.5f + height * (i + 0.5f) / lanes);
                    if (AwayFromTorches(ref q)) StartCoroutine(Rubble(q));
                }
            }

            //--torches reached by the wall go out
            foreach (Light2D l in lights)
                if (l != null && l.enabled && l.transform.position.x < front) l.enabled = false;

            if (goal != null && Vector2.Distance(feet, goal.position) < 1.6f) StartCoroutine(Finish(j));
        }

        private IEnumerator Finish(EcoLight j)
        {
            if (finished) yield break;
            finished = true;
            TopDownCamera.Shake = 0f;
            if (goalLight != null) Destroy(goalLight.gameObject);
            foreach (EnemyEcho e in echoes) if (e != null) e.FadeOut();
            GameSounds.Play(GameSounds.Kind.Key);
            if (finalDoor != null) finalDoor.SetOpen(true);
            RoomSanity c = GetComponent<RoomSanity>();
            if (c != null) c.enabled = false;
            //--all at once
            Light2D sun = LightUtil.Create(transform, "DawnLight");
            Vector3 door = finalDoor != null ? finalDoor.transform.position : (goal != null ? goal.position : (Vector3)area.center);
            if (sun != null) { sun.transform.position = door; sun.color = new Color(1f, 0.88f, 0.65f); sun.pointLightInnerRadius = 1f; }
            bool screen = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f)
            {
                if (sun != null) { sun.intensity = Mathf.Lerp(1.5f, 3f, t); sun.pointLightOuterRadius = Mathf.Lerp(4f, 14f, t); }
                float a = 1f - t;
                if (wall != null) { Color col = wall.color; col.a = Mathf.Min(col.a, a); wall.color = col; }
                if (fill != null) { Color rc = fill.color; rc.a = a; fill.color = rc; }
                if (hordeGlow != null) hordeGlow.intensity = 0f;
                foreach (SpriteRenderer hp in horde) if (hp != null) foreach (SpriteRenderer h in hp.GetComponentsInChildren<SpriteRenderer>()) { Color hc = h.color; hc.a = Mathf.Min(hc.a, a); h.color = hc; }
                if (!screen && t > 0.25f) { screen = true; EndScreen.Show(sceneOnFinish); }
                yield return null;
            }
            if (!screen) EndScreen.Show(sceneOnFinish);
        }

        private IEnumerator Rubble(Vector2 p)
        {
            //--1) soft flat shadow that grows where it lands
            GameObject shadow = Disc("DebrisShadow", p, new Color(0f, 0f, 0f, 0f), floorOrder, Smooth());
            Sprite rockSprite = Rock(Random.Range(0, 4));
            GameObject rock = Disc("Debris", p + Vector2.up * 4f, Color.white, floorOrder + 2, rockSprite);
            float turn = Random.Range(-200f, 200f);
            const float fall = 0.85f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / fall)
            {
                if (shadow == null || rock == null) yield break;
                float s = Mathf.Lerp(0.25f, 1.1f, t);
                shadow.transform.localScale = new Vector3(s, s * 0.45f, 1f);
                shadow.GetComponent<SpriteRenderer>().color = new Color(0f, 0f, 0f, Mathf.Lerp(0.05f, 0.55f, t));
                //--2) the rock falls from above, speeding up and spinning
                float k = Mathf.Clamp01((t - 0.35f) / 0.65f);
                rock.transform.position = new Vector3(p.x, p.y + 4f * (1f - k * k), 0f);
                rock.transform.rotation = Quaternion.Euler(0f, 0f, turn * t);
                rock.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 3f - 1f));
                yield return null;
            }
            if (shadow != null) Destroy(shadow);
            if (rock == null) yield break;
            rock.transform.position = new Vector3(p.x, p.y, 0f);
            if (finished) { Destroy(rock); yield break; }

            //--3) impact: camera hit, damage and dust
            TopDownCamera.Kick(0.12f);
            GameSounds.Play(GameSounds.Kind.Collapse, 0.8f);
            EcoLight j = EcoLight.Player;
            if (j != null && Vector2.Distance(Feet(j), p) < 0.8f) { EcoLight.Cause = "derrumbe"; j.DrainWithHit(rubbleDamage); }
            List<GameObject> dust = new List<GameObject>();
            for (int i = 0; i < 6; i++)
                dust.Add(Disc("Dust", p, new Color(0.65f, 0.62f, 0.58f, 0.5f), floorOrder + 3, Smooth()));
            Vector2[] dirs = new Vector2[dust.Count];
            for (int i = 0; i < dirs.Length; i++) dirs[i] = Quaternion.Euler(0, 0, i * 60f + Random.Range(-20f, 20f)) * new Vector2(1f, 0.5f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                for (int i = 0; i < dust.Count; i++)
                {
                    if (dust[i] == null) continue;
                    dust[i].transform.position = (Vector3)(p + dirs[i] * Mathf.Lerp(0.1f, 0.9f, Mathf.Sqrt(t)));
                    dust[i].transform.localScale = Vector3.one * Mathf.Lerp(0.25f, 0.6f, t);
                    dust[i].GetComponent<SpriteRenderer>().color = new Color(0.65f, 0.62f, 0.58f, 0.45f * (1f - t));
                }
                if (rock != null) rock.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t * Mathf.PI) * (1f - t));
                yield return null;
            }
            foreach (GameObject g in dust) if (g != null) Destroy(g);

            //--4) the rock stays a bit and fades
            yield return new WaitForSeconds(2.5f);
            SpriteRenderer sr = rock != null ? rock.GetComponent<SpriteRenderer>() : null;
            for (float t = 0f; t < 1f && sr != null; t += Time.deltaTime / 0.8f)
            {
                sr.color = new Color(1f, 1f, 1f, 1f - t);
                yield return null;
            }
            if (rock != null) Destroy(rock);
        }

        private static Sprite smooth;
        private static readonly Sprite[] rocks = new Sprite[4];

        //--very soft disc
        private static Sprite Smooth()
        {
            if (smooth != null) return smooth;
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            smooth = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return smooth;
        }

        //--generated pixel-art rock
        public static Sprite Rock(int variant)
        {
            if (rocks[variant] != null) return rocks[variant];
            const int n = 16;
            System.Random r = new System.Random(1234 + variant * 77);
            float[] radio = new float[12];
            for (int i = 0; i < radio.Length; i++) radio[i] = 5.2f + (float)r.NextDouble() * 1.9f;
            bool[,] inside = new bool[n, n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - n / 2f, dy = (y + 0.5f - n / 2f) * 1.25f;
                    float ang = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 1f) % 1f * radio.Length;
                    int a0 = (int)ang % radio.Length, a1 = (a0 + 1) % radio.Length;
                    float rr = Mathf.Lerp(radio[a0], radio[a1], ang - Mathf.Floor(ang));
                    inside[x, y] = Mathf.Sqrt(dx * dx + dy * dy) < rr;
                }
            Color edge = new Color(0.12f, 0.11f, 0.12f), dark = new Color(0.27f, 0.25f, 0.26f),
                  middle = new Color(0.40f, 0.38f, 0.37f), light = new Color(0.56f, 0.53f, 0.50f);
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (!inside[x, y]) { t.SetPixel(x, y, Color.clear); continue; }
                    bool isEdge = x == 0 || y == 0 || x == n - 1 || y == n - 1 || !inside[x - 1, y] || !inside[x + 1, y] || !inside[x, y - 1] || !inside[x, y + 1];
                    Color c;
                    if (isEdge) c = edge;
                    else
                    {
                        float lamp = ((n - x) * 0.6f + y) / (n * 1.6f) + ((float)r.NextDouble() - 0.5f) * 0.18f;
                        c = lamp > 0.62f ? light : lamp > 0.42f ? middle : dark;
                    }
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            rocks[variant] = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 22f);
            return rocks[variant];
        }

        private void CreateWall()
        {
            //--background darkness
            GameObject g = new GameObject("EchoWall");
            g.transform.SetParent(transform, true);
            wall = g.AddComponent<SpriteRenderer>();
            wall.sprite = Gradient();
            wall.color = Color.black;
            wall.sortingLayerID = layer;
            wall.sortingOrder = 29990;
            Material m = NoLight(); if (m != null) wall.sharedMaterial = m;
            g.transform.localScale = new Vector3(4f, area.size.y + 40f, 1f);

            //--fill: everything the shadow passed stays covered
            GameObject gr = new GameObject("ShadowFill");
            gr.transform.SetParent(transform, true);
            fill = gr.AddComponent<SpriteRenderer>();
            fill.sprite = White();
            if (m != null) fill.sharedMaterial = m;
            fill.color = wall.color;
            fill.sortingLayerID = layer;
            fill.sortingOrder = 29990;
            PlaceShadow();

            //--horde: black smoke wave with hands
            Material mh = NoLight();
            int clouds = Mathf.Max(8, Mathf.RoundToInt((area.size.y + 16f) * 2.2f));
            for (int i = 0; i < clouds; i++)
            {
                SpriteRenderer sr = NewHordeObject("HordeSmoke", Smooth(), mh, 29991 + (i % 3));
                float k = Random.value;
                sr.color = new Color(0f, 0f, 0f, 1f);
                float y = Mathf.Lerp(area.min.y - 8f, area.max.y + 8f, (i + Random.value) / clouds);
                //--x: how far ahead the cloud goes
                hordeBase.Add(new Vector3(Random.Range(-1.6f, 0.1f), y, Random.Range(0f, 10f)));
                hordeSize.Add(Random.Range(1.4f, 2.4f));
            }
            int hands = Mathf.Max(4, Mathf.RoundToInt(area.size.y / 1.1f));
            for (int i = 0; i < hands; i++)
            {
                SpriteRenderer sb = NewHordeObject("HordeHand", Hand(i % 3), mh, 29996);
                sb.color = Color.black;
                float y = Mathf.Lerp(area.min.y + 0.6f, area.max.y - 0.6f, (i + 0.5f) / hands);
                hordeBase.Add(new Vector3(0f, y, Random.Range(0f, 10f)));
                hordeSize.Add(-1f);   //---1 = hand
            }
        }

        private SpriteRenderer NewHordeObject(string itemName, Sprite sp, Material m, int order)
        {
            GameObject s = new GameObject(itemName);
            s.transform.SetParent(transform, true);
            SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            if (m != null) sr.sharedMaterial = m;
            sr.sortingLayerID = layer;
            sr.sortingOrder = order;
            horde.Add(sr);
            return sr;
        }

        //--gradient stuck to the front
        private void PlaceShadow()
        {
            if (wall != null) wall.transform.position = new Vector3(front - 0.5f, area.center.y, 0f);
            float edge = front - 1.5f;
            if (fill != null)
            {
                float left = area.min.x - 6f;
                float width = Mathf.Max(0.01f, edge - left);
                fill.transform.position = new Vector3(left + width / 2f, area.center.y, 0f);
                fill.transform.localScale = new Vector3(width, area.size.y + 40f, 1f);
            }
        }

        private static Sprite White()
        {
            if (white != null) return white;
            Texture2D t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white;
            t.SetPixels(px); t.Apply();
            white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return white;
        }

        private static Material NoLight()
        {
            if (noLight != null) return noLight;
            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh != null) noLight = new Material(sh);
            return noLight;
        }

        //--shadow hand pointing right
        private static readonly Sprite[] handsSprite = new Sprite[3];
        private static Sprite Hand(int v)
        {
            if (handsSprite[v] != null) return handsSprite[v];
            const int w = 56, h = 28;
            System.Random r = new System.Random(50 + v * 13);
            //--hand bones as capsules
            List<Vector4> caps = new List<Vector4>();
            List<float> rad = new List<float>();
            void Cap(float x0, float y0, float x1, float y1, float g) { caps.Add(new Vector4(x0, y0, x1, y1)); rad.Add(g); }
            float cy = 14f, wave = (float)r.NextDouble() * 2f - 1f;
            Cap(0, cy, 14, cy + wave, 3.2f);   //--forearm
            Cap(14, cy + wave, 26, cy + wave * 0.5f, 2.4f);   //--wrist (gets thinner)
            Cap(26, cy - 2.5f, 31, cy - 2f, 3.6f);   //--palm (two capsules)
            Cap(26, cy + 2.5f, 31, cy + 2f, 3.6f);
            //--four open fingers, two bones each
            float[] ang = { -32f, -11f, 9f, 28f };
            float[] length = { 9f, 12f, 12.5f, 10f };
            for (int f = 0; f < 4; f++)
            {
                float a0 = ang[f] * Mathf.Deg2Rad + ((float)r.NextDouble() - 0.5f) * 0.15f;
                Vector2 base0 = new Vector2(31f, cy + (f - 1.5f) * 2.4f);
                float l1 = length[f] * 0.55f, l2 = length[f] * 0.5f;
                Vector2 knuckle = base0 + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * l1;
                float a1 = a0 - Mathf.Sign(ang[f] == 0 ? 1 : ang[f]) * 0.35f;   //--curls inward
                Vector2 tip = knuckle + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * l2;
                Cap(base0.x, base0.y, knuckle.x, knuckle.y, 1.25f);
                Cap(knuckle.x, knuckle.y, tip.x, tip.y, 0.9f);
                Vector2 claw = tip + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 2f;
                Cap(tip.x, tip.y, claw.x, claw.y, 0.45f);
            }
            //--thumb down
            Cap(27, cy - 4f, 31, cy - 8f, 1.3f);
            Cap(31, cy - 8f, 35, cy - 9.5f, 0.9f);

            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = 99f;
                    for (int i = 0; i < caps.Count; i++)
                    {
                        Vector2 a = new Vector2(caps[i].x, caps[i].y), b = new Vector2(caps[i].z, caps[i].w);
                        Vector2 ab = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                        d = Mathf.Min(d, Vector2.Distance(p, a + ab * k) - rad[i]);
                    }
                    float alpha = Mathf.Clamp01(0.5f - d);   //--soft 1 px edge
                    //--forearm fades into the shadow
                    alpha *= Mathf.Clamp01(x / 10f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            t.Apply();
            handsSprite[v] = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), 26f);
            return handsSprite[v];
        }

        //--smoke shakes and hands reach for her
        private void MoveHorde()
        {
            if (hordeGlow == null && wall != null)
            {
                hordeGlow = LightUtil.Create(transform, "HordeGlow");
                if (hordeGlow != null)
                {
                    hordeGlow.color = new Color(0.75f, 0.15f, 0.2f);
                    hordeGlow.pointLightOuterRadius = area.size.y * 0.8f;
                    hordeGlow.pointLightInnerRadius = 0.5f;
                }
            }
            if (hordeGlow != null)
            {
                hordeGlow.transform.position = new Vector3(front + 0.3f, area.center.y, 0f);
                hordeGlow.intensity = 0.35f + 0.1f * Mathf.Sin(Time.time * 5f);
            }
            EcoLight j = EcoLight.Player;
            float yJ = j != null ? Feet(j).y : area.center.y;
            for (int i = 0; i < horde.Count; i++)
            {
                SpriteRenderer sr = horde[i];
                if (sr == null) continue;
                Vector3 b = hordeBase[i];
                float t = Time.time + b.z;
                if (hordeSize[i] > 0f)
                {
                    float size = hordeSize[i] * (1f + 0.15f * Mathf.Sin(t * 2.3f));
                    sr.transform.localScale = new Vector3(size, size * 1.1f, 1f);
                    sr.transform.position = new Vector3(front + b.x + Mathf.Sin(t * 1.4f) * 0.3f, b.y + Mathf.Sin(t * 0.9f) * 0.25f, 0f);
                }
                else
                {
                    //--2.6 s cycle
                    float c = (t % 2.6f) / 2.6f;
                    float reach = c < 0.45f ? Mathf.SmoothStep(0f, 1f, c / 0.45f) : c < 0.6f ? 1f : Mathf.SmoothStep(1f, 0f, (c - 0.6f) / 0.4f);
                    Vector3 shoulder = new Vector3(front - 0.6f, b.y, 0f);
                    float ang = Mathf.Clamp(Mathf.Atan2(yJ - b.y, 3f) * Mathf.Rad2Deg, -35f, 35f) * reach + Mathf.Sin(t * 3f) * 6f;
                    sr.transform.position = shoulder;
                    sr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    sr.transform.localScale = new Vector3(Mathf.Lerp(0.3f, 1.7f, reach), Mathf.Lerp(0.9f, 1.25f, reach), 1f);
                }
            }
        }

        private void CloseEntrance()
        {
            entranceClosed = true;
            if (entranceGate != null) { entranceGate.manual = true; entranceGate.stayOpen = false; entranceGate.SetOpen(false); }
        }

        private static Vector2 Feet(EcoLight j)
        {
            FootMarker p = j.GetComponent<FootMarker>();
            return p != null ? p.FeetPoint : (Vector2)j.transform.position;
        }

        //--moves the point if it lands on a torch
        private bool AwayFromTorches(ref Vector2 p)
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                bool hits = false;
                foreach (Light2D l in lights)
                {
                    if (l == null) continue;
                    Vector2 a = l.transform.parent != null ? (Vector2)l.transform.parent.position : (Vector2)l.transform.position;
                    if (Mathf.Abs(p.x - a.x) < 1.2f && Mathf.Abs(p.y - a.y) < 2f) { hits = true; break; }
                }
                if (!hits) return true;
                p = Inside(new Vector2(p.x + 1.5f, p.y - 1f));
            }
            return false;
        }

        //--torches are solid, sorted by height and count as fire (see TorchSpots)
        private void TorchCollider()
        {
            foreach (Light2D l in lights)
                if (l != null && l.transform.parent != null) TorchSpots.Register(l.transform.parent);
        }

        private Vector2 Inside(Vector2 p)
        {
            return new Vector2(Mathf.Clamp(p.x, area.min.x + 1f, area.max.x - 1f), Mathf.Clamp(p.y, area.min.y + 1f, area.max.y - 1f));
        }

        private GameObject Disc(string itemName, Vector2 p, Color color, int order, Sprite s)
        {
            GameObject g = new GameObject(itemName);
            g.transform.SetParent(transform, true);
            g.transform.position = new Vector3(p.x, p.y, 0f);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.color = color;
            sr.sortingLayerID = layer;
            sr.sortingOrder = order;
            return g;
        }

        private static Sprite Circle()
        {
            if (circle != null) return circle;
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 6f)));
                }
            t.Apply();
            circle = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return circle;
        }

        //--solid black on the left that fades
        private static Sprite Gradient()
        {
            if (gradient != null) return gradient;
            const int w = 64, h = 64;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < w; x++)
            {
                float a = x < w / 2 ? 1f : 1f - (x - w / 2f) / (w / 2f);
                for (int y = 0; y < h; y++) t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            t.Apply();
            gradient = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
            return gradient;
        }

        private void OnDisable() { TopDownCamera.Shake = 0f; }
    }
}
