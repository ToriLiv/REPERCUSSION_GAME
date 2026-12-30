using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Repercusion.Tools
{
    //--demo map
    public static partial class RepercusionTools
    {
        //--floors (in tiles, corners included)
        private static readonly RectInt[] FLOORS =
        {
            R(-12, 20, 36, 47),   //--room 1
            R(-7, -5, 48, 53),   //--exits through the room 1 gate
            R(-7, 18, 51, 53),   //--corridor to the right
            R(16, 18, 51, 58),   //--up to room 2
            R(10, 29, 58, 68),   //--room 2 (20 × 11)
            R(25, 27, 68, 76),   //--exits through the room 2 gate
            R(4, 27, 74, 76),   //--corridor to the left
            R(4, 6, 74, 84),   //--up to room 3
            R(-4, 13, 84, 96),   //--room 3 (18 × 13)
            R(-3, -1, 97, 101),   //--exits through the room 3 gate
            R(-6, 38, 101, 107),   //--room 4: the chase
        };
        private static readonly RectInt EXIT_GAP = R(34, 36, 108, 110);   //--room 4 final door   //--gate

        private static RectInt R(int x0, int x1, int y0, int y1) { return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1); }

        //--palette saved far from the map
        private const int PALETTE_Y = -500, PALETTE_N = 26;

        [MenuItem(MENU + "3h. Mapa de la demo: solo las 3 salas + corredores", priority = 25)]
        public static void CreateDemoMap()
        {
            //--(already confirmed

            Prepare(false);
            Order order = CalculateOrder();
            int wallOrder = WallOrder(order);
            Tilemap floor = MapByName("Tilemap"), art = MapByName("Walls_Art"), col = MapByName("Walls_Collision");
            if (floor == null || col == null || art == null) { Debug.LogWarning("Repercusión: faltan los tilemaps."); return; }

            if (!EnsurePalette(floor, art, col)) { Debug.LogWarning("Repercusión: no encontré piezas de pared para copiar."); return; }
            TileBase[,] top = new TileBase[3, PALETTE_N];
            for (int r = 0; r < 3; r++) for (int i = 0; i < PALETTE_N; i++) top[r, i] = art.GetTile(new Vector3Int(i, PALETTE_Y + r, 0));
            TileBase[] leftCorner = new TileBase[3], rightCorner = new TileBase[3];
            for (int r = 0; r < 3; r++) { leftCorner[r] = art.GetTile(new Vector3Int(30, PALETTE_Y + r, 0)); rightCorner[r] = art.GetTile(new Vector3Int(31, PALETTE_Y + r, 0)); }
            TileBase down = art.GetTile(new Vector3Int(32, PALETTE_Y, 0));
            TileBase downLeft = art.GetTile(new Vector3Int(33, PALETTE_Y, 0));
            TileBase downRight = art.GetTile(new Vector3Int(34, PALETTE_Y, 0));
            TileBase leftSide = art.GetTile(new Vector3Int(35, PALETTE_Y, 0));
            TileBase rightSide = art.GetTile(new Vector3Int(36, PALETTE_Y, 0));
            TileBase tFloor = floor.GetTile(new Vector3Int(37, PALETTE_Y, 0));
            TileBase tStone = col.GetTile(new Vector3Int(38, PALETTE_Y, 0));

            //--1) delete objects outside rooms and corridors
            ClearOutside();

            //--2) delete all tiles
            Tilemap[] maps = { floor, art, col };
            foreach (Tilemap tm in maps)
            {
                Undo.RegisterCompleteObjectUndo(tm, "Mapa demo");
                tm.CompressBounds();
                BoundsInt b = tm.cellBounds;
                foreach (Vector3Int c in b.allPositionsWithin)
                    if (c.y > PALETTE_Y + 5) tm.SetTile(c, null);
            }

            HashSet<Vector2Int> F = new HashSet<Vector2Int>();
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (RectInt r in FLOORS)
            {
                for (int x = r.xMin; x < r.xMax; x++) for (int y = r.yMin; y < r.yMax; y++) F.Add(new Vector2Int(x, y));
                minX = Mathf.Min(minX, r.xMin); maxX = Mathf.Max(maxX, r.xMax); minY = Mathf.Min(minY, r.yMin); maxY = Mathf.Max(maxY, r.yMax);
            }
            System.Func<int, int, bool> P = (x, y) => F.Contains(new Vector2Int(x, y));
            System.Func<int, TileBase[]> TopCol = x => { int i = ((x % PALETTE_N) + PALETTE_N) % PALETTE_N; return new[] { top[0, i], top[1, i], top[2, i] }; };

            foreach (Vector2Int c in F) floor.SetTile(new Vector3Int(c.x, c.y, 0), tFloor);

            for (int x = minX - 2; x <= maxX + 2; x++)
                for (int y = minY - 2; y <= maxY + 4; y++)
                {
                    if (P(x, y)) continue;
                    Vector3Int v = new Vector3Int(x, y, 0);
                    //--there's already a wall over room 1
                    bool overRoom1Wall = x >= -13 && x <= 21 && y >= 48 && y <= 50;

                    //--collides with anything touching a floor on one side
                    bool solid = P(x, y - 1) || P(x, y + 1) || P(x + 1, y) || P(x - 1, y);
                    bool side = P(x + 1, y) || P(x - 1, y);
                    TileBase t = null;
                    //--priority: top wall face > bottom wall >
                    if (P(x, y - 1)) t = TopCol(x)[0];
                    else if (P(x, y + 1)) t = down;
                    else if (P(x + 1, y)) t = leftSide;
                    else if (P(x - 1, y)) t = rightSide;
                    else if (P(x, y - 2)) t = TopCol(x)[1];
                    else if (P(x, y - 3) && !P(x, y - 2)) t = TopCol(x)[2];
                    else
                    {
                        for (int r = 0; r < 3 && t == null; r++)
                        {
                            if (P(x + 1, y - 1 - r)) { t = leftCorner[r]; solid |= r == 0; }
                            else if (P(x - 1, y - 1 - r)) { t = rightCorner[r]; solid |= r == 0; }
                        }
                        if (t == null && P(x + 1, y + 1)) { t = downLeft; solid = true; }
                        else if (t == null && P(x - 1, y + 1)) { t = downRight; solid = true; }
                    }
                    if (t == null && !solid) continue;
                    if (overRoom1Wall && !side) { if (solid) col.SetTile(v, tStone); continue; }
                    if (t != null) art.SetTile(v, t);
                    if (solid) col.SetTile(v, tStone);
                }

            //--room 3 exit gate gap
            for (int x = EXIT_GAP.xMin; x < EXIT_GAP.xMax; x++)
                for (int y = EXIT_GAP.yMin; y < EXIT_GAP.yMax; y++)
                {
                    Vector3Int v = new Vector3Int(x, y, 0);
                    art.SetTile(v, null); col.SetTile(v, null); floor.SetTile(v, tFloor);
                }
            foreach (Tilemap tm in maps) EditorUtility.SetDirty(tm);

            //--3) rooms 2 and 3 in their new place
            Sprite[] eF = Frames("sombra", "frente"), eB = Frames("sombra", "espalda"), eR = Frames("sombra", "derecha"), eL = Frames("sombra", "izquierda");
            TorchOrderRoom room1 = Object.FindAnyObjectByType<TorchOrderRoom>();
            InsecurityRoom s2 = BuildRoom2V2(order, wallOrder, room1 != null ? room1.gate : null, eF, eB, eR, eL);
            FailureRoom s3 = BuildRoom3V2(order, wallOrder, s2 != null ? s2.exitGate : null, eF, eB, eR, eL);
            BuildRoom4(order, wallOrder, s3 != null ? s3.exitGate : null, eF, eB, eR, eL);

            //--4) torches in the corridors
            GameObject old = Find("Corridors");
            if (old != null) Undo.DestroyObjectImmediate(old);
            GameObject corridors = new GameObject("Corridors");
            Undo.RegisterCreatedObjectUndo(corridors, "Corredores");
            Vector2[] lights = { new Vector2(-6f, 50.5f), new Vector2(5f, 52f), new Vector2(17.5f, 55.5f), new Vector2(26f, 73f), new Vector2(15f, 75f), new Vector2(5f, 80f), new Vector2(-2f, 100f) };
            for (int i = 0; i < lights.Length; i++)
                AddLight(corridors, "CorridorLight_" + (i + 1), lights[i], new Color(0.75f, 0.8f, 1f), 0.7f, 3.5f);

            //--camera shouldn't get stuck on map limits
            foreach (Repercusion.TopDownCamera cam in Object.FindObjectsByType<Repercusion.TopDownCamera>(FindObjectsInactive.Include))
            {
                Undo.RecordObject(cam, "Cámara");
                cam.useLimits = false;
            }

            SceneView view = SceneView.lastActiveSceneView;
            if (view != null) view.Frame(new Bounds(new Vector3(13f, 73f, 0f), new Vector3(56f, 80f, 1f)), false);
            EditorSceneManager.MarkSceneDirty(floor.gameObject.scene);
            Debug.Log("Repercusión: mapa de la demo listo (3 salas + corredores).");
        }

        //--saves the pieces at y = -500 the first time
        private static bool EnsurePalette(Tilemap floor, Tilemap art, Tilemap col)
        {
            if (art.GetTile(new Vector3Int(0, PALETTE_Y, 0)) != null && floor.GetTile(new Vector3Int(37, PALETTE_Y, 0)) != null) return true;

            int row = -1, leftX = -13, xDer = 14;
            if (art.GetTile(new Vector3Int(0, S3_WALL, 0)) != null && art.GetTile(new Vector3Int(0, S3_WALL + 2, 0)) != null) row = S3_WALL;
            else if (art.GetTile(new Vector3Int(0, 70, 0)) != null && art.GetTile(new Vector3Int(0, 72, 0)) != null) { row = 70; xDer = 21; }
            if (row < 0) return false;

            for (int i = 0; i < PALETTE_N; i++)
                for (int r = 0; r < 3; r++)
                {
                    TileBase t = art.GetTile(new Vector3Int(-12 + i, row + r, 0));
                    if (t == null) t = art.GetTile(new Vector3Int(-12 + ((i + 5) % PALETTE_N), row + r, 0));
                    art.SetTile(new Vector3Int(i, PALETTE_Y + r, 0), t);
                }
            for (int r = 0; r < 3; r++)
            {
                art.SetTile(new Vector3Int(30, PALETTE_Y + r, 0), art.GetTile(new Vector3Int(leftX, row + r, 0)));
                art.SetTile(new Vector3Int(31, PALETTE_Y + r, 0), art.GetTile(new Vector3Int(xDer, row + r, 0)));
            }
            art.SetTile(new Vector3Int(32, PALETTE_Y, 0), art.GetTile(new Vector3Int(0, 35, 0)));
            art.SetTile(new Vector3Int(33, PALETTE_Y, 0), art.GetTile(new Vector3Int(-13, 35, 0)));
            art.SetTile(new Vector3Int(34, PALETTE_Y, 0), art.GetTile(new Vector3Int(21, 35, 0)));
            art.SetTile(new Vector3Int(35, PALETTE_Y, 0), art.GetTile(new Vector3Int(-13, 45, 0)));
            art.SetTile(new Vector3Int(36, PALETTE_Y, 0), art.GetTile(new Vector3Int(21, 45, 0)));
            floor.SetTile(new Vector3Int(37, PALETTE_Y, 0), floor.GetTile(new Vector3Int(0, 40, 0)));
            col.SetTile(new Vector3Int(38, PALETTE_Y, 0), col.GetTile(new Vector3Int(-13, 40, 0)));
            return art.GetTile(new Vector3Int(0, PALETTE_Y, 0)) != null && floor.GetTile(new Vector3Int(37, PALETTE_Y, 0)) != null;
        }

        private static bool InsideMap(Vector2 p)
        {
            foreach (RectInt r in FLOORS)
                if (p.x >= r.xMin - 1f && p.x <= r.xMax + 1f && p.y >= r.yMin - 1f && p.y <= r.yMax + 1f) return true;
            return false;
        }

        private static bool Stays(GameObject root)
        {
            return root.GetComponentInChildren<Camera>(true) != null || root.GetComponentInChildren<Canvas>(true) != null
                || root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true) != null
                || root.GetComponentInChildren<Repercusion.GameManager>(true) != null
                || root.GetComponentInChildren<Repercusion.EcoLight>(true) != null
                || root.GetComponentInChildren<Grid>(true) != null
                || root.GetComponentInChildren<Repercusion.TorchOrderRoom>(true) != null
                || root.GetComponentInChildren<InsecurityRoom>(true) != null
                || root.GetComponentInChildren<FailureRoom>(true) != null;
        }

        private static void ClearOutside()
        {
            var scene = EditorSceneManager.GetActiveScene();
            int cleared = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root == null || Stays(root)) continue;
                List<Transform> units = new List<Transform>();
                if (root.transform.childCount == 0 || root.GetComponent<Renderer>() != null || root.GetComponent<Collider2D>() != null)
                    units.Add(root.transform);
                else
                    foreach (Transform h in root.transform) units.Add(h);

                foreach (Transform u in units)
                {
                    if (u == null) continue;
                    bool hasSomething = false, somethingInside = false;
                    foreach (Renderer r in u.GetComponentsInChildren<Renderer>(true)) { hasSomething = true; if (InsideMap(r.transform.position)) somethingInside = true; }
                    foreach (Collider2D c in u.GetComponentsInChildren<Collider2D>(true)) { hasSomething = true; if (InsideMap(c.transform.position)) somethingInside = true; }
                    if (!hasSomething || somethingInside) continue;
                    Undo.DestroyObjectImmediate(u.gameObject);
                    cleared++;
                }
            }
            //--second pass
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root == null || Stays(root)) continue;
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.gameObject == root || InsideMap(r.transform.position)) continue;
                    bool childInside = false;
                    foreach (Renderer h in r.GetComponentsInChildren<Renderer>(true)) if (InsideMap(h.transform.position)) childInside = true;
                    if (childInside) continue;
                    Undo.DestroyObjectImmediate(r.gameObject);
                    cleared++;
                }
            }            Debug.Log("Repercusión: " + cleared + " objetos fuera de las salas borrados.");
        }
    }
}
