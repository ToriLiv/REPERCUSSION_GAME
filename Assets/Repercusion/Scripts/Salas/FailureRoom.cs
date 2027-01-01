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

        private bool inside, entranceClosed, hasKey, left, chasing;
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
        private static Material unlit;

        [Header("Broken key: two halves hidden in the furniture")]
        [Tooltip("Touching the key breaks it; its two halves hide inside two pieces of furniture")]
        public bool brokenKey = true;
        [Tooltip("How far (m) from her the furniture with a half must be")]
        public float halfMinDistance = 4f;
        private bool keyBroken;
        private int halvesFound;
        private readonly List<Collider2D> halfSpots = new List<Collider2D>();
        //--the visible half floating over each piece of furniture (same order as halfSpots)
        private readonly List<GameObject> halfViews = new List<GameObject>();
        private float nextGlint;
        //--the bot asks for these to visit them
        public Collider2D[] HalfSpots => halfSpots.ToArray();
        //--the echo that ran off with the second half (null once it burned)
        public KeyThiefEcho Thief { get; private set; }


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
            PrepareTorches();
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
            //--the rules of the room are on its entry card: no extra message here
            yield break;
        }

        private void Update()
        {
            EcoLight j = EcoLight.Player;
            if (j == null || !inside || Time.timeScale == 0f) return;
            Vector2 feet = Feet(j);

            if (!entranceClosed && entryPoint != null && Vector2.Distance(feet, entryPoint.position) > 1.5f)
                CloseEntrance();

            //--before touching the key: it waits floating
            if (!hasKey && !keyBroken)
            {
                if (key != null)
                {
                    AnimateKey();
                    if (Vector2.Distance(feet, key.position) < keyRadius)
                    {
                        if (brokenKey && BreakKey(feet)) return;
                        StartCoroutine(TakeKey());
                    }
                }
                return;
            }
            //--key broken: she looks for the halves while the room already chases her
            if (!hasKey) SearchHalves(j);
            UpdateFireHint(feet);
            FreeIfStuck(j, feet);
            if (!chasing) return;

            //--echoes coming out of corners chasing her
            echoes.RemoveAll(e => e == null);
            //--fewer echoes while she searches the halves (3, slower); up to 5 once she runs to the exit
            int cap = hasKey ? Mathf.Min(maxEchoes, 5) : 3;
            if (!left && Time.time > nextEcho && echoes.Count < cap)
            {
                nextEcho = Time.time + (hasKey ? echoInterval : echoInterval * 2.5f);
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
            if (hasKey && !gateAlreadyClosed && Time.time - keyTakenAt > 5f && exit != null && Vector2.Distance(feet, exit.position) < 3f)
            {
                gateAlreadyClosed = true;
                StartCoroutine(ExitSlam());
            }

            if (hasKey && !left && exit != null && Vector2.Distance(feet, exit.position) < 1.3f)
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
            halfSpots.Clear();
            foreach (GameObject v in halfViews) if (v != null) Destroy(v);
            halfViews.Clear();
            if (Thief != null) { Destroy(Thief.gameObject); Thief = null; }
            GameSounds.Play(GameSounds.Kind.Key);
            Goal("¡Huye a la salida!");
            if (exitGate != null) exitGate.SetOpen(true);
            //--with the broken key the chase already started: only the exit opens
            if (chasing) { GameManager.Message("¡La llave está completa! Corre a la salida.", 2.5f); StartCoroutine(Wave()); yield break; }
            GameManager.Message("Tenías la llave… y aun así algo salió mal.", 2.5f);
            yield return StartChase();
        }

        //--echoes from the corners, rubble and dim torches: starts when the key breaks (or is taken whole)
        private IEnumerator StartChase()
        {
            if (chasing) yield break;
            chasing = true;
            TopDownCamera.Kick(0.35f);
            BackgroundMusic.Chase();
            //--it builds up in phases: first rubble, then echoes, then the gate
            keyTakenAt = Time.time;
            nextEcho = Time.time + 1.5f;   //--echoes come quickly: she can't just run out before they show up
            nextCollapse = Time.time + 0.8f;
            //--older scenes saved softer values: never below these
            maxEchoes = Mathf.Max(maxEchoes, 8);
            echoInterval = Mathf.Min(echoInterval, 1.3f);
            echoSpeed = Mathf.Max(echoSpeed, 3.2f);
            //--the burst from the corners comes when the key is complete (or taken whole), not while searching
            if (hasKey) StartCoroutine(Wave());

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

        //--the torches (the light parents) are solid and count as fire (see TorchSpots)
        private void PrepareTorches()
        {
            foreach (Light2D l in roomLights)
            {
                if (l == null || l.transform.parent == null || (key != null && l.transform.IsChildOf(key))) continue;
                TorchSpots.Register(l.transform.parent);
            }
        }

        //--touching the key: it shatters and its two halves fly into two pieces of furniture
        private bool BreakKey(Vector2 feet)
        {
            //--candidates: the hidden furniture of the room, away from the doors
            List<Collider2D> options = new List<Collider2D>();
            foreach (HiddenProp h in GetComponentsInChildren<HiddenProp>())
            {
                Collider2D c = h.GetComponent<Collider2D>();
                if (c == null || !c.enabled) continue;
                Vector2 p = c.bounds.center;
                if (entryPoint != null && Vector2.Distance(p, entryPoint.position) < 2.5f) continue;
                if (exit != null && Vector2.Distance(p, exit.position) < 2.5f) continue;
                options.Add(c);
            }
            if (options.Count < 2) return false;   //--not enough furniture: the old whole key

            //--first one (the half hidden in furniture): random, but not right next to her, and away from the torches,
            //--so finding it and burning the thief are two separate trips (not both at the same spot)
            List<Collider2D> far = options.FindAll(c => Vector2.Distance(c.bounds.center, feet) >= halfMinDistance && !TorchSpots.Nearby(c.bounds.center, 4f));
            if (far.Count == 0) far = options.FindAll(c => Vector2.Distance(c.bounds.center, feet) >= halfMinDistance);
            if (far.Count == 0) far = options;
            //--toward the middle of the room (the torches are on the walls): random among the 3 most central
            far.Sort((a, b) => Vector2.Distance(a.bounds.center, area.center).CompareTo(Vector2.Distance(b.bounds.center, area.center)));
            Collider2D first = far[Random.Range(0, Mathf.Min(3, far.Count))];
            options.Remove(first);
            //--second one: among the three farthest from the first, so she has to cross the room
            options.Sort((a, b) => Vector2.Distance(b.bounds.center, first.bounds.center).CompareTo(Vector2.Distance(a.bounds.center, first.bounds.center)));
            Collider2D second = options[Random.Range(0, Mathf.Min(3, options.Count))];
            //--first half: hidden in a piece of furniture. second half: an echo steals it (see KeyThiefEcho)
            halfSpots.Add(first);

            keyBroken = true;
            if (halo != null) Destroy(halo.gameObject);
            SpriteRenderer keySprite = key.GetComponentInChildren<SpriteRenderer>();
            key.gameObject.SetActive(false);
            GameSounds.Play(GameSounds.Kind.Collapse, 0.7f);
            TopDownCamera.Kick(0.25f);
            Shatter(keySprite);
            halfViews.Add(null);
            StartCoroutine(FlyHalf(keySprite, 0, first));
            SpawnThief(keySprite, second.bounds.center);
            GameManager.Message("La llave se rompió en dos…", 2.5f);
            //--the new rule of the room, on a card, once she has SEEN the key break and the halves fly
            StartCoroutine(KeyCardAfterBreak());
            Goal("Mitades de la llave (0/2) · lleva al eco al fuego");
            nextGlint = Time.time + 2f;
            //--breaking it wakes the room: the chase starts now, while she searches
            StartCoroutine(StartChase());
            return true;
        }

        //--half of the key sprite flies from the key and stays floating over its furniture, visible
        private IEnumerator FlyHalf(SpriteRenderer keySprite, int side, Collider2D spot, Vector2? start = null)
        {
            Vector2 target = new Vector2(spot.bounds.center.x, spot.bounds.max.y + 0.4f);
            if (keySprite == null || keySprite.sprite == null) yield break;
            GameObject g = new GameObject("KeyHalf");
            g.transform.SetParent(transform, true);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = HalfSprite(keySprite.sprite, side);
            sr.sortingLayerID = keySprite.sortingLayerID;
            sr.sortingOrder = 29000;
            if (Unlit() != null) sr.sharedMaterial = Unlit();
            Vector3 from = start.HasValue ? (Vector3)start.Value : keyBase;   //--from the key, or from where the thief burned
            Vector3 to = new Vector3(target.x, target.y, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                //--arc: it goes up and comes down on the furniture
                Vector3 p = Vector3.Lerp(from, to, t) + new Vector3(0f, 1.6f * Mathf.Sin(t * Mathf.PI), 0f);
                g.transform.position = p;
                g.transform.rotation = Quaternion.Euler(0f, 0f, (side == 0 ? 1f : -1f) * 540f * t);
                g.transform.localScale = Vector3.one * keySize * (1f - 0.3f * t);
                yield return null;
            }
            //--if she already grabbed it mid-flight, nothing stays
            int index = halfSpots.IndexOf(spot);
            if (index < 0) { Destroy(g); yield break; }
            halfViews[index] = g;
            //--floats and pulses over the furniture until she touches it
            Vector3 rest = to;
            g.transform.rotation = Quaternion.identity;
            while (g != null)
            {
                float k = Mathf.Sin(Time.time * 2.5f + side);
                g.transform.position = rest + new Vector3(0f, 0.12f * k, 0f);
                g.transform.localScale = Vector3.one * keySize * 0.7f * (1f + 0.08f * k);
                yield return null;
            }
        }

        private IEnumerator KeyCardAfterBreak()
        {
            yield return new WaitForSeconds(1.3f);   //--the shatter and the flying halves take about a second
            InstructionCard.Show("room3-key", "La llave se rompió",
                "Una mitad está en un mueble: tócalos.",
                "La otra la tiene un eco: ve a la antorcha que brilla y el fuego lo destruirá.",
                "Los demás ecos sí te persiguen.");
            while (InstructionCard.IsOpen) yield return null;
            //--why it happens, in the voice of the story (after the card, so they don't overlap)
            QuoteScroll.Show("<i>El fracaso siempre se lleva lo que más te costó.</i>", 3.5f);
        }

        //--the thief echo appears where the second piece of furniture was, with the half over its head
        private void SpawnThief(SpriteRenderer keySprite, Vector2 at)
        {
            if (keySprite == null || keySprite.sprite == null || EcoLight.Player == null) return;
            //--never born next to a fire: move it toward the middle of the room
            for (int i = 0; i < 10 && EnemyEcho.InFire(at); i++) at = Vector2.MoveTowards(at, area.center, 0.6f);
            Thief = KeyThiefEcho.Create(EcoLight.Player, at, transform, area, echoFront, echoBack, echoRight, echoLeft,
                                        HalfSprite(keySprite.sprite, 1), keySize * 0.7f, DropHalf);
            //--the half isn't over its head yet: it flies there from the key first
            Thief.SetHalfVisible(false);
            StartCoroutine(FlyIntoThief(keySprite, Thief));
        }

        //--while the thief is alive: the torch closest to her burns brighter and breathes,
        //--so she remembers where to take it (no ring on the floor: the flame itself calls her)
        private Light2D hintLight;
        private BrazierFlicker hintFlicker;   //--if the torch flickers, its base brightness is what gets raised
        private float hintBase;
        private void UpdateFireHint(Vector2 feet)
        {
            bool show = Thief != null && !hasKey;
            Light2D nearest = null;
            if (show)
            {
                float best = float.MaxValue;
                foreach (Light2D l in roomLights)
                {
                    if (l == null || l.transform.parent == null || (key != null && l.transform.IsChildOf(key))) continue;
                    float d = Vector2.Distance(l.transform.parent.position, feet);
                    if (d < best) { best = d; nearest = l; }
                }
            }
            //--the highlighted torch changed (or the hint ended): the old one goes back to normal
            if (hintLight != null && hintLight != nearest) { SetBrightness(hintBase); hintLight = null; hintFlicker = null; }
            if (nearest == null) return;
            if (hintLight == null)
            {
                hintLight = nearest;
                hintFlicker = null;
                foreach (BrazierFlicker f in nearest.transform.parent.GetComponentsInChildren<BrazierFlicker>())
                    if (f.lamp == nearest) hintFlicker = f;
                hintBase = hintFlicker != null ? hintFlicker.baseIntensity : nearest.intensity;
            }
            SetBrightness(hintBase * (1.6f + 0.6f * Mathf.Sin(Time.time * 4f)));
        }

        private void SetBrightness(float value)
        {
            if (hintFlicker != null) hintFlicker.baseIntensity = value;
            else if (hintLight != null) hintLight.intensity = value;
        }

        //--the moment the key breaks: a gold flash ring and a burst of sparks where it was
        private void Shatter(SpriteRenderer keySprite)
        {
            EchoRipple.Spawn(keyBase, keySprite, new Color(1f, 0.85f, 0.4f, 0.9f));
            for (int k = 0; k < 10; k++) StartCoroutine(Glint((Vector2)keyBase + Random.insideUnitCircle * 0.6f));
        }

        //--the second half flies from the key to the thief (it follows it while flying), then sits over its head
        private IEnumerator FlyIntoThief(SpriteRenderer keySprite, KeyThiefEcho thief)
        {
            GameObject g = new GameObject("KeyHalfToThief");
            g.transform.SetParent(transform, true);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = HalfSprite(keySprite.sprite, 1);
            sr.sortingLayerID = keySprite.sortingLayerID;
            sr.sortingOrder = 29000;
            if (Unlit() != null) sr.sharedMaterial = Unlit();
            Vector3 from = keyBase;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                if (thief == null) break;   //--burned before the half arrived (only in tests)
                Vector3 to = thief.transform.position + new Vector3(0f, 1.6f * thief.transform.localScale.y, 0f);
                g.transform.position = Vector3.Lerp(from, to, t) + new Vector3(0f, 1.6f * Mathf.Sin(t * Mathf.PI), 0f);
                g.transform.rotation = Quaternion.Euler(0f, 0f, -540f * t);
                g.transform.localScale = Vector3.one * keySize * (1f - 0.3f * t);
                yield return null;
            }
            Destroy(g);
            if (thief != null) thief.SetHalfVisible(true);
        }

        //--the fire burned the thief: its half flies straight back to her (no need to go and pick it up)
        private void DropHalf(Vector2 at)
        {
            Thief = null;
            if (hasKey) return;
            for (int k = 0; k < 4; k++) StartCoroutine(Glint(at));
            QuoteScroll.Show("<i>Lo que el fracaso te quitó, se recupera enfrentándolo.</i>", 3.5f);
            StartCoroutine(HalfBackToHer(at));
        }

        private IEnumerator HalfBackToHer(Vector2 from)
        {
            SpriteRenderer keySprite = key != null ? key.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (keySprite != null && keySprite.sprite != null && EcoLight.Player != null)
            {
                GameObject g = new GameObject("KeyHalfBack");
                g.transform.SetParent(transform, true);
                SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = HalfSprite(keySprite.sprite, 1);
                sr.sortingLayerID = keySprite.sortingLayerID;
                sr.sortingOrder = 29000;
                if (Unlit() != null) sr.sharedMaterial = Unlit();
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
                {
                    if (EcoLight.Player == null) break;
                    Vector3 to = EcoLight.Player.transform.position + Vector3.up * 1.2f;   //--it follows her while flying
                    g.transform.position = Vector3.Lerp(from, to, t) + new Vector3(0f, 1.2f * Mathf.Sin(t * Mathf.PI), 0f);
                    g.transform.rotation = Quaternion.Euler(0f, 0f, 540f * t);
                    g.transform.localScale = Vector3.one * keySize * 0.7f;
                    yield return null;
                }
                Destroy(g);
            }
            if (hasKey) yield break;
            halvesFound++;
            GameSounds.Play(GameSounds.Kind.Key, 0.6f);
            if (EcoLight.Player != null) for (int k = 0; k < 4; k++) StartCoroutine(Glint(EcoLight.Player.transform.position));
            if (halvesFound >= 2) { StartCoroutine(TakeKey()); yield break; }
            Goal("Mitades de la llave (" + halvesFound + "/2) · busca la otra en los muebles");
            GameManager.Message("¡El fuego destruyó al eco! Recuperaste una mitad.\nLa otra está en un mueble: tócalos.", 3.5f);
        }

        //--left (0) or right (1) half of the key, cut along a jagged (sawtooth) line so it looks snapped.
        //--the key texture may not be readable, so the pixels are copied through the GPU first
        private static readonly Sprite[] jaggedHalves = new Sprite[2];
        private static Sprite HalfSprite(Sprite s, int side)
        {
            if (jaggedHalves[side] != null) return jaggedHalves[side];
            Rect r = s.rect;
            int w = (int)r.width, h = (int)r.height;
            Color[] px = ReadPixels(s, w, h);
            if (px == null)
            {
                //--couldn't copy: plain straight cut, like before
                Rect half = new Rect(r.x + (side == 0 ? 0f : r.width / 2f), r.y, r.width / 2f, r.height);
                return jaggedHalves[side] = Sprite.Create(s.texture, half, new Vector2(0.5f, 0.5f), s.pixelsPerUnit);
            }
            //--the cut line: the middle column, shifted left and right in a zigzag (teeth about 1/6 of the height)
            float tooth = Mathf.Max(2f, h / 6f), amplitude = Mathf.Max(2f, w * 0.08f);
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = s.texture.filterMode;
            for (int y = 0; y < h; y++)
            {
                float phase = Mathf.PingPong(y / tooth, 1f) * 2f - 1f;   //--goes -1..1..-1 along the height
                float cut = w / 2f + phase * amplitude;
                for (int x = 0; x < w; x++)
                {
                    bool mine = side == 0 ? x < cut : x >= cut;
                    if (!mine) px[y * w + x] = Color.clear;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return jaggedHalves[side] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), s.pixelsPerUnit);
        }

        //--copies the pixels of a sprite (works even if its texture isn't marked readable)
        private static Color[] ReadPixels(Sprite s, int w, int h)
        {
            try
            {
                RenderTexture rt = RenderTexture.GetTemporary(s.texture.width, s.texture.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(s.texture, rt);
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                Texture2D copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(s.rect.x, s.rect.y, w, h), 0, 0);   //--both count from the bottom-left corner
                copy.Apply();
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                Color[] px = copy.GetPixels();
                Destroy(copy);
                return px;
            }
            catch { return null; }
        }

        //--while searching: the furniture with a half glints now and then; touching it gives the half
        private void SearchHalves(EcoLight j)
        {
            if (Time.time > nextGlint && halfSpots.Count > 0)
            {
                nextGlint = Time.time + Random.Range(1.6f, 2.6f);
                foreach (Collider2D c in halfSpots) StartCoroutine(Glint(c.bounds.center));
            }
            for (int i = halfSpots.Count - 1; i >= 0; i--)
            {
                if (!Touching(halfSpots[i], j)) continue;
                Vector2 spot = halfSpots[i].bounds.center;
                halfSpots.RemoveAt(i);
                if (i < halfViews.Count) { if (halfViews[i] != null) Destroy(halfViews[i]); halfViews.RemoveAt(i); }
                halvesFound++;
                GameSounds.Play(GameSounds.Kind.Key, 0.6f);
                for (int k = 0; k < 4; k++) StartCoroutine(Glint(spot));
                if (halvesFound >= 2) { StartCoroutine(TakeKey()); return; }
                Goal("Mitades de la llave (" + halvesFound + "/2)" + (Thief != null ? " · lleva al eco al fuego" : ""));
                //--the reminder says where the other half is
                if (Thief != null) GameManager.Message("Tienes una mitad. La otra la tiene el eco:\nacércate a la antorcha que brilla.", 3.5f);
                else GameManager.Message("Tienes una mitad. La otra está en un mueble: tócalos.", 3f);
            }
        }

        //--she is touching this furniture (same check as HiddenProp)
        private static bool Touching(Collider2D c, EcoLight j)
        {
            foreach (Collider2D own in j.GetComponentsInChildren<Collider2D>())
            {
                if (own.isTrigger) continue;
                if (c.Distance(own).distance < 0.15f) return true;
            }
            return false;
        }

        //--a gold spark rising from a point (unlit: visible in the dark)
        private IEnumerator Glint(Vector2 at)
        {
            GameObject g = new GameObject("KeyGlint");
            g.transform.SetParent(transform, true);
            Vector3 p = (Vector3)(at + Random.insideUnitCircle * 0.4f);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = Smooth();
            if (Unlit() != null) sr.sharedMaterial = Unlit();
            sr.sortingLayerID = floorLayer; sr.sortingOrder = 29000;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
            {
                if (g == null) yield break;
                g.transform.position = p + new Vector3(0f, t * 0.6f, 0f);
                float s = 0.22f * Mathf.Sin(t * Mathf.PI);
                g.transform.localScale = new Vector3(s, s, 1f);
                sr.color = new Color(1f, 0.85f, 0.4f, 1f - t);
                yield return null;
            }
            Destroy(g);
        }

        private static Material Unlit()
        {
            if (unlit != null) return unlit;
            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh != null) unlit = new Material(sh);
            return unlit;
        }

        //--everything solid inside the room turns invisible: it only shows up when she bumps into it
        private void HideProps()
        {
            LinkDecorToFurniture();
            foreach (Collider2D c in Physics2D.OverlapBoxAll(area.center, area.size, 0f))
            {
                if (c.isTrigger || c is UnityEngine.Tilemaps.TilemapCollider2D || c is CompositeCollider2D) continue;
                if (c.GetComponentInParent<EcoLight>() != null || c.GetComponentInParent<Door>() != null) continue;
                if (c.GetComponentInChildren<Light2D>() != null) continue;   //--lit things (braziers) stay visible
                if (key != null && c.transform.IsChildOf(key)) continue;
                if (c.GetComponent<HiddenProp>() != null) continue;
                if (c.GetComponent<SpriteRenderer>() == null && c.transform.childCount > 0) { SplitGroup(c); continue; }
                SortByFoot(c);
                c.gameObject.AddComponent<HiddenProp>().Hide();
            }
        }

        //--small things standing on a piece of furniture (trophies on a shelf) have no collider,
        //--so they stayed visible while the furniture was hidden. They become children of that furniture:
        //--hidden with it, shown with it
        private void LinkDecorToFurniture()
        {
            List<SpriteRenderer> furniture = new List<SpriteRenderer>();
            foreach (Collider2D c in Physics2D.OverlapBoxAll(area.center, area.size, 0f))
            {
                if (c.isTrigger || c is UnityEngine.Tilemaps.TilemapCollider2D || c is CompositeCollider2D) continue;
                if (c.GetComponentInParent<EcoLight>() != null || c.GetComponentInParent<Door>() != null) continue;
                if (c.GetComponentInChildren<Light2D>() != null) continue;
                SpriteRenderer sr = c.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null) furniture.Add(sr);
            }
            foreach (SpriteRenderer deco in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (deco.sprite == null || !deco.enabled || furniture.Contains(deco)) continue;
                Collider2D own = deco.GetComponent<Collider2D>();
                if (own != null && own.enabled && !own.isTrigger) continue;            //--solid: it hides by itself
                if (key != null && deco.transform.IsChildOf(key)) continue;
                if (deco.GetComponentInParent<EcoLight>() != null || deco.GetComponentInParent<Light2D>() != null) continue;
                if (deco.GetComponentInParent<EnemyEcho>() != null) continue;
                Bounds d = deco.bounds;
                if (!area.Contains(new Vector3(d.center.x, d.center.y, area.center.z))) continue;
                foreach (SpriteRenderer f in furniture)
                {
                    if (deco.transform.IsChildOf(f.transform)) break;               //--already part of it
                    Bounds b = f.bounds;
                    //--its base sits on the furniture drawing (above the furniture's own base), not on the floor in front
                    bool onTop = d.center.x > b.min.x && d.center.x < b.max.x && d.min.y > b.min.y + 0.15f && d.min.y < b.max.y;
                    if (!onTop) continue;
                    deco.transform.SetParent(f.transform, true);
                    break;
                }
            }
        }

        //--the prop sorts by height from the bottom of its collider: if Eco is behind it, it covers her (she never goes over it)
        //--things standing on it (trophies on a shelf) use the same line, one step in front
        private static void SortByFoot(Collider2D c)
        {
            Transform root = c.GetComponent<SpriteRenderer>() == null && c.transform.parent != null && c.transform.parent.GetComponent<SpriteRenderer>() != null ? c.transform.parent : c.transform;
            float footY = c.bounds.min.y;
            SpriteRenderer[] sprites = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < sprites.Length; i++)
                HeightSorting.Add(sprites[i].gameObject, footY - sprites[i].transform.position.y, sprites[i].transform == root ? 0 : 1);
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
                SortByFoot(box);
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
            //--and never next to something solid (wall, furniture, torch, another rock): a rock there
            //--could close a gap and leave her trapped. It only stays in open floor
            if (BlocksAGap(p)) yield break;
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

        //--safety net: if she keeps walking but doesn't move for a moment and a fallen rock is right there, the rock crumbles
        private Vector2 stuckFrom;
        private float stuckSince = -1f;
        private void FreeIfStuck(EcoLight j, Vector2 feet)
        {
            TopDownMovement tm = j.GetComponent<TopDownMovement>();
            bool pushing = tm != null && tm.IsMoving;
            if (!pushing || Vector2.Distance(feet, stuckFrom) > 0.25f) { stuckFrom = feet; stuckSince = Time.time; return; }
            if (Time.time - stuckSince < 1.2f) return;
            roomRocks.RemoveAll(r => r == null);
            for (int i = roomRocks.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(roomRocks[i].transform.position, feet) > 1.3f) continue;
                Destroy(roomRocks[i]);
                roomRocks.RemoveAt(i);
            }
            stuckSince = Time.time;
        }

        //--is there anything solid (not her, not triggers) less than 1.1 m from this point?
        private static bool BlocksAGap(Vector2 p)
        {
            foreach (Collider2D c in Physics2D.OverlapCircleAll(p, 1.1f))
            {
                if (c == null || c.isTrigger) continue;
                if (c.GetComponentInParent<EcoLight>() != null || c.GetComponentInParent<EnemyEcho>() != null) continue;
                return true;
            }
            return false;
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
