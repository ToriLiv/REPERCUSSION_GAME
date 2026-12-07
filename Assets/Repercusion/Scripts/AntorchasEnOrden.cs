using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    // Sala 1: pararse en cada losa enciende su antorcha.
    // Hay que hacerlo en el orden del pizarrón. Un error apaga todas,
    // quita cordura y despierta un eco. Las cuatro encendidas abren la reja.
    public class AntorchasEnOrden : MonoBehaviour
    {
        [System.Serializable]
        public class Losa
        {
            public string color;
            public Collider2D area;
            public GameObject llama;      // fuego + luz, se activa al encender
            public SpriteRenderer brillo; // brillo de la losa
        }

        [Tooltip("Losas en el ORDEN correcto (el del pizarrón)")]
        public Losa[] orden;
        public Puerta reja;
        public CorduraSala cordura;
        public float tiempoParada = 0.3f;
        [Tooltip("Cordura que recupera al encender una antorcha en el orden correcto")]
        public float recompensaAcierto = 5f;

        [Header("Pista al acercarse al pizarrón")]
        public Transform pizarron;
        public float radioPizarron = 3.5f;
        [Tooltip("Flechas del inicio; se apagan al llegar al pizarrón")]
        public GameObject flechas;
        [TextArea] public string textoPizarron = "Los números marcan el orden.\nPárate en cada losa para encender su antorcha.";

        private int siguiente;
        private bool resuelto;
        private Losa pisando;
        private float pisandoDesde;
        private Losa ultimaEncendida;
        private bool vioPizarron;

        private void Start() { Apagar(); }

        private void Update()
        {
            LuzEco j = LuzEco.Jugadora;
            if (j == null || resuelto) return;
            Pisador p = j.GetComponent<Pisador>();
            Vector2 pies = p != null ? p.PuntoPies : (Vector2)j.transform.position;

            if (!vioPizarron && pizarron != null && Vector2.Distance(pies, pizarron.position) < radioPizarron)
            {
                vioPizarron = true;
                if (flechas != null) flechas.SetActive(false);
                GameManager.Mensaje(textoPizarron, 5f);
            }

            Losa actual = null;
            foreach (Losa l in orden)
                if (l.area != null && l.area.OverlapPoint(pies)) { actual = l; break; }

            if (actual != pisando) { pisando = actual; pisandoDesde = Time.time; }
            if (actual == null) { ultimaEncendida = null; return; }
            if (actual == ultimaEncendida || Time.time - pisandoDesde < tiempoParada) return;
            if (actual.llama != null && actual.llama.activeSelf) return;

            ultimaEncendida = actual;
            if (actual == orden[siguiente])
            {
                Encender(actual, true);
                siguiente++;
                if (LuzEco.Jugadora != null) LuzEco.Jugadora.Recuperar(recompensaAcierto);
                SonidosJuego.Tocar(SonidosJuego.Tipo.Losa);
                if (siguiente >= orden.Length) Resolver();
            }
            else
            {
                Apagar();
                if (cordura != null) cordura.Error("Ese no era el orden… algo despertó.");
            }
        }

        private void Encender(Losa l, bool si)
        {
            if (l.llama != null) l.llama.SetActive(si);
            if (l.brillo != null) l.brillo.enabled = si;
        }

        private void Apagar()
        {
            siguiente = 0;
            foreach (Losa l in orden) Encender(l, false);
        }

        private void Resolver()
        {
            resuelto = true;
            if (reja != null) reja.Cambiar(true);
            GameManager.Mensaje("Las cuatro llamas arden. La reja se abrió.", 4f);
            EcoEnemigo.BorrarTodos();
            if (cordura != null) cordura.enabled = false;
        }
    }
}
