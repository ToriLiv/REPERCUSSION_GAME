using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;

//--╔══════════════════════════════════════════════════════════════════════════╗
//--║  RoomSanity                                                              ║
//--╠══════════════════════════════════════════════════════════════════════════╣
//--║  OBJECT: each room                                                       ║
//--║    Room1_Ambition · Room2_Insecurity · Room3_Failure · Room4_Chase       ║
//--╟──────────────────────────────────────────────────────────────────────────╢
//--║  WORKS WITH:                                                             ║
//--║    EcoLight .............. sanity                                        ║
//--║    EnemyEcho ............. spawns echoes                                 ║
//--║    InstructionCard ....... entry card                                    ║
//--║    QuoteScroll ........... quotes                                        ║
//--║    GameOverScreen ........ losing the room                               ║
//--║    TorchSpots/LightSource  fire                                          ║
//--╟──────────────────────────────────────────────────────────────────────────╢
//--║  WHAT IT DOES: the rules every room shares                               ║
//--║    · drains sanity over time                                             ║
//--║    · spawns more echoes the lower it gets                                ║
//--║    · shows the room card on entry                                        ║
//--║    · handles losing the room                                             ║
//--╟──────────────────────────────────────────────────────────────────────────╢
//--║  RoomSanity.Active = the room Eco is in right now (null in corridors)    ║
//--╚══════════════════════════════════════════════════════════════════════════╝

namespace Repercusion
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class RoomSanity : MonoBehaviour
    {
        //--the room the player is in (null if she's outside)
        public static RoomSanity Active { get; private set; }
        //--last room she was in (she may be on a doorway when sanity runs out)
        public static RoomSanity Last;

        [Header("Sanity")]
        [Tooltip("Sanity lost per second just by being here")]
        [FormerlySerializedAs("perdidaPorSegundo")] public float lossPerSecond = 1.0f;
        
        [Tooltip("Sanity lost per mistake")]
        [FormerlySerializedAs("castigoError")] public float mistakePenalty = 12f;
        //------------------------------------------------------------------------------
        [Header("Insecurity room: shadow drains")]
        [FormerlySerializedAs("sombraConsume")] public bool shadowDrains = false; //--depends on the room's lights, not just time
        [FormerlySerializedAs("perdidaEnSombra")] public float lossInShadow = 0.15f; //--if she's in the dark, she loses less sanity
        [FormerlySerializedAs("perdidaEnLuz")] public float lossInLight = 1.2f; //--if she's under spotlight, she loses more sanity

        //------------------------------------------------------------------------------
        [Header("Echoes (more spawn the lower the sanity)")]
        //--the room spawns echoes that chase her, unless she hides by a lit fire. The lower the sanity, the more often they spawn
        [FormerlySerializedAs("generarEcos")] public bool spawnEchoes = true;
        //--if true, each mistake spawns an echo (even if the sanity is high)
        [FormerlySerializedAs("ecoPorError")] public bool echoPerMistake = true;
       
        [Tooltip("Above this sanity (0-1) they only spawn on mistakes")]
        [FormerlySerializedAs("umbralSinEcos")] public float noEchoThreshold = 0.85f;
        [FormerlySerializedAs("intervaloMedio")] public float midInterval = 9f;   //--"sanity" between 85%..40%
        [FormerlySerializedAs("intervaloBajo")] public float lowInterval = 5f;   //--"sanity" between 40%..15%
        [FormerlySerializedAs("intervaloCritico")] public float criticalInterval = 3f;   //-- sanity < 15%

        [FormerlySerializedAs("primerEco")] [Tooltip("Seconds after entering until the first echo, even with no mistakes")]
        public float firstEcho = 15f; //--the first echo is delayed so the player has time to read the card and understand the rules
        [FormerlySerializedAs("maxEcos")] public int maxEchoes = 5; //--the room never spawns more than this many echoes at once
        [FormerlySerializedAs("distanciaMinima")] public float minDistance = 4f; //--the room never spawns an echo closer than this to the player, so she has time to react

        //------some echoes spawn in front of her, some behind, some to the sides. The room has 4 sprites for each direction
        [FormerlySerializedAs("ecoFrente")] [Header("Echo sprites (front, back, right, left)")]
        public Sprite[] echoFront; 
        [FormerlySerializedAs("ecoEspalda")] [Header("Echo sprites (front, back, right, left)")]
        public Sprite[] echoBack; 
        [FormerlySerializedAs("ecoDerecha")] [Header("Echo sprites (front, back, right, left)")]
        public Sprite[] echoRight;
        [FormerlySerializedAs("ecoIzquierda")] [Header("Echo sprites (front, back, right, left)")]
        public Sprite[] echoLeft;

        //--the room's instruction, shown after the card
        [Header("Instructions")]
        [System.NonSerialized] [FormerlySerializedAs("instruccionInicial")] public string startInstruction =
            "La fórmula que siempre quisiste… está en el pizarrón.";


        //------------variables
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

        //--Awake: Unity calls it once, before start, when scene loads. Saves the BoxCollider2D that defines the room's area
        private void Awake() { area = GetComponent<BoxCollider2D>(); }


        private void Start()
        {
            //--room braziers stand out
            foreach (LightSource fire in GetComponentsInChildren<LightSource>())
                if (fire.kind == LightSource.Kind.Brazier && fire.GetComponent<BrazierHighlight>() == null)
                    fire.gameObject.AddComponent<BrazierHighlight>();

            //--every standing torch of the room (Torch_...) is solid and counts as fire
            foreach (Light2D light in GetComponentsInChildren<Light2D>())   //--only lit ones
                if (light.transform.parent != null && light.transform.parent.name.StartsWith("Torch")) TorchSpots.Register(light.transform.parent);

            //--echo sorts by height with torches, table and echoes
            if (EcoLight.Player != null)
                foreach (SpriteRenderer sort in EcoLight.Player.GetComponentsInChildren<SpriteRenderer>())
                    if (sort.GetComponent<DirectionSprites>() != null) HeightSorting.Add(sort.gameObject, -0.9f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            //---if the player enters the room, it becomes the Active room
            if (!enabled) return;
            EcoLight light = other.GetComponentInParent<EcoLight>();
            if (light == null) return;
            player = light;
            Active = this;
            Last = this;
            EnemyEcho.NewRoom(); //--the echoes know the player entered a new room, so they can reset their chase
            //--each room introduces one new kind of echo
            //---charger - embestida -  stalker - acechador 
            if (GetComponent<InsecurityRoom>() != null) { EnemyEcho.chargerChance = 0f; EnemyEcho.stalkerChance = 0.35f; }
            else if (GetComponent<FailureRoom>() != null) { EnemyEcho.chargerChance = 0.3f; EnemyEcho.stalkerChance = 0.15f; }
            else if (GetComponent<ChaseRoom>() != null) { EnemyEcho.chargerChance = 0.2f; EnemyEcho.stalkerChance = 0f; }
            else { EnemyEcho.chargerChance = 0f; EnemyEcho.stalkerChance = 0f; }
            nextEcho = Time.time + firstEcho; //--the first echo is delayed so the player has time to read the card and understand the rules
            if (!warned)
            {
                warned = true;
                ShowCard();
                //--the instructions are on the entry card now (ShowCard), no extra message
                if (GetComponent<TorchOrderRoom>() != null) StartCoroutine(ShowFire());
            }
        }

        //---if the player leaves the room, it stops being Active
        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<EcoLight>() == null) return;
            if (Active == this) Active = null;
            player = null;
        }

        //---if the room is disabled (scene unloads), it stops being Active
        private void OnDisable() { if (Active == this) Active = null; }

        private void Update()
        {
            //---if the player is in the room, drain her sanity and spawn echoes if needed
            if (player == null || loss || Time.timeScale == 0f) return;

            //--sanity drains over time
            float drain = lossPerSecond;
            //---sala 2 logic drains faster under a spotlight
            if (shadowDrains) drain = SpotlightPool.Lights(player.transform.position) ? lossInLight : lossInShadow;
            //--the fire does NOT heal: it only burns the echoes. Sanity keeps draining everywhere
            if (EcoLight.Cause == "") EcoLight.Cause = "tiempo";
            player.Drain(drain * Time.deltaTime);

            float sanity = player.NormalizedLight;
            if (!spawnEchoes)
            {
                if (!blurHint && sanity < 0.3f) { blurHint = true; GameManager.Message("Tu mente se nubla… no pierdas la cordura.", 3f); }
                return;
            }
            if (!blurHint && sanity < 0.3f)
            {
                blurHint = true;
                GameManager.Message("Tu mente se nubla… no pierdas la cordura.", 3f);
            }
            if (sanity >= noEchoThreshold && firstEchoSpawned) { nextEcho = Mathf.Max(nextEcho, Time.time + 2f); return; } //---if the sanity is high, echoes only spawn on mistakes (or the first echo)
            float every = sanity >= 0.4f ? midInterval : sanity >= 0.15f ? lowInterval : criticalInterval; //time between echoes depends on the sanity
            if (Time.time >= nextEcho)
            {
                nextEcho = Time.time + every;
                ReleaseEcho();
            }
        }


        //--called by EcoLight when she makes a mistake (touches an echo, or fails a room challenge)
        public void Error(string message)
        {
            if (player == null) player = EcoLight.Player;
            if (player == null) return;
            //---if the player is invulnerable, don't punish her again
            lastMistake = Time.time;
            GameManager.Message(message, 2.5f);
            player.Drain(mistakePenalty);
            if (echoPerMistake && !loss) ReleaseEcho();
        }

        //--spawns an echo in the room, if the player is here and there aren't too many already
        public void ReleaseEcho()
        {
            EcoLight character = player != null ? player : EcoLight.Player;
            //---if the player is not here, or there are already too many echoes, don't spawn another
            if (character == null || EnemyEcho.All.Count >= maxEchoes) return;

            Bounds roomBounds = area.bounds;
            Vector2 position = roomBounds.center;
            for (int i = 0; i < 20; i++)
            {
                Vector2 optionPosition = new Vector2(Random.Range(roomBounds.min.x + 1.5f, roomBounds.max.x - 1.5f), Random.Range(roomBounds.min.y + 1.5f, roomBounds.max.y - 1.5f));
                if (Vector2.Distance(optionPosition, character.transform.position) < minDistance) continue;
                if (EnemyEcho.InFire(optionPosition)) continue;   //--never born next to a fire
                if (Physics2D.OverlapPoint(optionPosition) is Collider2D col && !col.isTrigger) continue;
                position = optionPosition; break;
            }
            firstEchoSpawned = true;
            TorchOrderRoom.CloseViews();
            EnemyEcho.Create(character, position, transform, echoFront, echoBack, echoRight, echoLeft);
            //--only the first echo gets the "hide by the fire" hint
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
        }

        private void HintFire()
        {
            //--if a quote is on screen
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
            StartCoroutine(GameOver()); //---the room handles the game over, not EcoLight
        }

        //--the game over screen is shown by the room, not by EcoLight, so each room can show its own quote and instructions
        private IEnumerator GameOver()
        {
            EnemyEcho.ClearAll();
            GameOverScreen.Show("Perdiste la sanity", DefeatQuote(), Hint(EcoLight.Cause));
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
                case "derrumbe": return "Alejate de las sombras que crecen en el piso, que avisan dónde caen los escombros.";
                case "muro": return "No mires atrás: cada paso hacia la sombra la hace más rápida.";
                case "eco": return "Los ecos le temen al fuego: quédate junto a una llama.";
                default: return "Los ecos le temen al fuego: quédate junto a una llama.";
            }
        }


        //--the rules of each room, clear and in the voice of the game (room 4 shows its own in ChaseRoom)
        private void ShowCard()
        {
            if (GetComponent<TorchOrderRoom>() != null)
                 InstructionCard.ShowChapter("room1", "I", "La ambición",
                    "Mira el pizarrón: cada número es uno de tus logros.",
                    "Cada logro tiene el color de una alfombra: písalas en orden, del 1 al 4.",
                    "Los ecos te persiguen… pero le temen al fuego.");
            if (GetComponent<InsecurityRoom>() != null)
                 InstructionCard.ShowChapter("room2", "II", "La inseguridad",
                    "Atrapa 3 recuerdos: huyen, pero se cansan.",
                    "Bajo los reflectores todos te miran, y tu cordura se apaga.",
                    "Escóndete de los vigías. Junto al fuego nadie puede verte..");
            if (GetComponent<FailureRoom>() != null)
                 InstructionCard.ShowChapter("room3", "III", "El fracaso",
                    "Toma la llave para abrir la salida.",
                    "Los muebles están ocultos hasta que chocas con ellos.",
                    "Los ecos le temen al fuego.");
        }

        //---shows the room's instruction (if any) after the card, in the voice of the game
        private void ShowInstruction() { if (Active == this) GameManager.Message(startInstruction, 6f); }

        //--each room has its own line when you lose
        private string DefeatQuote()
        {
            if (GetComponent<InsecurityRoom>() != null) return "Dejaste que sus miradas decidieran por ti.";
            if (GetComponent<FailureRoom>() != null) return "Caer no es fracasar. Rendirse, sí.";
            if (GetComponent<ChaseRoom>() != null) return "Lo que pudo haber sido te alcanzó.";
            return "La ambición es el último refugio del fracaso.";
        }

        //---restarts the current scene, clearing echoes and resetting time scale
        public static void Retry()
        {
            Time.timeScale = 1f;
            EnemyEcho.All.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
