using System.Collections.Generic;
using UnityEngine;

namespace Repercusion
{
    //--the standing torches of rooms 3 and 4: solid, sorted by height and counted as fire (she recovers next to them)
    public static class TorchSpots
    {
        private static readonly List<Transform> torches = new List<Transform>();

        //--Play mode can start without reloading scripts: start with an empty list
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart() { torches.Clear(); }

        //--called by each room for every torch it has
        public static void Register(Transform torch)
        {
            if (torch == null) return;
            torches.RemoveAll(t => t == null);
            if (!torches.Contains(torch)) torches.Add(torch);

            //--solid foot: she bumps into the base instead of walking over the flame
            if (torch.GetComponent<Collider2D>() == null)
            {
                BoxCollider2D c = torch.gameObject.AddComponent<BoxCollider2D>();
                c.size = new Vector2(0.7f, 0.5f);
                c.offset = new Vector2(0f, -0.35f);
            }

            //--sorted by height like Eco: if she is behind the torch, the torch covers her
            //--every sprite (pole and flame) uses the same base line, the flame one step in front
            float baseY = torch.position.y - 0.6f;
            foreach (SpriteRenderer sr in torch.GetComponentsInChildren<SpriteRenderer>(true))
                HeightSorting.Add(sr.gameObject, baseY - sr.transform.position.y, sr.transform == torch ? 0 : 1);
        }

        //--is the point next to a lit torch? (around its foot)
        public static bool Nearby(Vector2 p, float radius)
        {
            foreach (Transform t in torches)
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                if (Vector2.Distance(p, (Vector2)t.position + new Vector2(0f, -0.35f)) < radius) return true;
            }
            return false;
        }
    }
}
