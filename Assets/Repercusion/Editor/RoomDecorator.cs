using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion.Tools
{
    //--fills every room with the props from Arte/Props_Sala1v2.png
    public static partial class RepercusionTools
    {
        private const string LAMP = "Props_Sala1v2_1", SPOTLIGHT = "Props_Sala1v2_2", LANTERN = "Props_Sala1v2_4";
        private const string WALL_LANTERN = "Props_Sala1v2_5", PIPE = "Props_Sala1v2_8", BLUEPRINT = "Props_Sala1v2_14";
        private const string FLOOR_GRATE = "Props_Sala1v2_16", WALL_VENT = "Props_Sala1v2_17";
        private const string GREEN_POTION = "Props_Sala1v2_13", FLASK = "Props_Sala1v2_21", GLASS = "Props_Sala1v2_22";
        private const string JAR = "Props_Sala1v2_23", PURPLE_FLASK = "Props_Sala1v2_24", PURPLE_POTION = "Props_Sala1v2_25";
        private const string GLASS2 = "Props_Sala1v2_26", GLASS3 = "Props_Sala1v2_30";

        private enum Placement { Floor, Wall, Flat }

        private struct DecorPiece
        {
            public string sprite; public float x;
            public float y;
            [FormerlySerializedAs("alto")] public float height;
            [FormerlySerializedAs("donde")] public Placement where;
            [FormerlySerializedAs("solido")] public bool solid;
            public DecorPiece(string s, float x, float y, float height, Placement d = Placement.Floor, bool solid = false)
            { sprite = s; this.x = x; this.y = y; this.height = height; where = d; this.solid = solid; }
        }

        private static readonly List<Bounds> occupied = new List<Bounds>();
        private static bool room1Potions, isRoom3;

        [MenuItem(MENU + "16. Decorar salas con props", priority = 35)]
        public static void DecorateRoomsWithProps()
        {
            LoadProps();
            if (props.Count == 0) { Debug.LogWarning("Repercusión: no encontré " + PROPS_SHEET); return; }

            GameObject echo = FindEcho();
            SpriteRenderer echoSr = echo != null ? echo.GetComponentInChildren<SpriteRenderer>() : null;
            echoHeight = echoSr != null && echoSr.bounds.size.y > 0.1f ? echoSr.bounds.size.y : 1.6f;
            Order order = CalculateOrder();

            int placed = 0;
            room1Potions = false;
            foreach (RoomSanity c in Object.FindObjectsByType<RoomSanity>(FindObjectsInactive.Include))
            {
                BoxCollider2D area = c.GetComponent<BoxCollider2D>();
                if (area == null) continue;
                DecorPiece[] list = null;
                if (c.GetComponent<TorchOrderRoom>() != null) list = Room1List();
                else if (c.GetComponent<InsecurityRoom>() != null) list = Room2List();
                else if (c.GetComponent<FailureRoom>() != null) list = Room3List();
                else if (c.GetComponent<ChaseRoom>() != null) list = Room4List();
                if (list == null) continue;
                isRoom3 = c.GetComponent<FailureRoom>() != null;
                placed += DecorateRoom(c.transform, area.bounds, list, order);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Repercusión: " + placed + " props puestos (Ctrl+Z para deshacer).");
        }

        //--room 1, ambition: the lab of someone who wanted it all
        private static DecorPiece[] Room1List() => new[]
        {
            new DecorPiece(SHELF, 0.08f, 0.82f, 1.75f, Placement.Floor, true),
            new DecorPiece(TABLE, 0.9f, 0.8f, 0.75f, Placement.Floor, true),
            new DecorPiece(LAMP, 0.95f, 0.86f, 0.55f),
            new DecorPiece(CHAIR, 0.8f, 0.74f, 0.8f, Placement.Floor, true),
            new DecorPiece(FILE_CABINET, 0.93f, 0.15f, 1.05f, Placement.Floor, true),
            new DecorPiece(BOX, 0.06f, 0.12f, 0.55f, Placement.Floor, true),
            new DecorPiece(BOX, 0.12f, 0.08f, 0.5f, Placement.Floor, true),
            new DecorPiece(BLUEPRINT, 0.82f, 0.4f, 0.32f, Placement.Flat),
            new DecorPiece(LANTERN, 0.96f, 0.5f, 0.45f),
            new DecorPiece(PAPERS, 0.3f, 0f, 0.55f, Placement.Wall),
            new DecorPiece(WALL_SHELF, 0.55f, 0f, 0.42f, Placement.Wall),
            new DecorPiece(DIPLOMA, 0.38f, 0f, 0.4f, Placement.Wall),
            new DecorPiece(GOLD_MEDAL, 0.86f, 0f, 0.36f, Placement.Wall),
            new DecorPiece(SILVER_MEDAL, 0.91f, 0f, 0.36f, Placement.Wall),
            new DecorPiece(WALL_LANTERN, 0.18f, 0f, 0.6f, Placement.Wall),
            new DecorPiece(WALL_LANTERN, 0.78f, 0f, 0.6f, Placement.Wall),
        };

        //--room 2, insecurity: an empty theater
        private static DecorPiece[] Room2List() => new[]
        {
            new DecorPiece(SPOTLIGHT, 0.04f, 0.75f, 1.35f, Placement.Floor, true),
            new DecorPiece(SPOTLIGHT, 0.96f, 0.75f, 1.35f, Placement.Floor, true),
            new DecorPiece(SPOTLIGHT, 0.96f, 0.15f, 1.35f, Placement.Floor, true),
            new DecorPiece(SPOTLIGHT, 0.5f, 0.85f, 1.35f),   //--not solid: it must not block the watchers' lanes
            new DecorPiece(THEATER_CHAIR, 0.06f, 0.2f, 0.8f, Placement.Floor, true),
            new DecorPiece(THEATER_CHAIR, 0.13f, 0.12f, 0.8f, Placement.Floor, true),
            new DecorPiece(CHAIR, 0.88f, 0.45f, 0.8f, Placement.Floor, true),
            new DecorPiece(BOX, 0.04f, 0.45f, 0.55f, Placement.Floor, true),
            new DecorPiece(SMALL_PAPER, 0.6f, 0.08f, 0.18f, Placement.Flat),
            new DecorPiece(WALL_LANTERN, 0.25f, 0f, 0.6f, Placement.Wall),
            new DecorPiece(WALL_LANTERN, 0.75f, 0f, 0.6f, Placement.Wall),
            new DecorPiece(WALL_VENT, 0.5f, 0f, 0.35f, Placement.Wall),
            new DecorPiece(PAPERS, 0.9f, 0f, 0.5f, Placement.Wall),
        };

        //--room 3, failure: a lab after the accident
        private static DecorPiece[] Room3List() => new[]
        {
            new DecorPiece(TABLE, 0.88f, 0.25f, 0.75f, Placement.Floor, true),
            new DecorPiece(CHAIR, 0.78f, 0.18f, 0.8f, Placement.Floor, true),
            new DecorPiece(BLUEPRINT, 0.3f, 0.12f, 0.32f, Placement.Flat),
            new DecorPiece(FLOOR_GRATE, 0.5f, 0.55f, 0.4f, Placement.Flat),
            new DecorPiece(FLOOR_GRATE, 0.2f, 0.75f, 0.4f, Placement.Flat),
            new DecorPiece(BOX, 0.06f, 0.1f, 0.55f, Placement.Floor, true),
            new DecorPiece(BOX, 0.12f, 0.16f, 0.5f, Placement.Floor, true),
            new DecorPiece(BOX, 0.94f, 0.8f, 0.55f, Placement.Floor, true),
            new DecorPiece(CHAIR, 0.3f, 0.8f, 0.8f, Placement.Floor, true),
            new DecorPiece(THEATER_CHAIR, 0.65f, 0.1f, 0.8f, Placement.Floor, true),
            new DecorPiece(OPEN_BOOK, 0.4f, 0.3f, 0.2f, Placement.Flat),
            new DecorPiece(OLD_PHOTO, 0.7f, 0.6f, 0.18f, Placement.Flat),
            new DecorPiece(LANTERN, 0.06f, 0.4f, 0.45f),
            new DecorPiece(WALL_LANTERN, 0.15f, 0f, 0.6f, Placement.Wall),
            new DecorPiece(WALL_LANTERN, 0.85f, 0f, 0.6f, Placement.Wall),
            new DecorPiece(DIPLOMA, 0.45f, 0f, 0.4f, Placement.Wall),
            new DecorPiece(PAPERS, 0.68f, 0f, 0.5f, Placement.Wall),
        };

        //--room 4, the chase: a long hall, the decor stays on the edges
        private static DecorPiece[] Room4List() => new[]
        {
            new DecorPiece(WALL_LANTERN, 0.12f, 0f, 0.6f, Placement.Wall),
            new DecorPiece(WALL_VENT, 0.3f, 0f, 0.35f, Placement.Wall),
            new DecorPiece(PAPERS, 0.47f, 0f, 0.5f, Placement.Wall),
            new DecorPiece(LANTERN, 0.66f, 0f, 0.5f, Placement.Wall),
            new DecorPiece(WALL_VENT, 0.84f, 0f, 0.35f, Placement.Wall),
            new DecorPiece(FLOOR_GRATE, 0.2f, 0.5f, 0.4f, Placement.Flat),
            new DecorPiece(FLOOR_GRATE, 0.58f, 0.5f, 0.4f, Placement.Flat),
            new DecorPiece(GLASS, 0.4f, 0.12f, 0.12f, Placement.Flat),
            new DecorPiece(GLASS3, 0.76f, 0.85f, 0.09f, Placement.Flat),
            new DecorPiece(SMALL_PAPER, 0.9f, 0.15f, 0.18f, Placement.Flat),
        };

        private static int DecorateRoom(Transform room, Bounds area, DecorPiece[] list, Order order)
        {
            Transform old = room.Find("Decor_Props");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            GameObject root = new GameObject("Decor_Props");
            Undo.RegisterCreatedObjectUndo(root, "Decorar");
            root.transform.SetParent(room, true);
            root.transform.position = Vector3.zero;

            //--what is already there: doors, torches, tiles, keys, furniture...
            occupied.Clear();
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
            {
                if (r.transform.IsChildOf(root.transform)) continue;
                Bounds b = r.bounds;
                //--Eco's start and the light path stay clear
                if (r.GetComponentInParent<EcoLight>() != null) { b.Expand(new Vector3(4f, 3f, 0f)); occupied.Add(b); continue; }
                if (r.name == "Dot" || r.name.Contains("Arrow") || r.name.Contains("Flecha")) b.Expand(new Vector3(1.6f, 1.6f, 0f));
                if (b.size.x > area.size.x * 0.6f || b.size.y > area.size.y * 0.6f) continue;   //--floors, darkness
                if (!b.Intersects(new Bounds(area.center, area.size + Vector3.one * 4f))) continue;
                occupied.Add(b);
            }
            foreach (Collider2D c in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude))
                if (c.isTrigger && c.transform != room && c.bounds.size.x < area.size.x * 0.5f) occupied.Add(c.bounds);

            int n = 0;
            foreach (DecorPiece p in list)
                if (PutProp(root.transform, area, p, order)) n++;
            return n;
        }

        private static bool PutProp(Transform root, Bounds area, DecorPiece p, Order order)
        {
            if (!props.ContainsKey(p.sprite)) return false;
            Sprite s = props[p.sprite];
            float height = echoHeight * p.height;
            float width = height * s.bounds.size.x / s.bounds.size.y;

            //--tries the spot, then a little to each side
            float[] shifts = { 0f, 0.7f, -0.7f, 1.4f, -1.4f, 2.1f, -2.1f };
            foreach (float dx in shifts)
            {
                float x = Mathf.Lerp(area.min.x + width / 2f + 0.3f, area.max.x - width / 2f - 0.3f, p.x) + dx;
                float yBase = p.where == Placement.Wall
                    ? area.max.y + 0.35f
                    : Mathf.Lerp(area.min.y + 0.3f, area.max.y - height * 0.6f, p.y);
                Vector3 c = new Vector3(x, yBase + height / 2f, 0f);
                Bounds check = new Bounds(c, new Vector3(width + 0.25f, height + 0.25f, 10f));
                if (occupied.Exists(o => o.Intersects(check))) continue;
                CreateProp(root, p, s, c, width, height, order);
                return true;
            }
            //--no room there: looks for a free spot along the edges of the room
            if (!Free(area, p, width, height, out Vector3 center)) return false;
            CreateProp(root, p, s, center, width, height, order);
            return true;
        }

        private static void CreateProp(Transform root, DecorPiece p, Sprite s, Vector3 center, float width, float height, Order order)
        {
            GameObject go = new GameObject(DecorName(p.sprite));
            go.transform.SetParent(root, true);
            float scale = height / s.bounds.size.y;
            go.transform.position = center;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingLayerID = order.layer;
            if (p.where == Placement.Flat) sr.sortingOrder = order.ground + 1;
            else if (p.where == Placement.Wall) sr.sortingOrder = order.objects - 1;
            else { sr.sortingOrder = order.objects; HeightSorting.Add(go, -height / 2f); }

            if (p.solid)
            {
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(s.bounds.size.x * 0.85f, s.bounds.size.y * 0.25f);
                col.offset = new Vector2(0f, -s.bounds.size.y * 0.37f);
            }
            if (p.sprite == SHELF) Trophies(go, order);
            if (p.sprite == WALL_SHELF) ShelfTrophies(go, sr, order);
            if (p.sprite == FILE_CABINET && !room1Potions) { room1Potions = true; Potions(go, width, height, order, false); }
            if (p.sprite == TABLE && isRoom3) Potions(go, width, height, order, true);
            if (p.sprite == LANTERN || p.sprite == WALL_LANTERN || p.sprite == LAMP)
                AddLight(go, "Glow", Vector2.zero, p.sprite == LANTERN ? new Color(0.6f, 0.95f, 1f) : p.sprite == LAMP ? new Color(1f, 0.9f, 0.7f) : new Color(0.6f, 0.65f, 1f), 0.8f, 2.2f);
            occupied.Add(new Bounds(center, new Vector3(width, height, 10f)));
        }

        //--the trophy collection sitting on the wall shelf
        private static void ShelfTrophies(GameObject shelf, SpriteRenderer shelfSr, Order order)
        {
            Vector2 size = shelfSr.sprite.bounds.size;
            float top = size.y * (0.5f - 0.22f);   //--top of the plank, measured on the drawing
            (string sprite, float x, float height)[] items =
            {
                (CUP_TROPHY, -0.36f, 0.8f),
                (OBELISK_TROPHY, -0.17f, 0.95f),
                (ATOM_TROPHY, 0.02f, 0.8f),
                (WINGED_TROPHY, 0.2f, 0.8f),
                (MEDAL_BOX, 0.37f, 0.45f),
            };
            foreach (var it in items)
            {
                if (!props.ContainsKey(it.sprite)) continue;
                Sprite s = props[it.sprite];
                float h = size.y * it.height;
                GameObject t = new GameObject(PropName(it.sprite));
                t.transform.SetParent(shelf.transform, false);
                float e = h / s.bounds.size.y;
                t.transform.localScale = new Vector3(e, e, 1f);
                t.transform.localPosition = new Vector3(size.x * it.x, top + h / 2f, -0.05f);   //--same order as the shelf, a bit closer to the camera
                SpriteRenderer r = t.AddComponent<SpriteRenderer>();
                r.sprite = s;
                r.sortingLayerID = order.layer;
                r.sortingOrder = order.objects - 1;
            }
        }

        private static bool Free(Bounds area, DecorPiece p, float width, float height, out Vector3 center)
        {
            center = Vector3.zero;
            List<float> rows = new List<float>();
            if (p.where == Placement.Wall) rows.Add(area.max.y + 0.35f);
            else
            {
                rows.Add(area.min.y + 0.3f);
                rows.Add(area.max.y - height * 0.6f);
                rows.Add(Mathf.Lerp(area.min.y, area.max.y, 0.5f));
            }
            foreach (float yBase in rows)
                for (float x = area.min.x + width / 2f + 0.3f; x <= area.max.x - width / 2f - 0.3f; x += 0.5f)
                {
                    Bounds b = new Bounds(new Vector3(x, yBase + height / 2f, 0f), new Vector3(width + 0.25f, height + 0.25f, 10f));
                    if (occupied.Exists(o => o.Intersects(b))) continue;
                    center = b.center;
                    return true;
                }
            return false;
        }

        //--potions together on the floor next to a piece of furniture, so they read as decor
        private static void Potions(GameObject furniture, float width, float height, Order order, bool broken)
        {
            Vector3 foot = furniture.transform.position + new Vector3(-width / 2f - 0.75f, -height / 2f, 0f);   //--left side, away from the wall
            (string sprite, float dx, float dy, float height)[] group = broken
                ? new[] { (PURPLE_FLASK, 0.05f, 0.02f, 0.3f), (JAR, 0.28f, 0.06f, 0.22f), (GLASS, 0.45f, -0.05f, 0.1f), (GLASS2, 0.2f, -0.12f, 0.07f), (GLASS3, 0.55f, 0.1f, 0.07f) }
                : new[] { (FLASK, 0.05f, 0.04f, 0.3f), (GREEN_POTION, 0.26f, 0f, 0.24f), (PURPLE_POTION, 0.42f, 0.06f, 0.2f) };
            foreach (var g in group)
            {
                if (!props.ContainsKey(g.sprite)) continue;
                Sprite s = props[g.sprite];
                float h = echoHeight * g.height;
                GameObject p = new GameObject(DecorName(g.sprite));
                p.transform.SetParent(furniture.transform.parent, true);
                p.transform.position = foot + new Vector3(g.dx, g.dy + h / 2f, 0f);
                float e = h / s.bounds.size.y;
                p.transform.localScale = new Vector3(e, e, 1f);
                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                sr.sortingLayerID = order.layer;
                bool glass = g.sprite == GLASS || g.sprite == GLASS2 || g.sprite == GLASS3;
                if (glass) sr.sortingOrder = order.ground + 1;
                else { sr.sortingOrder = order.objects; HeightSorting.Add(p, -h / 2f); }
                //--a bit darker than the furniture so they don't pop like a pickup
                sr.color = new Color(0.82f, 0.82f, 0.82f);
            }
        }

        private static string DecorName(string sprite)
        {
            switch (sprite)
            {
                case LAMP: return "DeskLamp";
                case SPOTLIGHT: return "Spotlight";
                case LANTERN: return "Lantern";
                case WALL_LANTERN: return "WallLantern";
                case PIPE: return "Pipes";
                case BLUEPRINT: return "Blueprint";
                case FLOOR_GRATE: return "FloorGrate";
                case WALL_VENT: return "WallVent";
                case GREEN_POTION: case FLASK: case JAR: case PURPLE_FLASK: case PURPLE_POTION: return "Potion";
                case GLASS: case GLASS2: case GLASS3: return "BrokenGlass";
            }
            return PropName(sprite);
        }
    }
}
