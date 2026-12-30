using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Repercusion.Tools
{
    //--one-time fixes to the hand-made decor after the design review (everything can be undone with Ctrl+Z)
    public static partial class RepercusionTools
    {
        [MenuItem(MENU + "19. Ajustes de la revisión de diseño", priority = 38)]
        public static void DesignReviewTweaks()
        {
            LoadProps();
            Undo.SetCurrentGroupName("Ajustes de diseño");
            int group = Undo.GetCurrentGroup();
            int n = 0;

            //--1. first corridor: the middle diploma becomes the photo, and nothing hangs perfectly in line
            SpriteRenderer midDiploma = Nearest("Props_Sala1 1_17", new Vector2(4.98f, 53.82f));
            if (midDiploma != null && props.ContainsKey(OLD_PHOTO))
            {
                float h = midDiploma.bounds.size.y;
                Undo.RecordObject(midDiploma, "Ajustes");
                Undo.RecordObject(midDiploma.transform, "Ajustes");
                midDiploma.sprite = props[OLD_PHOTO];
                float e = h / midDiploma.sprite.bounds.size.y;
                midDiploma.transform.localScale = new Vector3(e, e, 1f);
                midDiploma.transform.rotation = Quaternion.Euler(0f, 0f, -4f);
                midDiploma.name = "OldPhoto_Wall";
                n++;
            }
            n += Nudge(Nearest("Props_Sala1 1_17", new Vector2(3.58f, 53.82f)), new Vector2(0f, 0.12f), 3f);
            n += Nudge(Nearest("Props_Sala1 1_17", new Vector2(6.40f, 53.82f)), new Vector2(0f, -0.1f), -2f);
            n += Nudge(Nearest("Props_Sala1 1_9", new Vector2(-1.50f, 53.50f)), new Vector2(0f, -0.06f), 4f);
            n += Nudge(Nearest("Props_Sala1 1_10", new Vector2(-0.49f, 53.44f)), new Vector2(0f, 0.14f), 0f);
            n += Nudge(Nearest("Props_Sala1 1_9", new Vector2(0.45f, 53.50f)), new Vector2(0f, -0.1f), -5f);

            //--2. room 2: smaller wall lamps, the top stays where it was; the right one away from the gate
            foreach (Vector2 p in new[] { new Vector2(12.95f, 70.19f), new Vector2(21.06f, 70.19f), new Vector2(28.65f, 70.19f) })
            {
                SpriteRenderer lamp = Nearest("Props_Sala1 1_0", p);
                if (lamp == null) continue;
                Transform t = lamp.transform;
                Undo.RecordObject(t, "Ajustes");
                float h = lamp.bounds.size.y;
                t.localScale = new Vector3(t.localScale.x * 0.6f, t.localScale.y * 0.6f, 1f);
                t.position += new Vector3(p.x > 28f ? 0.35f : 0f, h * 0.2f, 0f);
                n++;
            }

            //--3. photos on the floor: smaller and turned, so they read as dropped
            n += Dropped(Nearest("Props_Sala1 1_30", new Vector2(13.23f, 51.12f)), 20f);
            n += Dropped(NearestNamed("OldPhoto", new Vector2(18.50f, 75.63f)), -15f);

            //--4. second corridor shelf: a book and two potions instead of the same trophies as room 1
            SpriteRenderer shelf = NearestNamed("WallShelf", new Vector2(21.5f, 77.88f));
            if (shelf != null && props.ContainsKey(OPEN_BOOK))
            {
                for (int i = shelf.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(shelf.transform.GetChild(i).gameObject);
                Vector2 size = shelf.sprite.bounds.size;
                float top = size.y * (0.5f - 0.22f);
                (string sprite, float x, float height)[] items =
                {
                    (OPEN_BOOK, -0.25f, 0.6f),
                    ("Props_Sala1 1_25", 0.12f, 0.75f),
                    ("Props_Sala1 1_34", 0.3f, 0.7f),
                };
                foreach (var it in items)
                {
                    if (!props.ContainsKey(it.sprite)) continue;
                    Sprite s = props[it.sprite];
                    float h = size.y * it.height;
                    GameObject go = new GameObject(it.sprite == OPEN_BOOK ? "OpenBook" : "Potion");
                    Undo.RegisterCreatedObjectUndo(go, "Ajustes");
                    go.transform.SetParent(shelf.transform, false);
                    float e = h / s.bounds.size.y;
                    go.transform.localScale = new Vector3(e, e, 1f);
                    go.transform.localPosition = new Vector3(size.x * it.x, top + h / 2f, -0.05f);
                    SpriteRenderer r = go.AddComponent<SpriteRenderer>();
                    r.sprite = s;
                    r.sortingLayerID = shelf.sortingLayerID;
                    r.sortingOrder = shelf.sortingOrder;
                }
                n++;
            }

            //--5. no pipes anywhere
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
                if (r != null && r.name.StartsWith("Pipes")) { Undo.DestroyObjectImmediate(r.gameObject); n++; }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Repercusión: " + n + " ajustes de diseño (Ctrl+Z para deshacer).");
        }

        //--the object using that sprite closest to a point (within 1 unit)
        private static SpriteRenderer Nearest(string sprite, Vector2 p)
        {
            SpriteRenderer best = null; float d = 1f;
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
            {
                if (r.sprite == null || r.sprite.name != sprite) continue;
                float dd = Vector2.Distance(r.transform.position, p);
                if (dd < d) { d = dd; best = r; }
            }
            return best;
        }

        private static SpriteRenderer NearestNamed(string name, Vector2 p)
        {
            SpriteRenderer best = null; float d = 1f;
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
            {
                if (!r.name.StartsWith(name)) continue;
                float dd = Vector2.Distance(r.transform.position, p);
                if (dd < d) { d = dd; best = r; }
            }
            return best;
        }

        private static int Nudge(SpriteRenderer r, Vector2 move, float angle)
        {
            if (r == null) return 0;
            Undo.RecordObject(r.transform, "Ajustes");
            r.transform.position += (Vector3)move;
            r.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            return 1;
        }

        private static int Dropped(SpriteRenderer r, float angle)
        {
            if (r == null) return 0;
            Undo.RecordObject(r.transform, "Ajustes");
            Undo.RecordObject(r, "Ajustes");
            r.transform.localScale = new Vector3(r.transform.localScale.x * 0.7f, r.transform.localScale.y * 0.7f, 1f);
            r.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            r.color = new Color(0.85f, 0.85f, 0.85f);   //--a bit dusty, it is on the floor
            return 1;
        }
    }
}
