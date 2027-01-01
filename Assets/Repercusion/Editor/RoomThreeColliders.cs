using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Repercusion.Tools
{
    //--room 3: the furniture had one wide collider per pile (Rubble/Furniture_A, Furniture_B) that didn't match
    //--the drawings, and some standing props had no collider at all.
    //--this gives every standing piece its own collider on its BASE (top-down style, like room 4),
    //--so what you see in the editor with the collider gizmos is what happens in the game
    public static class RoomThreeColliders
    {
        //--names of the props that stand on the floor (the rest: papers, glass, grates... stay walkable)
        private static readonly string[] SOLID = { "Chair", "Crate", "Table", "TheaterChair", "Lantern", "FileCabinet", "Shelf" };

        [MenuItem("Repercusión/22. Choques en la base (sala 3)", priority = 41)]
        public static void Fix()
        {
            if (GameObject.Find("Room3_Failure") == null) EditorSceneManager.OpenScene("Assets/Repercusion/Scenes/Demo.unity");
            GameObject room = GameObject.Find("Room3_Failure");
            if (room == null) { Debug.LogError("Repercusión: no encontré Room3_Failure"); return; }

            int count = 0;
            //--1) piles: the wide group collider goes off, each drawing gets its own base
            Transform rubble = room.transform.Find("Rubble");
            if (rubble != null)
            {
                foreach (Transform group in rubble)
                {
                    BoxCollider2D wide = group.GetComponent<BoxCollider2D>();
                    if (wide != null && group.GetComponent<SpriteRenderer>() == null) { Undo.RecordObject(wide, "Sala 3"); wide.enabled = false; }
                    foreach (Transform piece in group)
                    {
                        if (!IsSolid(piece.name)) continue;   //--trophies and small things standing on the furniture: no collider
                        if (SetBase(piece)) count++;
                    }
                }
            }
            //--2) loose props that stand on the floor
            Transform decor = room.transform.Find("Decor_Props");
            if (decor != null)
            {
                foreach (Transform prop in decor)
                {
                    if (!IsSolid(prop.name)) continue;
                    if (SetBase(prop)) count++;
                }
            }
            EditorSceneManager.MarkSceneDirty(room.scene);
            EditorSceneManager.SaveScene(room.scene);
            Debug.Log("Repercusión: sala 3, " + count + " muebles con choque en la base");
        }

        private static bool IsSolid(string name)
        {
            foreach (string s in SOLID) if (name == s || name.StartsWith(s + "_") || name.StartsWith(s + " (")) return true;
            return false;
        }

        //--collider on the base of the drawing + height sorting from that base.
        //--things standing on the piece (trophies on a shelf) have no collider of their own
        private static bool SetBase(Transform piece)
        {
            SpriteRenderer sr = piece.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return false;
            Bounds local = sr.sprite.bounds;
            Vector3 scale = piece.lossyScale;
            float sy = Mathf.Max(0.01f, Mathf.Abs(scale.y));
            float baseH = TidyBarricades.BaseHeight(local.size.y * sy) / sy;   //--in the sprite's own units

            BoxCollider2D c = piece.GetComponent<BoxCollider2D>();
            if (c == null) c = Undo.AddComponent<BoxCollider2D>(piece.gameObject);
            Undo.RecordObject(c, "Sala 3");
            c.enabled = true;
            c.isTrigger = false;
            c.size = new Vector2(local.size.x * 0.85f, baseH);
            c.offset = new Vector2(local.center.x, local.min.y + baseH / 2f);

            HeightSorting hs = piece.GetComponent<HeightSorting>();
            if (hs == null) hs = Undo.AddComponent<HeightSorting>(piece.gameObject);
            Undo.RecordObject(hs, "Sala 3");
            hs.foot = local.min.y * scale.y;
            return true;
        }
    }
}
