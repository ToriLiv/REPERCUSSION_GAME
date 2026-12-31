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
        private const float GAP = 0.05f;   //--small space between pieces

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
                bool hasExtras = false;
                foreach (Transform piece in barricade) if (piece.name.StartsWith("Extra_")) hasExtras = true;
                List<SpriteRenderer> smalls = hasExtras ? new List<SpriteRenderer>() : SmallPieces(room.transform);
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

                //--one collider per visible piece, the size of its drawing (a bit smaller so it feels fair).
                //--a single big box around the whole pile left invisible walls in the empty spaces between pieces
                const float INSET = 0.08f;
                BoxCollider2D whole = barricade.GetComponent<BoxCollider2D>();
                if (whole != null) Undo.DestroyObjectImmediate(whole);
                foreach (Transform piece in barricade)
                {
                    foreach (BoxCollider2D old in piece.GetComponentsInChildren<BoxCollider2D>(true)) Undo.DestroyObjectImmediate(old);
                    if (!piece.gameObject.activeSelf) continue;
                    //--each drawing inside the piece (a table, its chair...) gets its own box
                    foreach (SpriteRenderer sr in piece.GetComponentsInChildren<SpriteRenderer>())
                    {
                        if (sr.sprite == null) continue;
                        Bounds local = sr.sprite.bounds;   //--in the sprite's own units, before scale
                        BoxCollider2D c = Undo.AddComponent<BoxCollider2D>(sr.gameObject);
                        Vector3 scale = sr.transform.lossyScale;
                        float ix = INSET / Mathf.Max(0.01f, Mathf.Abs(scale.x)), iy = INSET / Mathf.Max(0.01f, Mathf.Abs(scale.y));
                        c.size = new Vector2(Mathf.Max(0.2f, local.size.x - ix * 2f), Mathf.Max(0.2f, local.size.y - iy * 2f));
                        c.offset = local.center;
                    }
                }
            }
            EditorSceneManager.MarkSceneDirty(room.scene);
            EditorSceneManager.SaveScene(room.scene);
            Debug.Log("Repercusión: barricadas de la sala 4 ordenadas");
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
