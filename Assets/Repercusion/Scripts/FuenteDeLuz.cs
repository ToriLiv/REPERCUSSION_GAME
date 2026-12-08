using UnityEngine;

namespace Repercusion
{
    // Brasero: recarga la luz mientras Eco está cerca.
    // Poción: da luz de golpe y desaparece.
    // Necesita un Collider2D con "Is Trigger" (el área donde recarga).
    [RequireComponent(typeof(Collider2D))]
    public class FuenteDeLuz : MonoBehaviour
    {
        public enum Tipo { Brasero, Pocion }

        public Tipo tipo = Tipo.Brasero;

        [Tooltip("Poción: cuánta luz da")]
        public float cantidad = 35f;

        [Tooltip("Brasero: luz por segundo mientras Eco está cerca")]
        public float recargaPorSegundo = 25f;

        public static readonly System.Collections.Generic.List<FuenteDeLuz> Braseros = new System.Collections.Generic.List<FuenteDeLuz>();
        private void OnEnable() { if (tipo == Tipo.Brasero) Braseros.Add(this); }
        private void OnDisable() { Braseros.Remove(this); }

        // ¿Este punto está dentro del área de algún brasero encendido?
        public static bool HayLuzEn(Vector2 punto)
        {
            foreach (FuenteDeLuz f in Braseros)
            {
                if (f == null) continue;
                Collider2D c = f.GetComponent<Collider2D>();
                if (c != null && c.enabled && c.OverlapPoint(punto)) return true;
            }
            return false;
        }

        private bool usada;
        private bool avisado;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D otro)
        {
            LuzEco luz = otro.GetComponentInParent<LuzEco>();
            if (luz == null) return;

            if (tipo == Tipo.Pocion)
            {
                if (usada) return;
                usada = true;
                luz.Recuperar(cantidad);
                GameManager.Mensaje("+ Luz");
                gameObject.SetActive(false);
            }
            else if (!avisado && !EnSalaConCordura())
            {
                avisado = true;
                GameManager.Mensaje("El fuego recarga tu luz");
            }
        }

        // Dentro de una sala con cordura, el fuego no recarga: solo aleja a los ecos
        private bool EnSalaConCordura()
        {
            if (GetComponentInParent<CorduraSala>() != null) return true;
            CorduraSala a = CorduraSala.Activa;
            return a != null;
        }

        private void OnTriggerStay2D(Collider2D otro)
        {
            if (tipo != Tipo.Brasero) return;
            LuzEco luz = otro.GetComponentInParent<LuzEco>();
            if (luz != null && !EnSalaConCordura()) luz.Recuperar(recargaPorSegundo * Time.deltaTime);
        }
    }
}
