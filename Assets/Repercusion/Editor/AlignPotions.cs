using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Repercusion
{
    //--puts every Potion standing on the shelf right under it (same baseline for all)
    public static class AlignPotions
    {
        [MenuItem("Repercusion/Setup/Align Potions On Shelves")]
        private static void Align()
        {
            SpriteRenderer[] all = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            int moved = 0;
            foreach (SpriteRenderer potion in all)
            {
                if (!potion.name.StartsWith("Potion")) continue;
                SpriteRenderer shelf = NearestShelf(potion, all);
                if (shelf == null) continue;

                //--shelf surface: a little under the top edge of the plank drawing
                Vector2 sMin, sMax;
                DrawnBounds(shelf, out sMin, out sMax);
                float surface = sMax.y - (sMax.y - sMin.y) * 0.12f;

                Vector2 pMin, pMax;
                DrawnBounds(potion, out pMin, out pMax);
                float dy = surface - pMin.y;
                if (Mathf.Abs(dy) < 0.001f) continue;

                Undo.RecordObject(potion.transform, "Align Potions");
                potion.transform.position += new Vector3(0f, dy, 0f);
                moved++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Potions aligned: " + moved);
        }

        //--closest shelf whose width covers the potion
        private static SpriteRenderer NearestShelf(SpriteRenderer potion, SpriteRenderer[] all)
        {
            SpriteRenderer best = null;
            float bestDist = 3f;
            Vector3 p = potion.bounds.center;
            foreach (SpriteRenderer s in all)
            {
                if (!s.name.Contains("Shelf")) continue;
                Bounds b = s.bounds;
                if (p.x < b.min.x || p.x > b.max.x) continue;
                float d = Mathf.Abs(p.y - b.max.y);
                if (d < bestDist) { bestDist = d; best = s; }
            }
            return best;
        }

        //--world bounds of the drawn pixels (sprite mesh), not the empty space around them
        private static void DrawnBounds(SpriteRenderer r, out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            if (r.sprite == null) { min = r.bounds.min; max = r.bounds.max; return; }
            foreach (Vector2 v in r.sprite.vertices)
            {
                Vector2 w = r.transform.TransformPoint(v);
                min = Vector2.Min(min, w);
                max = Vector2.Max(max, w);
            }
        }
    }
}
