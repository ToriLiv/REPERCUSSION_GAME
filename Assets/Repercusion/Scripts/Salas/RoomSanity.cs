using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;

namespace Repercusion
{
    //--room sanity rules
    [RequireComponent(typeof(BoxCollider2D))]
    public class RoomSanity : MonoBehaviour
    {
        public static RoomSanity Active { get; private set; }
        //--last room she was in (she may be on a doorway when sanity runs out)
        public static RoomSanity Last;

        [Header("Sanity")]
        [Tooltip("Sanity lost per second just by being here")]
        [FormerlySerializedAs("perdidaPorSegundo")] public float lossPerSecond = 1.0f;
        [Tooltip("Sanity gained per second next to a lit flame")]
        [FormerlySerializedAs("recuperaEnFuego")] public float recoverInFire = 1f;
        [Tooltip("Sanity lost per mistake")]
        [FormerlySerializedAs("castigoError")] public float mistakePenalty = 12f;

        [Header("Insecurity room: shadow drains")]
        [FormerlySerializedAs("sombraConsume")] public bool shadowDrains = false;
        [FormerlySerializedAs("perdidaEnSombra")] public float lossInShadow = 1.4f;
        [FormerlySerializedAs("perdidaEnLuz")] public float lossInLight = 0.3f;
        [Tooltip("Text on enter (empty = Room 1 default)")]
        [FormerlySerializedAs("instruccionSala")] public string roomInstruction = "";

        [Header("Echoes (more spawn the lower the sanity)")]
        [FormerlySerializedAs("generarEcos")] public bool spawnEchoes = true;
        [FormerlySerializedAs("ecoPorError")] public bool echoPerMistake = true;
        [Tooltip("Above this sanity (0-1) they only spawn on mistakes")]
        [FormerlySerializedAs("umbralSinEcos")] public float noEchoThreshold = 0.85f;
        [FormerlySerializedAs("intervaloMedio")] public float midInterval = 9f;   //--85%..40%
        [FormerlySerializedAs("intervaloBajo")] public float lowInterval = 5f;   //--40%..15%
        [FormerlySerializedAs("intervaloCritico")] public float criticalInterval = 3f;   //--< 15%
        [FormerlySerializedAs("primerEco")] [Tooltip("Seconds after entering until the first echo, even with no mistakes")]
        public float firstEcho = 15f;
        [FormerlySerializedAs("maxEcos")] public int maxEchoes = 5;
        [FormerlySerializedAs("distanciaMinima")] public float minDistance = 4f;

        [FormerlySerializedAs("ecoFrente")] [Header("Echo sprites (front, back, right, left)")]
        public Sprite[] echoFront;
        [FormerlySerializedAs("ecoEspalda")] [Header("Echo sprites (front, back, right, left)")]
        public Sprite[] echoBack;
        [FormerlySerializedAs("ecoDerecha")] [Header("Echo sprites (front, back, right, left)")]
        public Sprite[] echoRight;
        [FormerlySerializedAs("ecoIzquierda")] [Header("Echo sprites (front, back, right, left)")]
        public Sprite[] echoLeft;

        [Header("Instructions")]
        [System.NonSerialized] [FormerlySerializedAs("instruccionInicial")] public string startInstruction =
            "La fórmula que siempre quisiste… está en el pizarrón.";

        private BoxCollider2D area;
        private EcoLight player;
        private float nextEcho;
        private bool loss;
        private bool warned;
        private bool fireHint;
        private bool firstEchoSpawned;
        private float lastMistake = -10f;
        private float lastFlee = -10f;
        private bool blurHint;

        private void Awake() { area = GetComponent<BoxCollider2D>(); }

        private void Start()
        {
            //--room braziers stand out
            foreach (LightSource f in GetComponentsInChildren<LightSource>())
                if (f.kind == LightSource.Kind.Brazier && f.GetComponent<BrazierHighlight>() == null)
                    f.gameObject.AddComponent<BrazierHighlight>();

            //--every standing torch of the room (Torch_...) is solid and counts as fire
            foreach (Light2D l in GetComponentsInChildren<Light2D>())   //--only lit ones
                if (l.transform.parent != null && l.transform.parent.name.StartsWith("Torch")) TorchSpots.Register(l.transform.parent);

            //--echo sorts by height with torches, table and echoes
            if (EcoLight.Player != null)
                foreach (SpriteRenderer r in EcoLight.Player.GetComponentsInChildren<SpriteRenderer>())
                    if (r.GetComponent<DirectionSprites>() != null) HeightSorting.Add(r.gameObject, -0.9f);

            //--the bar is sanity now
            foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t != null && t.text != null && t.text.Trim() == "LUZ") t.text = "CORDURA";
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!enabled) return;
            EcoLight l = other.GetComponentInParent<EcoLight>();
            if (l == null) return;
            player = l;
            Active = this;
            Last = this;
            EnemyEcho.NewRoom();
            //--each room introduces one new kind of echo
            if (GetComponent<InsecurityRoom>() != null) { EnemyEcho.chargerChance = 0f; EnemyEcho.stalkerChance = 0.35f; }
            else if (GetComponent<FailureRoom>() != null) { EnemyEcho.chargerChance = 0.3f; EnemyEcho.stalkerChance = 0.15f; }
            else if (GetComponent<ChaseRoom>() != null) { EnemyEcho.chargerChance = 0.2f; EnemyEcho.stalkerChance = 0f; }
            else { EnemyEcho.chargerChance = 0f; EnemyEcho.stalkerChance = 0f; }
            nextEcho = Time.time + firstEcho;
            if (!warned)
            {
                warned = true;
                ShowTitle();
                //--the instructions are on the entry card now (ShowCard), no extra message
                if (GetComponent<TorchOrderRoom>() != null) StartCoroutine(ShowFire());
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<EcoLight>() == null) return;
            if (Active == this) Active = null;
            player = null;
        }

        private void OnDisable() { if (Active == this) Active = null; }

        private void Update()
        {
            if (player == null || loss || Time.timeScale == 0f) return;

            //--sanity drains over time
            float drain = lossPerSecond;
            if (shadowDrains) drain = SpotlightPool.Lights(player.transform.position) ? lossInLight : lossInShadow;
            //--next to a lit fire she slowly recovers instead (a place to breathe)
            FootMarker pz = player.GetComponent<FootMarker>();
            Vector2 playerFeet = pz != null ? pz.FeetPoint : (Vector2)player.transform.position;
            //--the fire does NOT heal: it only burns the echoes (see EnemyEcho). Sanity keeps draining everywhere
            if (EcoLight.Cause == "") EcoLight.Cause = "tiempo";
            player.Drain(drain * Time.deltaTime);

            float c = player.NormalizedLight;
            if (!spawnEchoes)
            {
                if (!blurHint && c < 0.3f) { blurHint = true; GameManager.Message("Tu mente se nubla… no pierdas la cordura.", 3f); }
                return;
            }
            if (!blurHint && c < 0.3f)
            {
                blurHint = true;
                GameManager.Message("Tu mente se nubla… no pierdas la cordura.", 3f);
            }
            if (c >= noEchoThreshold && firstEchoSpawned) { nextEcho = Mathf.Max(nextEcho, Time.time + 2f); return; }
            float every = c >= 0.4f ? midInterval : c >= 0.15f ? lowInterval : criticalInterval;
            if (Time.time >= nextEcho)
            {
                nextEcho = Time.time + every;
                ReleaseEcho();
            }
        }

        public void Error(string message)
        {
            if (player == null) player = EcoLight.Player;
            if (player == null) return;
            lastMistake = Time.time;
            GameManager.Message(message, 2.5f);
            player.Drain(mistakePenalty);
            if (echoPerMistake && !loss) ReleaseEcho();
        }

        public void ReleaseEcho()
        {
            EcoLight j = player != null ? player : EcoLight.Player;
            if (j == null || EnemyEcho.All.Count >= maxEchoes) return;

            Bounds b = area.bounds;
            Vector2 pos = b.center;
            for (int i = 0; i < 20; i++)
            {
                Vector2 p = new Vector2(Random.Range(b.min.x + 1.5f, b.max.x - 1.5f), Random.Range(b.min.y + 1.5f, b.max.y - 1.5f));
                if (Vector2.Distance(p, j.transform.position) < minDistance) continue;
                if (EnemyEcho.InFire(p)) continue;   //--never born next to a fire
                if (Physics2D.OverlapPoint(p) is Collider2D col && !col.isTrigger) continue;
                pos = p; break;
            }
            firstEchoSpawned = true;
            TorchOrderRoom.CloseViews();
            EnemyEcho.Create(j, pos, transform, echoFront, echoBack, echoRight, echoLeft);
            //--only the first echo gets the "hide by the fire" hint (HintFire below); repeating it every echo was too much
            if (!fireHint)
            {
                fireHint = true;
                //--if coming from a mistake, wait for that message
                if (Time.time - lastMistake < 0.5f) Invoke(nameof(HintFire), 2.5f);
                else HintFire();
            }
            GameSounds.Play(GameSounds.Kind.Echo, 0.7f);
        }

        //--after a right step, a break
        public void Breather(float seconds)
        {
            nextEcho = Mathf.Max(nextEcho, Time.time + seconds);
        }

        //--room 1: the fire rule is key, so it's taught right at the start
        private IEnumerator ShowFire()
        {
            yield return new WaitForSeconds(6.5f);
            while (QuoteScroll.Visible) yield return null;
            if (Active != this || player == null) yield break;   //--she already left the room
            //--the fire rule is on the room card now: no message here (less on screen)
        }

        private void HintFire()
        {
            //--if a quote is on screen, wait for it
            if (QuoteScroll.Visible) { Invoke(nameof(HintFire), 0.5f); return; }
            GameManager.Message("¡Escóndete junto a una llama encendida! Quédate ahí y el eco desaparecerá.", 3f);
            lastFlee = Time.time;
        }

        //--called by EcoLight when sanity hits 0
        public void LoseSanity()
        {
            if (loss) return;
            if (DebugTools.GodMode) { if (player != null) player.Fill(); return; }
            loss = true;
            RunStats.Deaths++;
            StartCoroutine(GameOver());
        }

        private IEnumerator GameOver()
        {
            EnemyEcho.ClearAll();
            GameOverScreen.Show("Perdiste la cordura", DefeatQuote(), Hint(EcoLight.Cause));
            EcoLight.Cause = "";
            yield break;
        }

        //--what to try next time, based on what got her
        private static string Hint(string cause)
        {
            switch (cause)
            {
                case "embestida": return "El eco rojo parpadea antes de lanzarse: muévete de lado.";
                case "acechador": return "El eco azul solo avanza cuando le das la espalda: míralo.";
                case "vigia": return "Muévete por la oscuridad, aléjate de la luz.";
                case "derrumbe": return "Aléjate de las sombras que crecen en el suelo.";
                case "muro": return "No mires atrás: cada paso hacia la sombra la hace más rápida.";
                case "eco": return "Los ecos le temen al fuego: quédate junto a una llama.";
                default: return "Los ecos le temen al fuego: quédate junto a una llama.";
            }
        }

        //--entering a room: first its instruction card (the game waits), then the chapter title
        private void ShowTitle() { StartCoroutine(CardThenTitle()); }

        private System.Collections.IEnumerator CardThenTitle()
        {
            //--the card carries the chapter ("CAPÍTULO II"); the old chapter banner is no longer used
            if (GetComponent<ChaseRoom>() != null) yield break;   //--room 4 shows its own card (ChaseRoom)
            ShowCard();
            yield break;
        }

        //--the rules of each room, clear and in the voice of the game (room 4 shows its own in ChaseRoom)
        private bool ShowCard()
        {
            if (GetComponent<TorchOrderRoom>() != null)
                return InstructionCard.ShowChapter("room1", "I", "La ambición",
                    "Mira el pizarrón: cada número es uno de tus logros.",
                    "Cada logro tiene el color de una alfombra: písalas en orden, del 1 al 4.",
                    "Los ecos te persiguen… pero le temen al fuego.");
            if (GetComponent<InsecurityRoom>() != null)
                return InstructionCard.ShowChapter("room2", "II", "La inseguridad",
                    "Atrapa 3 recuerdos: huyen, pero se cansan.",
                    "Evita los reflectores y los vigías, o tus recuerdos se esconden.",
                    "Junto al fuego nadie puede verte.");
            if (GetComponent<FailureRoom>() != null)
                return InstructionCard.ShowChapter("room3", "III", "El fracaso",
                    "Toma la llave para abrir la salida.",
                    "Los muebles están ocultos hasta que chocas con ellos.",
                    "Los ecos le temen al fuego.");
            return false;
        }

        private void ShowInstruction() { if (Active == this) GameManager.Message(startInstruction, 6f); }

        //--each room has its own line when you lose
        private string DefeatQuote()
        {
            if (GetComponent<InsecurityRoom>() != null) return "Dejaste que sus miradas decidieran por ti.";
            if (GetComponent<FailureRoom>() != null) return "Caer no es fracasar. Rendirse, sí.";
            if (GetComponent<ChaseRoom>() != null) return "Lo que pudo haber sido te alcanzó.";
            return "La ambición es el último refugio del fracaso.";
        }

        public static void Retry()
        {
            Time.timeScale = 1f;
            EnemyEcho.All.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
