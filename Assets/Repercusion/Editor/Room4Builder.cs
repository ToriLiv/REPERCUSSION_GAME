using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Repercusion.Tools
{
    //--adds ONLY room 4
    public static partial class RepercusionTools
    {
        [MenuItem(MENU + "3i. Sala 4 final (solo agregar)", priority = 25)]
        public static void AddRoom4()
        {
            FailureRoom s3 = Object.FindAnyObjectByType<FailureRoom>(FindObjectsInactive.Include);
            if (s3 == null || s3.exitGate == null) { Debug.LogWarning("Repercusión: no encontré la Sala 3 con su reja de salida."); return; }
            Tilemap floor = MapByName("Tilemap"), art = MapByName("Walls_Art"), col = MapByName("Walls_Collision");
            if (floor == null || col == null || art == null) { Debug.LogWarning("Repercusión: faltan los tilemaps."); return; }
            if (!EnsurePalette(floor, art, col)) { Debug.LogWarning("Repercusión: no encontré piezas de pared para copiar."); return; }

            //--original layout made with the gate
            Vector3 g = s3.exitGate.transform.position;
            Vector2Int d = new Vector2Int(Mathf.RoundToInt(g.x - (-1.5f)), Mathf.RoundToInt(g.y - 98.5f));

            RectInt[] newOnes = { R(-3 + d.x, -1 + d.x, 97 + d.y, 101 + d.y), R(-6 + d.x, 38 + d.x, 101 + d.y, 107 + d.y) };
            RectInt gap = R(34 + d.x, 36 + d.x, 108 + d.y, 110 + d.y);

            TileBase[,] top = new TileBase[3, PALETTE_N];
            for (int r = 0; r < 3; r++) for (int i = 0; i < PALETTE_N; i++) top[r, i] = art.GetTile(new Vector3Int(i, PALETTE_Y + r, 0));
            TileBase[] leftCorner = new TileBase[3], rightCorner = new TileBase[3];
            for (int r = 0; r < 3; r++) { leftCorner[r] = art.GetTile(new Vector3Int(30, PALETTE_Y + r, 0)); rightCorner[r] = art.GetTile(new Vector3Int(31, PALETTE_Y + r, 0)); }
            TileBase down = art.GetTile(new Vector3Int(32, PALETTE_Y, 0)), downLeft = art.GetTile(new Vector3Int(33, PALETTE_Y, 0)), downRight = art.GetTile(new Vector3Int(34, PALETTE_Y, 0));
            TileBase leftSide = art.GetTile(new Vector3Int(35, PALETTE_Y, 0)), rightSide = art.GetTile(new Vector3Int(36, PALETTE_Y, 0));
            TileBase tFloor = floor.GetTile(new Vector3Int(37, PALETTE_Y, 0)), tStone = col.GetTile(new Vector3Int(38, PALETTE_Y, 0));

            Tilemap[] maps = { floor, art, col };
            foreach (Tilemap tm in maps) Undo.RegisterCompleteObjectUndo(tm, "Sala 4");

            HashSet<Vector2Int> F = new HashSet<Vector2Int>();
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (RectInt r in newOnes)
            {
                for (int x = r.xMin; x < r.xMax; x++) for (int y = r.yMin; y < r.yMax; y++) F.Add(new Vector2Int(x, y));
                minX = Mathf.Min(minX, r.xMin); maxX = Mathf.Max(maxX, r.xMax); minY = Mathf.Min(minY, r.yMin); maxY = Mathf.Max(maxY, r.yMax);
            }
            //--existing floor
            System.Func<int, int, bool> P = (x, y) => F.Contains(new Vector2Int(x, y)) || (y < minY + 2 && floor.GetTile(new Vector3Int(x, y, 0)) != null && col.GetTile(new Vector3Int(x, y, 0)) == null);
            System.Func<int, TileBase[]> TopCol = x => { int i = ((x % PALETTE_N) + PALETTE_N) % PALETTE_N; return new[] { top[0, i], top[1, i], top[2, i] }; };

            foreach (Vector2Int c in F)
            {
                Vector3Int v = new Vector3Int(c.x, c.y, 0);
                floor.SetTile(v, tFloor); art.SetTile(v, null); col.SetTile(v, null);
            }
            for (int x = minX - 2; x <= maxX + 2; x++)
                for (int y = minY + 1; y <= maxY + 4; y++)
                {
                    if (P(x, y)) continue;
                    Vector3Int v = new Vector3Int(x, y, 0);
                    bool solid = P(x, y - 1) || P(x, y + 1) || P(x + 1, y) || P(x - 1, y);
                    TileBase t = null;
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
                    if (t != null) art.SetTile(v, t);
                    if (solid) col.SetTile(v, tStone);
                }
            for (int x = gap.xMin; x < gap.xMax; x++)
                for (int y = gap.yMin; y < gap.yMax; y++)
                {
                    Vector3Int v = new Vector3Int(x, y, 0);
                    art.SetTile(v, null); col.SetTile(v, null); floor.SetTile(v, tFloor);
                }
            foreach (Tilemap tm in maps) EditorUtility.SetDirty(tm);

            Order order = CalculateOrder();
            int wallOrder = WallOrder(order);
            Sprite[] eF = Frames("sombra", "frente"), eB = Frames("sombra", "espalda"), eR = Frames("sombra", "derecha"), eL = Frames("sombra", "izquierda");
            ChaseRoom s4 = BuildRoom4(order, wallOrder, s3.exitGate, eF, eB, eR, eL);
            if (s4 != null) s4.transform.position += new Vector3(d.x, d.y, 0f);

            //--light in the small passage between room 3 and 4
            AddLight(s4.gameObject, "PassageLight", (Vector2)(new Vector3(-2f + d.x, 100f + d.y) - s4.transform.position), new Color(0.75f, 0.8f, 1f), 0.7f, 3.5f);

            foreach (TopDownCamera cam in Object.FindObjectsByType<TopDownCamera>(FindObjectsInactive.Include))
            { Undo.RecordObject(cam, "Cámara"); cam.useLimits = false; }

            Selection.activeGameObject = s4.gameObject;
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null) view.Frame(new Bounds(new Vector3(16f + d.x, 102f + d.y, 0f), new Vector3(50f, 20f, 1f)), false);
            EditorSceneManager.MarkSceneDirty(floor.gameObject.scene);
            Debug.Log("Repercusión: Sala 4 agregada (desplazada " + d + ").");
        }
    }
}
