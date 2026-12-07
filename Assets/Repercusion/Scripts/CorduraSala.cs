using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Repercusion
{
    // Reglas de cordura de una sala. Cada sala trae las suyas (Sala 4 no lleva).
    // Va en la raíz de la sala, junto al BoxCollider2D (trigger) que marca su área.
    // Usa la barra de LuzEco como cordura.
    [RequireComponent(typeof(BoxCollider2D))]
    public class CorduraSala : MonoBehaviour
    {
        public static CorduraSala Activa { get; private set; }

        [Header("Cordura")]
        [Tooltip("Cordura que se pierde por segundo solo por estar aquí")]
        public float perdidaPorSegundo = 1.0f;
        [Tooltip("Cordura que se pierde con cada error")]
        public float castigoError = 12f;

        [Header("Ecos (aparecen más mientras menos cordura)")]
        public bool ecoPorError = true;
        [Tooltip("Arriba de esta cordura (0-1) solo salen por errores")]
        public float umbralTranquila = 0.7f;
        public float cadaMedia = 12f;   // 70%..40%
        public float cadaBaja = 6f;     // 40%..15%
        public float cadaCritica = 3f;  // < 15%
        public int maxEcos = 5;
        public float distanciaMinima = 4f;

        [Header("Sprites del eco (frente, espalda, derecha, izquierda)")]
        public Sprite[] ecoFrente, ecoEspalda, ecoDerecha, ecoIzquierda;

        [Header("Instrucciones")]
        [TextArea] public string instruccionInicial =
            "Sigue el camino de luz y mira el pizarrón.\nEnciende las antorchas en ese orden. Cada segundo aquí te cuesta cordura.";

        private BoxCollider2D area;
        private LuzEco jugadora;
        private float proximoEco;
        private bool perdida;
        private bool avisado;

        private void Awake() { area = GetComponent<BoxCollider2D>(); }

        private void Start()
        {
            // Eco se ordena por altura con antorchas, mesa y ecos
            if (LuzEco.Jugadora != null)
                foreach (SpriteRenderer r in LuzEco.Jugadora.GetComponentsInChildren<SpriteRenderer>())
                    if (r.GetComponent<DirectionSprites>() != null) OrdenPorAltura.Agregar(r.gameObject, -0.9f);

            // La barra ahora es de cordura
            foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.text.Trim() == "LUZ") t.text = "CORDURA";
        }

        private void OnTriggerEnter2D(Collider2D otro)
        {
            LuzEco l = otro.GetComponentInParent<LuzEco>();
            if (l == null) return;
            jugadora = l;
            Activa = this;
            proximoEco = Time.time + cadaMedia;
            if (!avisado)
            {
                avisado = true;
                GameManager.Mensaje(instruccionInicial, 6f);
            }
        }

        private void OnTriggerExit2D(Collider2D otro)
        {
            if (otro.GetComponentInParent<LuzEco>() == null) return;
            if (Activa == this) Activa = null;
            jugadora = null;
        }

        private void OnDisable() { if (Activa == this) Activa = null; }

        private void Update()
        {
            if (jugadora == null || perdida || Time.timeScale == 0f) return;

            // Los braseros siguen dando calma; fuera de ellos, la cordura se gasta
            if (!FuenteDeLuz.HayLuzEn(jugadora.transform.position))
                jugadora.Quitar(perdidaPorSegundo * Time.deltaTime);

            float c = jugadora.LuzNormalizada;
            if (c >= umbralTranquila) { proximoEco = Mathf.Max(proximoEco, Time.time + 2f); return; }
            float cada = c >= 0.4f ? cadaMedia : c >= 0.15f ? cadaBaja : cadaCritica;
            if (Time.time >= proximoEco)
            {
                proximoEco = Time.time + cada;
                SoltarEco();
            }
        }

        public void Error(string mensaje)
        {
            if (jugadora == null) jugadora = LuzEco.Jugadora;
            if (jugadora == null) return;
            GameManager.Mensaje(mensaje, 3f);
            jugadora.Quitar(castigoError);
            if (ecoPorError && !perdida) SoltarEco();
        }

        public void SoltarEco()
        {
            LuzEco j = jugadora != null ? jugadora : LuzEco.Jugadora;
            if (j == null || EcoEnemigo.Todos.Count >= maxEcos) return;

            Bounds b = area.bounds;
            Vector2 pos = b.center;
            for (int i = 0; i < 20; i++)
            {
                Vector2 p = new Vector2(Random.Range(b.min.x + 1.5f, b.max.x - 1.5f), Random.Range(b.min.y + 1.5f, b.max.y - 1.5f));
                if (Vector2.Distance(p, j.transform.position) < distanciaMinima) continue;
                if (FuenteDeLuz.HayLuzEn(p)) continue;
                if (Physics2D.OverlapPoint(p) is Collider2D col && !col.isTrigger) continue;
                pos = p; break;
            }
            EcoEnemigo.Crear(j, pos, transform, ecoFrente, ecoEspalda, ecoDerecha, ecoIzquierda);
            SonidosJuego.Tocar(SonidosJuego.Tipo.Eco, 0.7f);
        }

        // Llamado por LuzEco cuando la cordura llega a 0
        public void PerderCordura()
        {
            if (perdida) return;
            perdida = true;
            StartCoroutine(GameOver());
        }

        private IEnumerator GameOver()
        {
            EcoEnemigo.BorrarTodos();
            PantallaGameOver.Mostrar("Perdiste la cordura", "Los ecos te alcanzaron.");
            yield break;
        }

        public static void Reintentar()
        {
            Time.timeScale = 1f;
            EcoEnemigo.Todos.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
