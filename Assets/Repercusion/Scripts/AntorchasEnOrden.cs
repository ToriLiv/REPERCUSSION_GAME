using TMPro;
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
        [System.NonSerialized] public string textoPizarron = "Solo cuatro números importan.\nPisa sus colores, en orden.";

        private static readonly System.Collections.Generic.List<AntorchasEnOrden> Todas = new System.Collections.Generic.List<AntorchasEnOrden>();
        private void OnEnable() { Todas.Add(this); }
        private void OnDisable() { Todas.Remove(this); }

        // Si aparece un eco mientras mira el pizarrón grande, se cierra para que vea el peligro
        public static void CerrarVistas()
        {
            foreach (AntorchasEnOrden a in Todas) a.CerrarPizarron();
        }

        // ¿Hay una antorcha encendida cerca de este punto?
        public static bool LlamaCerca(Vector2 p, float radio)
        {
            foreach (AntorchasEnOrden a in Todas)
                foreach (Losa l in a.orden)
                    if (l.llama != null && l.llama.activeInHierarchy &&
                        Vector2.Distance(p, l.llama.transform.position) < radio) return true;
            return false;
        }

        private int siguiente;
        private bool resuelto;
        private Losa pisando;
        private float pisandoDesde;
        private Losa ultimaEncendida;
        private bool vioPizarron;

        // Una frase por antorcha encendida (la 4ta sale al abrirse la reja)
        private static readonly string[] frasesAcierto =
        {
            "La inteligencia sin ambición es un pájaro sin alas.",
            "La ambición jamás se detiene, ni siquiera en la cima de la grandeza.",
            "La ambición está más descontenta de lo que no tiene\nque satisfecha de lo que tiene.",
            "Quien todo lo quiere, todo lo pierde.",
        };

        [Header("Voz en off (opcional, una por frase)")]
        public AudioClip[] voces;

        private void Decir(int i, string extra = null)
        {
            if (i < 0 || i >= frasesAcierto.Length) return;
            PergaminoFrase.Mostrar("<i>" + frasesAcierto[i] + "</i>", 3.5f);
            if (!string.IsNullOrEmpty(extra)) GameManager.Mensaje(extra, 4f);
            if (voces != null && i < voces.Length && voces[i] != null && Camera.main != null)
                AudioSource.PlayClipAtPoint(voces[i], Camera.main.transform.position);
        }

        private TMP_Text objetivo;
        private TextMeshPro avisoE;
        private Vector2 piesAnterior;
        private bool vioGrande, estabaFrente;
        private float proximoRecordatorio;
        private UnityEngine.UI.Image anilloVista;
        private static Sprite spriteAnillo;
        // Dónde está el "1" dentro del dibujo del pizarrón (0..1, desde arriba a la izquierda)
        [System.NonSerialized] public Vector2 posicionUno = new Vector2(0.224f, 0.35f);
        // Posiciones del 1, 2, 3 y 4 en el dibujo (0..1, desde arriba a la izquierda)
        [System.NonSerialized] public Vector2[] posicionesNumeros =
        {
            new Vector2(0.224f, 0.35f), new Vector2(0.378f, 0.648f),
            new Vector2(0.539f, 0.486f), new Vector2(0.825f, 0.324f),
        };
        private readonly System.Collections.Generic.List<SpriteRenderer> anillosPared = new System.Collections.Generic.List<SpriteRenderer>();
        private int errores;
        private float quietaDesde;
        private GameObject vistaPizarron;

        private void Start()
        {
            Apagar();
            CrearObjetivo();

        }

        // Texto "E · Mirar el pizarrón" flotando debajo del pizarrón
        private void CrearAvisoE()
        {
            if (pizarron == null) return;
            GameObject g = new GameObject("BoardPrompt");
            g.transform.SetParent(pizarron, false);
            SpriteRenderer sp = pizarron.GetComponent<SpriteRenderer>();
            float abajo = sp != null ? sp.bounds.extents.y / Mathf.Max(0.01f, pizarron.lossyScale.y) : 1.2f;
            g.transform.localPosition = new Vector3(0f, -abajo - 0.35f, 0f);
            avisoE = g.AddComponent<TextMeshPro>();
            TMP_Text referencia = GameObject.Find("LightLabel") != null ? GameObject.Find("LightLabel").GetComponent<TMP_Text>() : null;
            if (referencia != null) avisoE.font = referencia.font;
            avisoE.text = "E  ·  Mirar el pizarrón";
            avisoE.fontSize = 3f;
            avisoE.alignment = TextAlignmentOptions.Center;
            avisoE.color = new Color(1f, 0.92f, 0.75f, 0.95f);
            avisoE.rectTransform.sizeDelta = new Vector2(8f, 1f);
            MeshRenderer mr = avisoE.GetComponent<MeshRenderer>();
            if (sp != null && mr != null) { mr.sortingLayerID = sp.sortingLayerID; mr.sortingOrder = sp.sortingOrder + 5; }
            g.SetActive(false);
        }

        // Vista grande del pizarrón con la pista (el tiempo sigue corriendo)
        private void AbrirPizarron()
        {
            SpriteRenderer sp = pizarron.GetComponent<SpriteRenderer>();
            vistaPizarron = new GameObject("BoardView");
            Canvas c = vistaPizarron.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 400;
            UnityEngine.UI.CanvasScaler cs = vistaPizarron.AddComponent<UnityEngine.UI.CanvasScaler>();
            cs.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            GameObject fondo = new GameObject("Background", typeof(RectTransform));
            fondo.transform.SetParent(vistaPizarron.transform, false);
            RectTransform rf = fondo.GetComponent<RectTransform>();
            rf.anchorMin = Vector2.zero; rf.anchorMax = Vector2.one; rf.offsetMin = rf.offsetMax = Vector2.zero;
            fondo.AddComponent<UnityEngine.UI.Image>().color = new Color(0f, 0f, 0f, 0.8f);

            GameObject img = new GameObject("Board", typeof(RectTransform));
            img.transform.SetParent(vistaPizarron.transform, false);
            RectTransform ri = img.GetComponent<RectTransform>();
            ri.anchorMin = ri.anchorMax = new Vector2(0.5f, 0.58f);
            ri.sizeDelta = new Vector2(1600f, 620f);
            UnityEngine.UI.Image im = img.AddComponent<UnityEngine.UI.Image>();
            if (sp != null) im.sprite = sp.sprite;
            im.preserveAspect = true;
            im.raycastTarget = false;

            // Anillo dorado alrededor del 1: por dónde empezar
            float altoImg = 1600f / ((sp != null && sp.sprite != null) ? sp.sprite.rect.width / sp.sprite.rect.height : 2.74f);
            GameObject an = new GameObject("FirstNumberRing", typeof(RectTransform));
            an.transform.SetParent(img.transform, false);
            RectTransform ra = an.GetComponent<RectTransform>();
            ra.anchoredPosition = new Vector2((posicionUno.x - 0.5f) * 1600f, (0.5f - posicionUno.y) * altoImg);
            ra.sizeDelta = new Vector2(120f, 120f);
            anilloVista = an.AddComponent<UnityEngine.UI.Image>();
            anilloVista.sprite = Anillo();
            anilloVista.raycastTarget = false;

            TMP_Text referencia = GameObject.Find("LightLabel") != null ? GameObject.Find("LightLabel").GetComponent<TMP_Text>() : null;
            GameObject t = new GameObject("Hint", typeof(RectTransform));
            t.transform.SetParent(vistaPizarron.transform, false);
            RectTransform rt = t.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.14f);
            rt.sizeDelta = new Vector2(1600f, 200f);
            TextMeshProUGUI tx = t.AddComponent<TextMeshProUGUI>();
            if (referencia != null) tx.font = referencia.font;
            tx.text = textoPizarron + "\n<size=60%><alpha=#99>Camina para seguir</size>";
            tx.fontSize = 40f;
            tx.alignment = TextAlignmentOptions.Center;
            tx.color = new Color(1f, 0.93f, 0.8f);
            tx.raycastTarget = false;
        }

        private static Sprite Anillo()
        {
            if (spriteAnillo != null) return spriteAnillo;
            int n = 128;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.09f);
                    float brillo = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.2f) * 0.35f;
                    tex.SetPixel(x, y, new Color(1f, 0.82f, 0.3f, Mathf.Max(a, brillo)));
                }
            tex.Apply();
            spriteAnillo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 160f);
            return spriteAnillo;
        }

        private static void PulsarAnillo(Component anillo, float max)
        {
            if (anillo == null) return;
            float a = max * (0.55f + 0.45f * Mathf.Sin(Time.time * 4f));
            if (anillo is UnityEngine.UI.Image i) { Color c = i.color; c.a = a; i.color = c; }
            else if (anillo is SpriteRenderer r) { Color c = r.color; c.a = a; r.color = c; }
        }

        // Pista que crece: 1er error marca el 1; 3er error, el 2; 5to, el 3
        private void MarcarNumeroEnPared(int indice)
        {
            if (pizarron == null || indice >= posicionesNumeros.Length || indice < anillosPared.Count) return;
            SpriteRenderer sp = pizarron.GetComponent<SpriteRenderer>();
            if (sp == null || sp.sprite == null) return;
            Vector2 tam = sp.sprite.bounds.size;
            for (int i = anillosPared.Count; i <= indice; i++)
            {
                Vector2 pos = posicionesNumeros[i];
                GameObject g = new GameObject("NumberRing_" + (i + 1));
                g.transform.SetParent(pizarron, false);
                g.transform.localPosition = new Vector3((pos.x - 0.5f) * tam.x, (0.5f - pos.y) * tam.y, 0f);
                SpriteRenderer r = g.AddComponent<SpriteRenderer>();
                r.sprite = Anillo();
                r.sortingLayerID = sp.sortingLayerID;
                r.sortingOrder = sp.sortingOrder + 2;
                anillosPared.Add(r);
            }
        }

        private void CerrarPizarron()
        {
            if (vistaPizarron != null) Destroy(vistaPizarron);
            vistaPizarron = null;
            anilloVista = null;
        }

        // Línea fija debajo de la barra de cordura
        private void CrearObjetivo()
        {
            GameObject etiqueta = GameObject.Find("LightLabel");
            if (etiqueta == null) etiqueta = GameObject.Find("EtiquetaLuz");
            if (etiqueta == null) return;
            GameObject copia = Instantiate(etiqueta, etiqueta.transform.parent);
            copia.name = "ObjectiveLabel";
            RectTransform r = copia.GetComponent<RectTransform>();
            r.anchoredPosition += new Vector2(0f, -46f);
            r.sizeDelta = new Vector2(Mathf.Max(r.sizeDelta.x, 700f), r.sizeDelta.y);
            objetivo = copia.GetComponent<TMP_Text>();
            if (objetivo != null)
            {
                objetivo.alignment = TextAlignmentOptions.Left;
            }
            ActualizarObjetivo();
        }

        private void ActualizarObjetivo()
        {
            if (objetivo == null) return;
            objetivo.text = resuelto
                ? "Tu ambición arde completa"
                : "Antorchas   " + siguiente + "/" + orden.Length;
        }

        private void Update()
        {
            LuzEco j = LuzEco.Jugadora;
            if (j == null) return;
            if (resuelto) { if (vistaPizarron != null) CerrarPizarron(); if (avisoE != null) avisoE.gameObject.SetActive(false); return; }
            Pisador p = j.GetComponent<Pisador>();
            Vector2 pies = p != null ? p.PuntoPies : (Vector2)j.transform.position;

            bool cercaPizarron = pizarron != null && Vector2.Distance(pies, pizarron.position) < radioPizarron;
            // Si se queda quieta frente al pizarrón, se acerca a mirarlo; al caminar, se cierra
            bool frente = pizarron != null && Mathf.Abs(pies.x - pizarron.position.x) < 3f && pies.y > pizarron.position.y - 3.2f;
            // "Quieta" = casi sin velocidad (independiente de los FPS)
            float vel = (pies - piesAnterior).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            if (vel > 0.6f) quietaDesde = Time.time;
            piesAnterior = pies;
            if (vistaPizarron != null)
            {
                if (Time.time - quietaDesde < 0.05f || !frente) CerrarPizarron();
                else PulsarAnillo(anilloVista, 1f);
            }
            else if (!vioGrande && frente && Time.time - quietaDesde > 0.2f)
            {
                vioGrande = true;               // la vista grande solo la primera vez
                AbrirPizarron();
            }
            else if (vioGrande && frente && !estabaFrente && Time.time > proximoRecordatorio)
            {
                proximoRecordatorio = Time.time + 8f;   // después, solo un mensajito
                GameManager.Mensaje(textoPizarron, 4f);
            }
            estabaFrente = frente;
            foreach (SpriteRenderer a in anillosPared) PulsarAnillo(a, 0.85f);

            if (!vioPizarron && cercaPizarron)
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
                else
                {
                    Decir(siguiente - 1);
                    if (cordura != null) cordura.Respiro(5f);
                }
                ActualizarObjetivo();
            }
            else
            {
                Apagar();
                ActualizarObjetivo();
                errores++;
                if (errores == 1) MarcarNumeroEnPared(0);
                else if (errores == 3) MarcarNumeroEnPared(1);
                else if (errores == 5) MarcarNumeroEnPared(2);
                if (cordura != null) cordura.Error("Te apresuraste… algo despertó.");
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
            Decir(frasesAcierto.Length - 1, "La reja se abrió.");
            ActualizarObjetivo();
            EcoEnemigo.BorrarTodos();
            if (cordura != null) cordura.enabled = false;
        }
    }
}
