using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--room 1: standing on each tile lights its torch
    public class TorchOrderRoom : MonoBehaviour
    {
        [System.Serializable]
        public class TorchTile
        {
            public string color;
            public Collider2D area;
            [FormerlySerializedAs("llama")] public GameObject flame;   //--fire + light, turns on when lit
            [FormerlySerializedAs("brillo")] public SpriteRenderer glow;   //--tile glow
        }

        [Tooltip("Tiles in the RIGHT order (the board one)")]
        [FormerlySerializedAs("orden")] public TorchTile[] order;
        [FormerlySerializedAs("reja")] public Door gate;
        [FormerlySerializedAs("cordura")] public RoomSanity sanity;
        [FormerlySerializedAs("tiempoParada")] public float stopTime = 0.3f;
        [Tooltip("Sanity gained when lighting a torch in the right order")]
        [FormerlySerializedAs("recompensaAcierto")] public float successReward = 5f;

        [Header("Hint near the board")]
        [FormerlySerializedAs("pizarron")] public Transform board;
        [FormerlySerializedAs("radioPizarron")] public float boardRadius = 3.5f;
        [Tooltip("Start arrows, turn off when reaching the board")]
        [FormerlySerializedAs("flechas")] public GameObject arrows;
        [System.NonSerialized] [FormerlySerializedAs("textoPizarron")] public string boardText = "Solo cuatro logros importan.\nCada uno tiene el color de una alfombra: písalas en orden.";

        private static readonly System.Collections.Generic.List<TorchOrderRoom> All = new System.Collections.Generic.List<TorchOrderRoom>();
        private void OnEnable() { All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        //--if an echo spawns while looking at the big board
        public static void CloseViews()
        {
            foreach (TorchOrderRoom a in All) a.CloseBoard();
        }

        //--is there a lit torch near this point?
        public static bool FlameNearby(Vector2 p, float radio)
        {
            foreach (TorchOrderRoom a in All)
                foreach (TorchTile l in a.order)
                {
                    if (l.flame == null || !l.flame.activeInHierarchy) continue;
                    //--safe zone: from just below the tile up to the flame, not only around the flame
                    Vector2 f = l.flame.transform.position;
                    float down = l.area != null ? l.area.bounds.min.y - 0.8f : f.y - 3f;
                    if (Mathf.Abs(p.x - f.x) < radio && p.y > down && p.y < f.y + 0.6f) return true;
                }
            return false;
        }

        //--closest lit fire (brazier or torch) to a point
        public static bool NearestFire(Vector2 p, out Vector2 fire)
        {
            fire = Vector2.zero;
            float best = float.MaxValue;
            foreach (LightSource f in LightSource.Braziers)
            {
                if (f == null || !f.isActiveAndEnabled) continue;
                float d = Vector2.Distance(p, f.transform.position);
                if (d < best) { best = d; fire = f.transform.position; }
            }
            foreach (TorchOrderRoom a in All)
                foreach (TorchTile l in a.order)
                {
                    if (l.flame == null || !l.flame.activeInHierarchy) continue;
                    float d = Vector2.Distance(p, l.flame.transform.position);
                    if (d < best) { best = d; fire = l.flame.transform.position; }
                }
            return best < float.MaxValue;
        }

        //--sprite of the guide arrows
        public static Sprite ArrowSprite(out Material material)
        {
            material = null;
            foreach (TorchOrderRoom a in All)
            {
                Transform t = a.arrows != null ? a.arrows.transform : a.transform.Find("GuideArrows");
                if (t == null) continue;
                SpriteRenderer sr = t.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) { material = sr.sharedMaterial; return sr.sprite; }
            }
            return null;
        }

        private int next;
        private bool solved;
        private TorchTile stepping;
        private float steppingSince;
        private TorchTile lastLit;
        private bool sawBoard;

        //--one quote per lit torch
        private static readonly string[] successQuotes =
        {
            "La inteligencia sin ambición es un pájaro sin alas.",
            "La ambición jamás se detiene, ni siquiera en la cima de la grandeza.",
            "La ambición está más descontenta de lo que no tiene\nque satisfecha de lo que tiene.",
            "Quien todo lo quiere, todo lo pierde.",
        };

        [Header("Voice over (optional, one per quote)")]
        [FormerlySerializedAs("voces")] public AudioClip[] voices;

        private void Say(int i, string extra = null)
        {
            if (i < 0 || i >= successQuotes.Length) return;
            QuoteScroll.Show("<i>" + successQuotes[i] + "</i>", 3.5f);
            if (!string.IsNullOrEmpty(extra)) GameManager.Message(extra, 4f);
            if (voices != null && i < voices.Length && voices[i] != null && Camera.main != null)
                AudioSource.PlayClipAtPoint(voices[i], Camera.main.transform.position);
        }

        private TMP_Text goal;
        private TextMeshPro promptE;
        private Vector2 previousFeet;
        private bool sawBig, wasFacing;
        private float nextReminder;
        private UnityEngine.UI.Image viewRing;
        private static Sprite ringSprite;
        [FormerlySerializedAs("posicionUno")] //--where the "1" is inside the board drawing
        [System.NonSerialized] public Vector2 positionOne = new Vector2(0.244f, 0.335f);
        //--positions of 1, 2, 3 and 4 in the drawing
        [System.NonSerialized] public Vector2[] numberPositions =
        {
            new Vector2(0.244f, 0.335f), new Vector2(0.384f, 0.657f),
            new Vector2(0.523f, 0.456f), new Vector2(0.821f, 0.306f),
        };
        private readonly System.Collections.Generic.List<SpriteRenderer> wallRings = new System.Collections.Generic.List<SpriteRenderer>();
        private int mistakes;
        private float stillSince;
        private GameObject boardView;

        private void Start()
        {
            //--each torch goes on its tile
            foreach (TorchTile l in order)
            {
                if (l.area == null || l.flame == null || l.flame.transform.parent == null) continue;
                Transform torch = l.flame.transform.parent;
                Vector3 p = torch.position;
                p.x = l.area.bounds.center.x;
                torch.position = p;
            }
            TurnOff();
            if (arrows == null) { Transform t = transform.Find("GuideArrows"); if (t != null) arrows = t.gameObject; }
            CreateGoal();
            //--if retried from a later room, this one counts as done
            if (Checkpoint.Room >= 2)
            {
                solved = true;
                foreach (TorchTile l in order) TurnOn(l, true);
                if (gate != null) gate.SetOpen(true);
                if (sanity != null) sanity.enabled = false;
                if (arrows != null) arrows.SetActive(false);
                sawBoard = sawBig = true;
            }

        }

        //--"E - Mirar el pizarrón" text under the board
        private void CreatePromptE()
        {
            if (board == null) return;
            GameObject g = new GameObject("BoardPrompt");
            g.transform.SetParent(board, false);
            SpriteRenderer sp = board.GetComponent<SpriteRenderer>();
            float down = sp != null ? sp.bounds.extents.y / Mathf.Max(0.01f, board.lossyScale.y) : 1.2f;
            g.transform.localPosition = new Vector3(0f, -down - 0.35f, 0f);
            promptE = g.AddComponent<TextMeshPro>();
            TMP_Text reference = GameObject.Find("LightLabel") != null ? GameObject.Find("LightLabel").GetComponent<TMP_Text>() : null;
            if (reference != null) promptE.font = reference.font;
            promptE.text = "E  ·  Mirar el pizarrón";
            promptE.fontSize = 3f;
            promptE.alignment = TextAlignmentOptions.Center;
            promptE.color = new Color(1f, 0.92f, 0.75f, 0.95f);
            promptE.rectTransform.sizeDelta = new Vector2(8f, 1f);
            MeshRenderer mr = promptE.GetComponent<MeshRenderer>();
            if (sp != null && mr != null) { mr.sortingLayerID = sp.sortingLayerID; mr.sortingOrder = sp.sortingOrder + 5; }
            g.SetActive(false);
        }

        //--big board view with the hint
        private void OpenBoard()
        {
            SpriteRenderer sp = board.GetComponent<SpriteRenderer>();
            boardView = new GameObject("BoardView");
            Canvas c = boardView.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 400;
            UnityEngine.UI.CanvasScaler cs = boardView.AddComponent<UnityEngine.UI.CanvasScaler>();
            cs.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = GameSettings.UIReference;
            cs.matchWidthOrHeight = 0.5f;

            GameObject background = new GameObject("Background", typeof(RectTransform));
            background.transform.SetParent(boardView.transform, false);
            RectTransform rf = background.GetComponent<RectTransform>();
            rf.anchorMin = Vector2.zero; rf.anchorMax = Vector2.one; rf.offsetMin = rf.offsetMax = Vector2.zero;
            background.AddComponent<UnityEngine.UI.Image>().color = new Color(0f, 0f, 0f, 0.95f);   //--almost black: board and text stand out

            GameObject img = new GameObject("Board", typeof(RectTransform));
            img.transform.SetParent(boardView.transform, false);
            RectTransform ri = img.GetComponent<RectTransform>();
            ri.anchorMin = ri.anchorMax = new Vector2(0.5f, 0.62f);   //--a bit higher: the text gets its own space below
            ri.sizeDelta = new Vector2(1600f, 620f);
            UnityEngine.UI.Image im = img.AddComponent<UnityEngine.UI.Image>();
            if (sp != null) im.sprite = sp.sprite;
            im.preserveAspect = true;
            im.raycastTarget = false;

            //--gold ring around the 1
            float imageHeight = 1600f / ((sp != null && sp.sprite != null) ? sp.sprite.rect.width / sp.sprite.rect.height : 2.74f);
            GameObject an = new GameObject("FirstNumberRing", typeof(RectTransform));
            an.transform.SetParent(img.transform, false);
            RectTransform ra = an.GetComponent<RectTransform>();
            ra.anchoredPosition = new Vector2((positionOne.x - 0.5f) * 1600f, (0.5f - positionOne.y) * imageHeight);
            ra.sizeDelta = new Vector2(120f, 120f);
            viewRing = an.AddComponent<UnityEngine.UI.Image>();
            viewRing.sprite = Ring();
            viewRing.raycastTarget = false;

            TMP_Text reference = GameObject.Find("LightLabel") != null ? GameObject.Find("LightLabel").GetComponent<TMP_Text>() : null;

            //--the text sits on its own soft dark band, apart from the drawing (same band as the game messages)
            GameObject band = new GameObject("HintBand", typeof(RectTransform));
            band.transform.SetParent(boardView.transform, false);
            RectTransform rb = band.GetComponent<RectTransform>();
            rb.anchorMin = rb.anchorMax = new Vector2(0.5f, 0.14f);
            rb.sizeDelta = new Vector2(900f, 90f);
            UnityEngine.UI.Image bandImage = band.AddComponent<UnityEngine.UI.Image>();
            bandImage.sprite = HUD.SoftBand();
            bandImage.color = new Color(0.08f, 0.07f, 0.06f, 0.9f);
            bandImage.raycastTarget = false;

            GameObject t = new GameObject("Hint", typeof(RectTransform));
            t.transform.SetParent(boardView.transform, false);
            RectTransform rt = t.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.14f);
            rt.sizeDelta = new Vector2(1600f, 200f);
            TextMeshProUGUI tx = t.AddComponent<TextMeshProUGUI>();
            if (reference != null) tx.font = reference.font;
            //--the rules are on the room card; here only how to leave the board view
            tx.text = "<size=60%><alpha=#DD>Camina para seguir</size>";
            tx.fontSize = 46f;
            tx.alignment = TextAlignmentOptions.Center;
            //--pure white with a dark outline so it reads clearly over the board
            tx.color = Color.white;
            tx.fontStyle = FontStyles.Bold;
            tx.outlineWidth = 0.25f;
            tx.outlineColor = new Color32(0, 0, 0, 255);
            tx.raycastTarget = false;
        }

        private static Sprite Ring()
        {
            if (ringSprite != null) return ringSprite;
            int n = 128;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.09f);
                    float glow = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.2f) * 0.35f;
                    tex.SetPixel(x, y, new Color(1f, 0.82f, 0.3f, Mathf.Max(a, glow)));
                }
            tex.Apply();
            ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 160f);
            return ringSprite;
        }

        private static void PulseRing(Component ring, float max)
        {
            if (ring == null) return;
            float a = max * (0.55f + 0.45f * Mathf.Sin(Time.time * 4f));
            if (ring is UnityEngine.UI.Image i) { Color c = i.color; c.a = a; i.color = c; }
            else if (ring is SpriteRenderer r) { Color c = r.color; c.a = a; r.color = c; }
        }

        //--growing hint
        private void MarkNumberOnWall(int index)
        {
            if (board == null || index >= numberPositions.Length || index < wallRings.Count) return;
            SpriteRenderer sp = board.GetComponent<SpriteRenderer>();
            if (sp == null || sp.sprite == null) return;
            Vector2 size = sp.sprite.bounds.size;
            for (int i = wallRings.Count; i <= index; i++)
            {
                Vector2 pos = numberPositions[i];
                GameObject g = new GameObject("NumberRing_" + (i + 1));
                g.transform.SetParent(board, false);
                g.transform.localPosition = new Vector3((pos.x - 0.5f) * size.x, (0.5f - pos.y) * size.y, 0f);
                SpriteRenderer r = g.AddComponent<SpriteRenderer>();
                r.sprite = Ring();
                r.sortingLayerID = sp.sortingLayerID;
                r.sortingOrder = sp.sortingOrder + 2;
                wallRings.Add(r);
            }
        }

        private void CloseBoard()
        {
            if (boardView != null) Destroy(boardView);
            boardView = null;
            viewRing = null;
        }

        //--fixed line under the sanity bar
        private void CreateGoal()
        {
            GameObject label = GameObject.Find("LightLabel");
            if (label == null) label = GameObject.Find("EtiquetaLuz");
            if (label == null) return;
            GameObject copy = Instantiate(label, label.transform.parent);
            copy.name = "ObjectiveLabel";
            RectTransform r = copy.GetComponent<RectTransform>();
            r.anchoredPosition += new Vector2(0f, -46f);
            r.sizeDelta = new Vector2(Mathf.Max(r.sizeDelta.x, 700f), r.sizeDelta.y);
            goal = copy.GetComponent<TMP_Text>();
            if (goal != null)
            {
                goal.alignment = TextAlignmentOptions.Left;
            }
            UpdateGoal();
        }

        private void UpdateGoal()
        {
            if (goal == null) return;
            goal.text = GoalText();
        }

        //--this room's text for the objective label
        private string GoalText()
        {
            return solved ? "Tu ambición arde completa" : "Logros   " + next + "/" + order.Length;
        }

        private void Update()
        {
            EcoLight j = EcoLight.Player;
            if (j == null) return;
            //--the "Logros" counter belongs to this room: it only shows while she is inside it.
            //--the same label is reused by the other rooms ("Toma la llave"...): once another room
            //--writes its own text, the label is theirs and stays visible
            if (goal != null)
            {
                BoxCollider2D area = GetComponent<BoxCollider2D>();
                FootMarker fm = j.GetComponent<FootMarker>();
                Vector2 at = fm != null ? fm.FeetPoint : (Vector2)j.transform.position;
                bool insideRoom = area == null || area.bounds.Contains(new Vector3(at.x, at.y, area.bounds.center.z));
                bool isMine = goal.text == GoalText();
                bool show = insideRoom || !isMine;
                if (goal.enabled != show) goal.enabled = show;   //--only the text component: the object stays active so other rooms can still find it
            }
            if (solved) { if (boardView != null) CloseBoard(); if (promptE != null) promptE.gameObject.SetActive(false); return; }
            FootMarker p = j.GetComponent<FootMarker>();
            Vector2 feet = p != null ? p.FeetPoint : (Vector2)j.transform.position;

            bool nearBoard = board != null && Vector2.Distance(feet, board.position) < boardRadius;
            //--if she stands still at the board, zoom in
            bool front = board != null && Mathf.Abs(feet.x - board.position.x) < 3f && feet.y > board.position.y - 3.2f && feet.y < board.position.y + 1.5f;
            //--"still" = almost no speed
            float vel = (feet - previousFeet).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            if (vel > 0.6f) stillSince = Time.time;
            previousFeet = feet;
            if (boardView != null)
            {
                if (Time.time - stillSince < 0.05f || !front) CloseBoard();
                else PulseRing(viewRing, 1f);
            }
            else if (!sawBig && front && Time.time - stillSince > 0.2f)
            {
                sawBig = true;   //--big view only the first time
                OpenBoard();
            }
            else if (sawBig && front && !wasFacing && Time.time > nextReminder)
            {
                nextReminder = Time.time + 8f;   //--the rules are on the room card: no repeated message here
            }
            wasFacing = front;
            //--at the board the arrows are done
            if ((front || nearBoard) && arrows != null && arrows.activeSelf) arrows.SetActive(false);
            foreach (SpriteRenderer a in wallRings) PulseRing(a, 0.85f);

            if (!sawBoard && nearBoard)
            {
                sawBoard = true;
                if (arrows != null) arrows.SetActive(false);   //--the rules are on the room card: no message
            }

            TorchTile current = null;
            foreach (TorchTile l in order)
                if (l.area != null && l.area.OverlapPoint(feet)) { current = l; break; }

            if (current != stepping) { stepping = current; steppingSince = Time.time; }
            if (current == null) { lastLit = null; return; }
            if (current == lastLit || Time.time - steppingSince < stopTime) return;
            if (current.flame != null && current.flame.activeSelf) return;

            lastLit = current;
            if (current == order[next])
            {
                TurnOn(current, true);
                next++;
                if (arrows != null) arrows.SetActive(false);
                if (EcoLight.Player != null) EcoLight.Player.Restore(successReward);
                GameSounds.Play(GameSounds.Kind.Tile);
                if (next >= order.Length) Solve();
                else
                {
                    if (next == 1) Say(0);   //--only the first torch speaks; the last one speaks on solving
                    else GameManager.Message("Una antorcha se enciende…", 2f);
                    if (sanity != null) sanity.Breather(5f);
                }
                UpdateGoal();
            }
            else
            {
                TurnOff();
                UpdateGoal();
                mistakes++;
                if (mistakes == 1) MarkNumberOnWall(0);
                else if (mistakes == 3) MarkNumberOnWall(1);
                else if (mistakes == 5) MarkNumberOnWall(2);
                //--safety net: after many misses, say the whole order so nobody gets stuck
                if (mistakes >= 7 && mistakes % 2 == 1)
                {
                    string[] names = new string[order.Length];
                    for (int i = 0; i < order.Length; i++) names[i] = order[i].color;
                    GameManager.Message("Pista: el orden es " + string.Join(", ", names) + ".", 5f);
                }
                else if (sanity != null) sanity.Error("Ese no era… vuelve a mirar el pizarrón.");
            }
        }

        private void TurnOn(TorchTile l, bool si)
        {
            if (l.flame != null) l.flame.SetActive(si);
            if (l.glow != null) l.glow.enabled = si;
        }

        private void TurnOff()
        {
            next = 0;
            foreach (TorchTile l in order) TurnOn(l, false);
        }

        private void Solve()
        {
            solved = true;
            if (gate != null) gate.SetOpen(true);
            Say(successQuotes.Length - 1, "La reja se abrió.");
            Checkpoint.Save(1, Vector3.zero);
            UpdateGoal();
            EnemyEcho.ClearAll();
            //--sanity keeps draining while she stays in the room: only the corridors are safe
        }
    }
}
