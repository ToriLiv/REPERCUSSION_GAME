using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Repercusion.Tools
{
    //--room 4: the furniture of each barricade was piled up on top of each other.
    //--this places the pieces one after another (no overlapping), starting from the wall,
    //--and makes the collider match exactly what is drawn
    public static class TidyBarricades
    {
        private const float GAP = 0.4f;   //--space between pieces, so each drawing is seen whole (top-down: the upper part of a drawing needs room)

        [MenuItem("Repercusión/20. Ordenar barricadas de la sala 4", priority = 39)]
        public static void Tidy()
        {
            //--from the command line no scene is open: open the game scene
            if (GameObject.Find("Room4_Chase") == null) EditorSceneManager.OpenScene("Assets/Repercusion/Scenes/Demo.unity");
            GameObject room = GameObject.Find("Room4_Chase");
            Transform root = room != null ? room.transform.Find("Barricades") : null;
            if (root == null) { Debug.LogError("Repercusión: no encontré Room4_Chase/Barricades"); return; }
            Bounds area = room.GetComponent<BoxCollider2D>().bounds;
            float floorMin = area.min.y + 0.1f, floorMax = area.max.y - 0.2f;
            float maxHeight = 4.6f;   //--leaves a passage of ~2.4 m on the other side

            int index = 0;
            foreach (Transform barricade in root)
            {
                bool fromBottom = index % 2 == 0;
                index++;
                Undo.RecordObject(barricade, "Ordenar barricadas");

                //--pieces sorted by their current height in the pile
                List<Transform> pieces = new List<Transform>();
                foreach (Transform piece in barricade) pieces.Add(piece);
                pieces.Sort((a, b) => a.position.y.CompareTo(b.position.y));

                float used = 0f;
                float start = fromBottom ? floorMin : floorMax;
                foreach (Transform piece in pieces)
                {
                    //--the small filler pieces looked like objects floating on top of the furniture: keep them off
                    if (piece.name.StartsWith("Extra_")) { Undo.RecordObject(piece.gameObject, "Ordenar"); piece.gameObject.SetActive(false); continue; }
                    Bounds pb = DrawnBounds(piece);
                    float h = pb.size.y;
                    //--a piece that no longer fits is turned off (not deleted, she can turn it back on)
                    if (used + h > maxHeight + 0.01f) { Undo.RecordObject(piece.gameObject, "Ordenar"); piece.gameObject.SetActive(false); continue; }
                    Undo.RecordObject(piece, "Ordenar");
                    piece.gameObject.SetActive(true);
                    //--target bottom (from the floor up) or top (from the ceiling down) of this piece
                    float targetMinY = fromBottom ? start + used : start - used - h;
                    float dy = targetMinY - pb.min.y;
                    float dx = barricade.position.x - pb.center.x;
                    piece.position += new Vector3(dx, dy, 0f);
                    used += h + GAP;
                }
                //--fill the space left with single small pieces (chairs, crates...) taken from the room's furniture
                //--only the first time: if it already has extra pieces, don't add more
                List<SpriteRenderer> smalls = new List<SpriteRenderer>();   //--no more filler pieces (they looked stacked on top)
                int tries = 0;
                while (smalls.Count > 0 && tries++ < 12)
                {
                    SpriteRenderer model = smalls[(index + tries) % smalls.Count];
                    float h = SpriteSize(model).y;
                    if (used + h > maxHeight + 0.01f) { smalls.Remove(model); continue; }
                    GameObject extra = Object.Instantiate(model.gameObject, barricade);
                    extra.name = "Extra_" + model.name + "_" + tries;
                    extra.SetActive(true);
                    foreach (Collider2D c in extra.GetComponentsInChildren<Collider2D>(true)) Object.DestroyImmediate(c);
                    Undo.RegisterCreatedObjectUndo(extra, "Ordenar");
                    SpriteRenderer esr = extra.GetComponent<SpriteRenderer>();
                    //--sprite box in world units (pivot can be anywhere, so use the sprite's own bounds)
                    Vector3 scale = extra.transform.lossyScale;
                    Bounds local = esr.sprite.bounds;
                    float centerX = extra.transform.position.x + local.center.x * scale.x;
                    float minY = extra.transform.position.y + local.min.y * scale.y;
                    float targetMinY = fromBottom ? start + used : start - used - h;
                    extra.transform.position += new Vector3(barricade.position.x - centerX, targetMinY - minY, 0f);
                    used += h + GAP;
                }
                used = Mathf.Max(0.5f, used - GAP);

                //--colliders on the BASE of each piece (top-down style: the upper part of a drawing is height,
                //--not floor). Each base reaches up to the next piece of the pile, or to the wall, so the space
                //--"behind" a piece that is really covered by furniture can't be crossed
                BoxCollider2D whole = barricade.GetComponent<BoxCollider2D>();
                if (whole != null) Undo.DestroyObjectImmediate(whole);
                List<Transform> shown = new List<Transform>();
                foreach (Transform piece in barricade)
                {
                    foreach (BoxCollider2D old in piece.GetComponentsInChildren<BoxCollider2D>(true)) Undo.DestroyObjectImmediate(old);
                    //--a piece with nothing drawn (its drawings were moved out) gets no collider: it would be an invisible wall
                    if (piece.gameObject.activeSelf && piece.GetComponentInChildren<SpriteRenderer>() != null) shown.Add(piece);
                }
                shown.Sort((a, b) => DrawnBounds(a).min.y.CompareTo(DrawnBounds(b).min.y));
                for (int i = 0; i < shown.Count; i++)
                {
                    Bounds pb = DrawnBounds(shown[i]);
                    float bottom = pb.min.y + 0.05f;
                    float top;
                    if (i + 1 < shown.Count) top = DrawnBounds(shown[i + 1]).min.y + 0.05f;   //--up to the next piece
                    else if (!fromBottom) top = area.max.y;                                     //--pile hangs from the wall
                    else top = pb.min.y + BaseHeight(pb.size.y);                                //--last piece: only its base
                    top = Mathf.Max(top, bottom + 0.3f);
                    BoxCollider2D c = Undo.AddComponent<BoxCollider2D>(shown[i].gameObject);
                    Vector3 scale = shown[i].lossyScale;
                    float sx = Mathf.Max(0.01f, Mathf.Abs(scale.x)), sy = Mathf.Max(0.01f, Mathf.Abs(scale.y));
                    c.size = new Vector2(pb.size.x * 0.85f / sx, (top - bottom) / sy);
                    Vector3 center = new Vector3(pb.center.x, (bottom + top) / 2f, 0f) - shown[i].position;
                    c.offset = new Vector2(center.x / scale.x, center.y / scale.y);
                }
            }
            SeparateLooseProps(room.transform, root, area);
            EditorSceneManager.MarkSceneDirty(room.scene);
            EditorSceneManager.SaveScene(room.scene);
            Debug.Log("Repercusión: barricadas de la sala 4 ordenadas");
        }

        //--the props placed by hand around the barricades (crates, cabinets, lanterns...) can end up
        //--drawn over a barricade or over each other. Each one slides sideways to the nearest free spot,
        //--leaving a small space around it, so every object is seen whole
        private static void SeparateLooseProps(Transform room, Transform barricades, Bounds area)
        {
            const float SPACE = 0.4f;   //--free space kept around every object
            List<Bounds> taken = new List<Bounds>();
            foreach (SpriteRenderer sr in barricades.GetComponentsInChildren<SpriteRenderer>())
                if (sr.sprite != null) taken.Add(SpriteBox(sr));
            Transform torches = room.Find("Torches");
            if (torches != null)
                foreach (SpriteRenderer sr in torches.GetComponentsInChildren<SpriteRenderer>())
                    if (sr.sprite != null) taken.Add(SpriteBox(sr));

            //--loose props: solid (collider + height sorting), inside the room, not part of a barricade
            List<SpriteRenderer> loose = new List<SpriteRenderer>();
            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
            {
                if (sr.sprite == null || sr.transform.IsChildOf(barricades)) continue;
                if (torches != null && sr.transform.IsChildOf(torches)) continue;
                if (sr.GetComponent<BoxCollider2D>() == null || sr.GetComponent<HeightSorting>() == null) continue;
                Vector3 p = sr.transform.position;
                if (!area.Contains(new Vector3(p.x, p.y, area.center.z))) continue;
                loose.Add(sr);
            }
            loose.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

            foreach (SpriteRenderer sr in loose)
            {
                Bounds box = SpriteBox(sr);
                float best = 0f;
                bool found = false;
                //--try 0, then a bit right/left, further each time (up to 4 m)
                for (int step = 0; step <= 40 && !found; step++)
                {
                    for (int side = 0; side < (step == 0 ? 1 : 2) && !found; side++)
                    {
                        float dx = step * 0.1f * (side == 0 ? 1f : -1f);
                        Bounds moved = box;
                        moved.center += new Vector3(dx, 0f, 0f);
                        if (moved.min.x < area.min.x + 0.5f || moved.max.x > area.max.x - 0.5f) continue;
                        if (!Hits(moved, taken, SPACE)) { best = dx; found = true; }
                    }
                }
                if (found && best != 0f)
                {
                    Undo.RecordObject(sr.transform, "Separar props");
                    sr.transform.position += new Vector3(best, 0f, 0f);
                    box.center += new Vector3(best, 0f, 0f);
                }
                taken.Add(box);
            }
        }

        //--how much of a drawing is "floor": a third of tall furniture, half of low pieces
        public static float BaseHeight(float drawnHeight)
        {
            return drawnHeight > 1.4f ? drawnHeight * 0.3f : drawnHeight * 0.5f;
        }

        private static bool Hits(Bounds box, List<Bounds> others, float space)
        {
            foreach (Bounds o in others)
                if (box.min.x < o.max.x + space && box.max.x > o.min.x - space &&
                    box.min.y < o.max.y + space && box.max.y > o.min.y - space) return true;
            return false;
        }

        //--world box of one drawing
        private static Bounds SpriteBox(SpriteRenderer sr)
        {
            Vector3 scale = sr.transform.lossyScale;
            Bounds local = sr.sprite.bounds;
            Vector3 c = sr.transform.position + Vector3.Scale(local.center, scale);
            return new Bounds(new Vector3(c.x, c.y, 0f), new Vector3(Mathf.Abs(local.size.x * scale.x), Mathf.Abs(local.size.y * scale.y), 0f));
        }

        //--single sprites of the room's furniture that are short (up to 1.2 m tall) and narrower than the barricade
        private static List<SpriteRenderer> SmallPieces(Transform room)
        {
            List<SpriteRenderer> list = new List<SpriteRenderer>();
            Transform obstacles = room.Find("Obstacles");
            if (obstacles == null) return list;
            foreach (SpriteRenderer sr in obstacles.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sprite == null) continue;
                Vector2 size = SpriteSize(sr);   //--the furniture group is off, so measure the sprite itself
                if (size.y <= 1.2f && size.x <= 2.1f) list.Add(sr);
            }
            return list;
        }

        private static Vector2 SpriteSize(SpriteRenderer sr)
        {
            Vector3 scale = sr.transform.lossyScale;
            Vector3 size = sr.sprite.bounds.size;
            return new Vector2(Mathf.Abs(size.x * scale.x), Mathf.Abs(size.y * scale.y));
        }

        //--box around everything drawn inside the piece (all its sprites)
        private static Bounds DrawnBounds(Transform piece)
        {
            //--measured from the sprites themselves, so it also works for pieces that are turned off
            Bounds b = new Bounds(piece.position, Vector3.zero);
            bool first = true;
            foreach (SpriteRenderer sr in piece.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sprite == null) continue;
                Vector3 scale = sr.transform.lossyScale;
                Bounds local = sr.sprite.bounds;
                Vector3 c = sr.transform.position + Vector3.Scale(local.center, scale);
                Bounds w = new Bounds(c, new Vector3(Mathf.Abs(local.size.x * scale.x), Mathf.Abs(local.size.y * scale.y), 0f));
                if (first) { b = w; first = false; } else b.Encapsulate(w);
            }
            if (first) b.size = Vector3.one * 0.5f;
            return b;
        }
    }
}
