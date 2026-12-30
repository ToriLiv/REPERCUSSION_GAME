using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Repercusion
{
    //--room 2: every memory paper uses the same drawing and size (the ones most of them already have)
    public static class SameMemorySprite
    {
        [MenuItem("Repercusion/Setup/Same Sprite For All Memories")]
        private static void Apply()
        {
            MemoryPickup[] memories = Object.FindObjectsByType<MemoryPickup>(FindObjectsInactive.Include);
            List<SpriteRenderer> renderers = new List<SpriteRenderer>();
            foreach (MemoryPickup m in memories)
            {
                SpriteRenderer sr = m.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null && sr.sprite != null) renderers.Add(sr);
            }
            if (renderers.Count == 0) { Debug.LogWarning("No memories found"); return; }

            //--the sprite most memories use wins
            Sprite common = renderers.GroupBy(r => r.sprite).OrderByDescending(g => g.Count()).First().Key;
            int changed = 0;
            foreach (SpriteRenderer sr in renderers)
            {
                Debug.Log("Memory " + sr.name + ": " + sr.sprite.name);
                if (sr.sprite == common) continue;
                Undo.RecordObject(sr, "Same Memory Sprite");
                sr.sprite = common;
                changed++;
            }
            MatchSize(renderers);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Memories now use " + common.name + " (changed " + changed + ")");
        }

        //--same size for all: the scale most of them have wins
        private static void MatchSize(List<SpriteRenderer> renderers)
        {
            Vector3 common = renderers.GroupBy(r => Mathf.Round(r.transform.lossyScale.x * 100f))
                                      .OrderByDescending(g => g.Count()).First().First().transform.lossyScale;
            foreach (SpriteRenderer sr in renderers)
            {
                Transform t = sr.transform;
                if (Mathf.Abs(t.lossyScale.x - common.x) < 0.01f) continue;
                Vector3 parent = t.parent != null ? t.parent.lossyScale : Vector3.one;
                Undo.RecordObject(t, "Same Memory Size");
                t.localScale = new Vector3(common.x / parent.x, common.y / parent.y, t.localScale.z);
                Debug.Log("Memory " + sr.name + " resized");
            }
        }
    }
}
