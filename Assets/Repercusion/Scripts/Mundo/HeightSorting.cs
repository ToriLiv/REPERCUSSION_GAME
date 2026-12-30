using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--lower on screen draws in front
    [RequireComponent(typeof(SpriteRenderer))]
    public class HeightSorting : MonoBehaviour
    {
        [FormerlySerializedAs("pie")] public float foot = -0.9f;
        public int extra = 0;
        //--fixed reference
        private const float referenceHeight = 300f;

        private SpriteRenderer sr;
        private int baseOrder;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            baseOrder = sr.sortingOrder - extra;
        }

        private void LateUpdate()
        {
            float y = transform.position.y + foot;
            sr.sortingOrder = baseOrder + extra + Mathf.RoundToInt((referenceHeight - y) * 20f);
        }

        public static void Add(GameObject go, float foot, int extra = 0)
        {
            if (go == null) return;
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) return;
            HeightSorting o = go.GetComponent<HeightSorting>();
            if (o == null) o = go.AddComponent<HeightSorting>();
            o.foot = foot; o.extra = extra;
        }
    }
}
