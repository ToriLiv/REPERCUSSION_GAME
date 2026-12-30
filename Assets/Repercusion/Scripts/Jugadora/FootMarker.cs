using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--marks something that can press plates
    public class FootMarker : MonoBehaviour
    {
        public static readonly List<FootMarker> All = new List<FootMarker>();

        [Tooltip("Offset from center to feet (auto on Eco)")]
        [FormerlySerializedAs("offsetPies")] public Vector2 feetOffset = Vector2.zero;

        public Vector2 FeetPoint => (Vector2)transform.position + feetOffset;

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(FeetPoint, 0.1f);
        }
    }
}
