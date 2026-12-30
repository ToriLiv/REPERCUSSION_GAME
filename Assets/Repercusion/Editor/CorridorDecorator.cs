using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Repercusion.Tools
{
    //--corridors: hanging lanterns, pipes and vents on the walls
    public static partial class RepercusionTools
    {
        [MenuItem(MENU + "17. Decorar pasillos", priority = 36)]
        public static void DecorateCorridorsWithProps()
        {
            LoadProps();
            Tilemap floor = MapByName("Tilemap");
            Tilemap col = MapByName("Walls_Collision");
            Tilemap art = MapByName("Walls_Art");
            if (props.Count == 0 || floor == null) { Debug.LogWarning("Repercusión: falta la hoja de props o el piso."); return; }

            GameObject echo = FindEcho();
            SpriteRenderer echoSr = echo != null ? echo.GetComponentInChildren<SpriteRenderer>() : null;
            echoHeight = echoSr != null && echoSr.bounds.size.y > 0.1f ? echoSr.bounds.size.y : 1.6f;
            Order order = CalculateOrder();

            //--floor that is not inside a room = corridor
            List<Bounds> rooms = new List<Bounds>();
            foreach (RoomSanity c in Object.FindObjectsByType<RoomSanity>(FindObjectsInactive.Include))
            {
                BoxCollider2D a = c.GetComponent<BoxCollider2D>();
                if (a != null) { Bounds b = a.bounds; b.Expand(1.5f); rooms.Add(b); }
            }
            //--walkable = floor with no wall drawn or solid on top
            System.Func<int, int, bool> P = (x, y) =>
            {
                Vector3Int c = new Vector3Int(x, y, 0);
                if (y < -400 || floor.GetTile(c) == null) return false;
                if (col != null && col.GetTile(c) != null) return false;
                if (art != null && art.GetTile(c) != null) return false;
                return true;
            };
            System.Func<Vector3, bool> InRoom = w => rooms.Exists(b => b.Contains(new Vector3(w.x, w.y, b.center.z)));

            GameObject old = GameObject.Find("Corridor_Props");
            if (old != null) Undo.DestroyObjectImmediate(old);
            GameObject root = new GameObject("Corridor_Props");
            Undo.RegisterCreatedObjectUndo(root, "Pasillos");

            //--what is already there (torches, gates...)
            occupied.Clear();
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
            {
                Bounds b = r.bounds;
                if (b.size.x > 6f || b.size.y > 6f) continue;
                //--props placed by hand get more room around them: that stretch of wall is already decorated
                bool byHand = r.transform.parent == null && r.sprite != null && r.sprite.name.StartsWith("Props_");
                b.Expand(byHand ? new Vector3(3f, 1.5f, 0f) : new Vector3(0.6f, 0.6f, 0f));
                occupied.Add(b);
            }
            Physics2D.SyncTransforms();

            //--no pipes: lanterns of both kinds, the trophies of the past and a desk lamp now and then
            string[] topWall = { WALL_LANTERN, GOLD_MEDAL, DIPLOMA, LANTERN, OLD_PHOTO, WALL_SHELF, WALL_LANTERN, SILVER_MEDAL, LAMP, LANTERN, DIPLOMA, OLD_PHOTO };
            int iUp = 0, iSide = 0, placed = 0;
            BoundsInt limits = floor.cellBounds;

            for (int y = limits.yMin; y < limits.yMax; y++)
                for (int x = limits.xMin; x < limits.xMax; x++)
                {
                    if (!P(x, y)) continue;
                    Vector3 center = floor.GetCellCenterWorld(new Vector3Int(x, y, 0));
                    if (InRoom(center)) continue;
                    //--floor hidden under a wall object (the rooms' walls are objects, not tiles)
                    if (System.Array.Exists(Physics2D.OverlapPointAll(center), c => !c.isTrigger)) continue;

                    //--top wall of a horizontal corridor: every 3 tiles
                    if (!P(x, y + 1) && P(x - 1, y) && P(x + 1, y) && ((x % 3) + 3) % 3 == 0)
                    {
                        string s = topWall[iUp % topWall.Length];
                        float height = echoHeight * WallHeight(s);
                        if (HangProp(root.transform, s, new Vector3(center.x, center.y + 0.5f + 0.3f, 0f), height, false, order)) { iUp++; placed++; }
                        continue;
                    }

                    //--side walls of a vertical corridor: a hanging lantern every 4 tiles
                    if (P(x, y + 1) && P(x, y - 1) && ((y % 4) + 4) % 4 == 0)
                    {
                        bool left = !P(x - 1, y), right = !P(x + 1, y);
                        if (left == right) continue;
                        bool flip = right;
                        float dx = left ? -0.25f : 0.25f;
                        string s = (iSide % 2 == 1) ? LANTERN : WALL_LANTERN;
                        float height = echoHeight * (s == LANTERN ? 0.5f : 0.55f);
                        if (HangProp(root.transform, s, new Vector3(center.x + dx, center.y, 0f), height, flip, order)) { iSide++; placed++; }
                    }

                    //--a vent on the floor here and there
                    if (P(x, y + 1) && P(x, y - 1) && P(x - 1, y) && P(x + 1, y) && ((x * 7 + y * 13) % 23 == 0))
                    {
                        if (HangProp(root.transform, FLOOR_GRATE, center, echoHeight * 0.3f, false, order, true)) placed++;
                    }
                }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Repercusión: " + placed + " props en los pasillos (Ctrl+Z para deshacer).");
        }

        //--height on the wall compared to Eco (medals, diploma and photo at the size used by hand in the scene)
        private static float WallHeight(string s)
        {
            if (s == GOLD_MEDAL || s == SILVER_MEDAL) return 0.6f;
            if (s == DIPLOMA || s == OLD_PHOTO) return 0.5f;
            if (s == WALL_SHELF) return 0.42f;
            if (s == LAMP) return 0.55f;
            if (s == WALL_VENT) return 0.32f;
            return 0.6f;
        }

        private static bool HangProp(Transform root, string sprite, Vector3 center, float height, bool flip, Order order, bool onFloor = false)
        {
            if (!props.ContainsKey(sprite)) return false;
            Sprite s = props[sprite];
            float width = height * s.bounds.size.x / s.bounds.size.y;
            Bounds b = new Bounds(center, new Vector3(width, height, 10f));
            if (occupied.Exists(o => o.Intersects(b))) return false;

            GameObject go = new GameObject(DecorName(sprite));
            go.transform.SetParent(root, true);
            go.transform.position = center;
            float e = height / s.bounds.size.y;
            go.transform.localScale = new Vector3(flip ? -e : e, e, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingLayerID = order.layer;
            sr.sortingOrder = onFloor ? order.ground + 1 : order.objects - 1;
            if (sprite == WALL_LANTERN) AddLight(go, "Glow", Vector2.zero, new Color(0.6f, 0.65f, 1f), 0.7f, 2.4f);
            if (sprite == LANTERN) AddLight(go, "Glow", Vector2.zero, new Color(0.45f, 0.95f, 0.9f), 0.7f, 2.4f);   //--turquoise, like its glass
            if (sprite == WALL_SHELF) ShelfTrophies(go, sr, order);
            if (sprite == LAMP) AddLight(go, "Glow", new Vector2(0.35f, 0.2f) / e, new Color(1f, 0.88f, 0.65f), 0.8f, 2.2f);   //--light from the shade
            Bounds occupies = b; occupies.Expand(0.8f);
            occupied.Add(occupies);
            return true;
        }
    }
}
