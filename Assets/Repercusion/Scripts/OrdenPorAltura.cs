using UnityEngine;

namespace Repercusion
{
    // Lo que está más abajo en pantalla se dibuja delante (vista 3/4).
    // pie: distancia del centro del sprite a la base (donde "toca el piso").
    [RequireComponent(typeof(SpriteRenderer))]
    public class OrdenPorAltura : MonoBehaviour
    {
        public float pie = -0.9f;
        public int extra = 0;
        public float alturaReferencia = 50f;

        private SpriteRenderer sr;
        private int baseOrden;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            baseOrden = sr.sortingOrder - extra;
        }

        private void LateUpdate()
        {
            float y = transform.position.y + pie;
            sr.sortingOrder = baseOrden + extra + Mathf.RoundToInt((alturaReferencia - y) * 20f);
        }

        public static void Agregar(GameObject go, float pie, int extra = 0)
        {
            if (go == null) return;
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) return;
            OrdenPorAltura o = go.GetComponent<OrdenPorAltura>();
            if (o == null) o = go.AddComponent<OrdenPorAltura>();
            o.pie = pie; o.extra = extra;
        }
    }
}
