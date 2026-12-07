using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    // Un eco enemigo: una copia de Eco, sin color, que la persigue.
    // Si la alcanza le quita cordura, la empuja y se desvanece.
    // En la luz de un brasero encendido se deshace.
    public class EcoEnemigo : MonoBehaviour
    {
        public static readonly List<EcoEnemigo> Todos = new List<EcoEnemigo>();

        [Header("Persecución")]
        public float velocidad = 2.2f;
        [Tooltip("Velocidad extra cuando la cordura está baja")]
        public float velocidadExtraCorduraBaja = 1.2f;
        public float distanciaAtaque = 0.7f;
        public float danio = 15f;
        public float empuje = 0f;   // 0 = no la empuja

        [Header("Aparición")]
        public float tiempoAparicion = 0.8f;

        private SpriteRenderer sr;
        private Light2D luz;
        private Color colorBase = new Color(1f, 1f, 1f, 0.9f);
        private float nacio;
        private bool muriendo;
        private float muerteT;
        private Vector2 offsetPies;

        public static EcoEnemigo Crear(LuzEco jugadora, Vector2 posicion, Transform padre, Sprite[] f = null, Sprite[] b = null, Sprite[] r = null, Sprite[] l = null)
        {
            GameObject raiz = new GameObject("EchoEnemy");
            if (padre != null) raiz.transform.SetParent(padre, true);
            raiz.transform.position = new Vector3(posicion.x, posicion.y, 0f);
            raiz.transform.localScale = jugadora.transform.localScale;

            SpriteRenderer srJ = jugadora.GetComponentInChildren<SpriteRenderer>();
            SpriteRenderer copia = null;
            if (srJ != null)
            {
                GameObject duenio = raiz;
                if (srJ.transform != jugadora.transform)
                {
                    duenio = new GameObject(srJ.gameObject.name);
                    duenio.transform.SetParent(raiz.transform, false);
                    duenio.transform.localPosition = srJ.transform.localPosition;
                    duenio.transform.localScale = srJ.transform.localScale;
                }
                copia = duenio.AddComponent<SpriteRenderer>();
                copia.sprite = (f != null && f.Length > 0) ? f[0] : srJ.sprite;
                copia.sharedMaterial = srJ.sharedMaterial;
                copia.sortingLayerID = srJ.sortingLayerID;
                copia.sortingOrder = srJ.sortingOrder - 1;

                DirectionSprites ds = srJ.GetComponent<DirectionSprites>();
                if (ds != null)
                {
                    DirectionSprites d2 = duenio.AddComponent<DirectionSprites>();
                    bool propios = f != null && f.Length > 0;
                    d2.front = propios ? f : ds.front; d2.back = propios ? b : ds.back;
                    d2.right = propios ? r : ds.right; d2.left = propios ? l : ds.left;
                    d2.squarePerSecond = ds.squarePerSecond;
                }
            }

            if (copia != null) OrdenPorAltura.Agregar(copia.gameObject, -0.9f);

            Light2D lz = raiz.AddComponent<Light2D>();
            lz.lightType = Light2D.LightType.Point;
            lz.color = new Color(0.85f, 0.25f, 0.25f);
            lz.intensity = 0.45f;
            lz.pointLightInnerRadius = 0.2f;
            lz.pointLightOuterRadius = 1.6f;

            EcoEnemigo e = raiz.AddComponent<EcoEnemigo>();
            e.sr = copia;
            e.luz = lz;
            Pisador p = jugadora.GetComponent<Pisador>();
            e.offsetPies = p != null ? p.offsetPies : Vector2.zero;
            return e;
        }

        private void OnEnable() { Todos.Add(this); nacio = Time.time; }
        private void OnDisable() { Todos.Remove(this); }

        public void Desvanecer()
        {
            if (muriendo) return;
            muriendo = true;
            muerteT = 0f;
        }

        private void Update()
        {
            if (muriendo)
            {
                muerteT += Time.deltaTime / 0.5f;
                Pintar(1f - muerteT);
                transform.localScale = Vector3.Lerp(transform.localScale, transform.localScale * 1.04f, 0.5f);
                if (muerteT >= 1f) Destroy(gameObject);
                return;
            }

            float aparicion = Mathf.Clamp01((Time.time - nacio) / tiempoAparicion);
            Pintar(aparicion);

            LuzEco j = LuzEco.Jugadora;
            if (j == null || Time.timeScale == 0f) return;

            // La luz de un brasero lo deshace
            if (FuenteDeLuz.HayLuzEn(transform.position)) { Desvanecer(); return; }
            if (aparicion < 1f) return;

            Vector2 pies = (Vector2)transform.position + offsetPies;
            Pisador pj = j.GetComponent<Pisador>();
            Vector2 objetivo = pj != null ? pj.PuntoPies : (Vector2)j.transform.position;
            Vector2 hacia = objetivo - pies;
            float dist = hacia.magnitude;

            if (dist <= distanciaAtaque)
            {
                Atacar(j, hacia);
                return;
            }

            float vel = velocidad + velocidadExtraCorduraBaja * (1f - j.LuzNormalizada);
            transform.position += (Vector3)(hacia / Mathf.Max(dist, 0.001f) * vel * Time.deltaTime);
        }

        private void Atacar(LuzEco j, Vector2 hacia)
        {
            j.QuitarConGolpe(danio);
            SonidosJuego.Tocar(SonidosJuego.Tipo.Trampa, 0.8f);
            // La empuja un poco hacia atrás, sin atravesar paredes ni salir de la sala
            Rigidbody2D rb = j.GetComponent<Rigidbody2D>();
            Vector2 dir = hacia.sqrMagnitude > 0.0001f ? hacia.normalized : Vector2.down;
            Pisador pj = j.GetComponent<Pisador>();
            Vector2 pies = pj != null ? pj.PuntoPies : (Vector2)j.transform.position;
            float dist = empuje;
            foreach (RaycastHit2D h in Physics2D.RaycastAll(pies, dir, empuje + 0.5f))
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                if (h.collider.transform.IsChildOf(j.transform)) continue;
                dist = Mathf.Min(dist, Mathf.Max(0f, h.distance - 0.5f));
            }
            Vector2 destino = (Vector2)j.transform.position + dir * dist;
            CorduraSala sala = CorduraSala.Activa;
            if (sala != null)
            {
                Bounds b = sala.GetComponent<BoxCollider2D>().bounds;
                Vector2 off = (Vector2)j.transform.position - pies;
                Vector2 p = destino - off;
                p.x = Mathf.Clamp(p.x, b.min.x + 0.6f, b.max.x - 0.6f);
                p.y = Mathf.Clamp(p.y, b.min.y + 0.6f, b.max.y - 0.6f);
                destino = p + off;
            }
            if (empuje > 0f) { if (rb != null) rb.position = destino; else j.transform.position = destino; }
            Desvanecer();
        }

        private void Pintar(float alfa)
        {
            if (sr != null)
            {
                Color c = colorBase;
                c.a *= alfa;
                if (Random.value < 0.06f) c.a *= 0.3f;   // parpadeo de glitch
                sr.color = c;
            }
            if (luz != null) luz.intensity = 0.45f * alfa;
        }

        public static void BorrarTodos()
        {
            for (int i = Todos.Count - 1; i >= 0; i--)
                if (Todos[i] != null) Destroy(Todos[i].gameObject);
            Todos.Clear();
        }
    }
}
