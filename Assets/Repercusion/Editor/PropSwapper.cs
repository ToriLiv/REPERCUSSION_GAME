using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Repercusion.Tools
{
    //--swaps the obstacle walls for the props in Arte/Props_Sala1v2.png
    public static partial class RepercusionTools
    {
        private const string PROPS_SHEET = "Assets/Repercusion/Arte/Props_Sala1v2.png";

        //--sprite names in the sheet
        private const string SHELF = "Props_Sala1v2_0", THEATER_CHAIR = "Props_Sala1v2_3", THEATER_SEATS = "Props_Sala1v2_6";
        private const string TABLE = "Props_Sala1v2_7", PAPERS = "Props_Sala1v2_9", SMALL_PAPER = "Props_Sala1v2_10";
        private const string CUP_TROPHY = "Props_Sala1v2_11", ATOM_TROPHY = "Props_Sala1v2_12";
        private const string FILE_CABINET = "Props_Sala1v2_15", BOX = "Props_Sala1v2_18", CHAIR = "Props_Sala1v2_19";

        //--height of each prop compared to Eco
        private static readonly Dictionary<string, float> propHeight = new Dictionary<string, float>
        {
            { SHELF, 1.75f }, { THEATER_SEATS, 0.85f }, { TABLE, 0.75f }, { CHAIR, 0.8f }, { THEATER_CHAIR, 0.8f },
            { FILE_CABINET, 1.05f }, { BOX, 0.55f }, { PAPERS, 0.5f },
        };

        //--second sheet: shelf, medals, diploma, more trophies, book, photo
        private const string PROPS_SHEET_2 = "Assets/Repercusion/Arte/Props_Sala1 1.png";
        private const string WALL_SHELF = "Props_Sala1 1_4", GOLD_MEDAL = "Props_Sala1 1_9", SILVER_MEDAL = "Props_Sala1 1_10";
        private const string OBELISK_TROPHY = "Props_Sala1 1_11", WINGED_TROPHY = "Props_Sala1 1_16", DIPLOMA = "Props_Sala1 1_17";
        private const string OPEN_BOOK = "Props_Sala1 1_22", MEDAL_BOX = "Props_Sala1 1_23", OLD_PHOTO = "Props_Sala1 1_30";

        private static Dictionary<string, Sprite> props;
        private static float echoHeight;

        //--loads the sprites of both prop sheets
        private static void LoadProps()
        {
            props = new Dictionary<string, Sprite>();
            foreach (string sheet in new[] { PROPS_SHEET, PROPS_SHEET_2 })
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sheet))
                    if (o is Sprite s) props[s.name] = s;

            //--clean copies of the slices that picked up a piece of a neighbor: same name, they replace the sheet's sprite
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CLEAN_PROPS_FOLDER }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.spritePixelsPerUnit != 100f))
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spritePixelsPerUnit = 100f;
                    ti.SaveAndReimport();
                }
                Sprite clean = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (clean != null) props[System.IO.Path.GetFileNameWithoutExtension(path)] = clean;
            }
        }

        private const string CLEAN_PROPS_FOLDER = "Assets/Repercusion/Arte/Props_Limpios";

        //--props already in the scene keep their place and size, only the drawing changes to the clean slice
        [MenuItem(MENU + "18. Usar recortes limpios en la escena", priority = 37)]
        public static void UseCleanSlices()
        {
            LoadProps();
            int n = 0;
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                if (r.sprite == null || !props.TryGetValue(r.sprite.name, out Sprite clean) || clean == r.sprite) continue;
                if (AssetDatabase.GetAssetPath(clean) == AssetDatabase.GetAssetPath(r.sprite)) continue;
                Undo.RecordObject(r, "Recortes limpios");
                r.sprite = clean;
                n++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Repercusión: " + n + " props con recorte limpio (Ctrl+Z para deshacer).");
        }

        [MenuItem(MENU + "15. Cambiar muros por props", priority = 34)]
        public static void SwapWallsForProps()
        {
            LoadProps();
            if (props.Count == 0) { Debug.LogWarning("Repercusión: no encontré " + PROPS_SHEET); return; }

            GameObject echo = FindEcho();
            SpriteRenderer echoSr = echo != null ? echo.GetComponentInChildren<SpriteRenderer>() : null;
            echoHeight = echoSr != null && echoSr.bounds.size.y > 0.1f ? echoSr.bounds.size.y : 1.6f;
            Order order = CalculateOrder();

            //--room 2: rows of theater seats (the crowd that judges you)
            SetOpen("Cover_A", order, THEATER_SEATS);
            SetOpen("Cover_B", order, THEATER_SEATS);
            SetOpen("Cover_C", order, THEATER_SEATS);

            //--room 3: what was left behind
            SetOpen("Rubble_A", order, SHELF, FILE_CABINET, BOX);
            SetOpen("Rubble_B", order, CHAIR, TABLE, BOX, THEATER_CHAIR);

            //--room 4: furniture in the way of the chase
            SetOpen("Block_1", order, BOX, FILE_CABINET);
            SetOpen("Block_2", order, TABLE, CHAIR);
            SetOpen("Block_3", order, SHELF);
            SetOpen("Block_4", order, FILE_CABINET, BOX);
            SetOpen("Block_5", order, CHAIR, TABLE);

            //--room 2 memories are papers now
            for (int i = 1; i <= 3; i++) MemoryPaper(Find("Memory_" + i), order, i == 2 ? SMALL_PAPER : PAPERS);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Repercusión: muros cambiados por props (Ctrl+Z para deshacer).");
        }

        //--puts the props side by side where the wall was, then deletes the wall
        private static void SetOpen(string wallName, Order order, params string[] list)
        {
            GameObject wall = Find(wallName);
            if (wall == null) { Debug.LogWarning("Repercusión: no encontré " + wallName); return; }
            BoxCollider2D wallCol = wall.GetComponent<BoxCollider2D>();
            float width = wallCol != null ? wallCol.size.x : 2.5f;
            float height = wallCol != null ? wallCol.size.y : 3f;
            Vector2 center = wallCol != null ? (Vector2)wall.transform.TransformPoint(wallCol.offset) : (Vector2)wall.transform.position;
            float baseY = center.y - height / 2f + 0.3f;

            //--sizes of each piece
            List<Vector2> size = new List<Vector2>();
            float total = 0f;
            foreach (string n in list)
            {
                Sprite s = props.ContainsKey(n) ? props[n] : null;
                if (s == null) { size.Add(Vector2.zero); continue; }
                float h = echoHeight * propHeight[n];
                float w = h * s.bounds.size.x / s.bounds.size.y;
                size.Add(new Vector2(w, h));
                total += w;
            }
            //--if it doesn't fit, everything shrinks a little
            float shrink = total > width * 1.15f ? width * 1.15f / total : 1f;
            total *= shrink;

            GameObject group = new GameObject(wallName.Replace("Cover", "Seats").Replace("Rubble", "Furniture").Replace("Block", "Furniture"));
            Undo.RegisterCreatedObjectUndo(group, "Props");
            group.transform.SetParent(wall.transform.parent, false);
            group.transform.position = new Vector3(center.x, baseY, 0f);

            float x = -total / 2f;
            for (int i = 0; i < list.Length; i++)
            {
                if (size[i] == Vector2.zero) continue;
                Vector2 t = size[i] * shrink;
                GameObject p = LooseProp(group.transform, list[i], new Vector2(x + t.x / 2f, Random.Range(-0.08f, 0.08f)), t.y, order);
                if (list[i] == SHELF) Trophies(p, order);
                x += t.x;
            }

            //--solid base: blocks Eco and the watchers' sight, like the wall did
            BoxCollider2D col = group.AddComponent<BoxCollider2D>();
            col.size = new Vector2(Mathf.Max(total, 0.5f) * 0.92f, 0.7f);
            col.offset = new Vector2(0f, 0.2f);

            Undo.DestroyObjectImmediate(wall);
        }

        //--one prop with its bottom at "local"
        private static GameObject LooseProp(Transform parent, string sprite, Vector2 local, float height, Order order)
        {
            Sprite s = props[sprite];
            GameObject go = new GameObject(PropName(sprite));
            go.transform.SetParent(parent, false);
            float scale = height / s.bounds.size.y;
            go.transform.localPosition = new Vector3(local.x, local.y + height / 2f, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingLayerID = order.layer;
            sr.sortingOrder = order.objects;
            HeightSorting.Add(go, -height / 2f);
            return go;
        }

        //--the two trophies on the shelves
        private static void Trophies(GameObject shelf, Order order)
        {
            SpriteRenderer shelfSr = shelf.GetComponent<SpriteRenderer>();
            float h = shelfSr.sprite.bounds.size.y;
            HeightSorting oe = shelf.GetComponent<HeightSorting>();

            //--shelf floors measured on the drawing (0 = top, 1 = bottom)
            (string sprite, float x, float floor)[] places =
            {
                (CUP_TROPHY, -0.18f, 0.37f),
                (ATOM_TROPHY, 0.17f, 0.37f),
                (WINGED_TROPHY, 0.12f, 0.645f),
            };
            foreach (var l in places)
            {
                Sprite s = props[l.sprite];
                GameObject t = new GameObject(PropName(l.sprite));
                t.transform.SetParent(shelf.transform, false);
                float height = h * 0.17f;
                float scale = height / s.bounds.size.y;
                t.transform.localScale = new Vector3(scale, scale, 1f);
                t.transform.localPosition = new Vector3(shelfSr.sprite.bounds.size.x * l.x, h * (0.5f - l.floor) + height / 2f, 0f);
                SpriteRenderer sr = t.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                sr.sortingLayerID = order.layer;
                sr.sortingOrder = order.objects + 1;
                //--same sorting point as the shelf, one step in front
                float shelfFoot = oe != null ? oe.foot : 0f;
                HeightSorting.Add(t, shelf.transform.position.y + shelfFoot - t.transform.position.y, 1);
            }
        }

        //--the memory keeps its script, only the drawing changes
        private static void MemoryPaper(GameObject r, Order order, string sprite)
        {
            if (r == null) return;
            Transform flame = r.transform.Find("Flame");
            if (flame != null) Undo.DestroyObjectImmediate(flame.gameObject);
            SpriteRenderer sr = r.GetComponent<SpriteRenderer>();
            Undo.RecordObject(sr, "Props");
            Undo.RecordObject(r.transform, "Props");
            sr.sprite = props[sprite];
            float height = echoHeight * propHeight[PAPERS];
            float scale = height / sr.sprite.bounds.size.y;
            r.transform.localScale = new Vector3(scale, scale, 1f);
            Light2D l = r.GetComponent<Light2D>();
            if (l != null) { Undo.RecordObject(l, "Props"); l.color = new Color(1f, 0.92f, 0.75f); l.intensity = 1f; }
        }

        private static string PropName(string sprite)
        {
            switch (sprite)
            {
                case SHELF: return "Shelf";
                case THEATER_CHAIR: return "TheaterChair";
                case THEATER_SEATS: return "TheaterSeats";
                case TABLE: return "Table";
                case PAPERS: case SMALL_PAPER: return "Papers";
                case CUP_TROPHY: return "TrophyCup";
                case ATOM_TROPHY: return "TrophyAtom";
                case FILE_CABINET: return "FileCabinet";
                case BOX: return "Crate";
                case CHAIR: return "Chair";
                case WALL_SHELF: return "WallShelf";
                case GOLD_MEDAL: return "MedalGold";
                case SILVER_MEDAL: return "MedalSilver";
                case OBELISK_TROPHY: return "TrophyObelisk";
                case WINGED_TROPHY: return "TrophyWinged";
                case DIPLOMA: return "Diploma";
                case OPEN_BOOK: return "OpenBook";
                case MEDAL_BOX: return "MedalBox";
                case OLD_PHOTO: return "OldPhoto";
            }
            return sprite;
        }
    }
}
