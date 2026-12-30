using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Repercusion
{
    //--walkable floor grid so echoes follow the corridors instead of crossing walls
    public static class EchoNavGrid
    {
        private static Tilemap floor, walls, art;
        private static Scene scene;
        private static readonly Vector2Int[] neighbors =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1),
        };

        private static bool Done()
        {
            Scene current = SceneManager.GetActiveScene();
            if (scene == current && floor != null) return true;
            scene = current; floor = null; walls = null; art = null;
            foreach (Tilemap t in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            {
                if (t.name == "Tilemap") floor = t;
                else if (t.name == "Walls_Collision" || t.name == "Paredes_Colision") walls = t;
                else if (t.name == "Walls_Art" || t.name == "Paredes_Arte") art = t;
            }
            return floor != null;
        }

        public static Vector2Int Cell(Vector2 p) { Vector3Int c = floor.WorldToCell(p); return new Vector2Int(c.x, c.y); }
        public static Vector2 Center(Vector2Int c) => floor.GetCellCenterWorld(new Vector3Int(c.x, c.y, 0));

        public static bool Free(Vector2Int c)
        {
            Vector3Int v = new Vector3Int(c.x, c.y, 0);
            if (floor.GetTile(v) == null) return false;
            if (walls != null && walls.GetTile(v) != null) return false;
            //--floor hidden under a drawn wall doesn't count
            return art == null || art.GetTile(v) == null;
        }

        public static bool Free(Vector2 p) => !Done() || Free(Cell(p));

        //--closest walkable point (spiral search); false if there's no map
        public static bool NearestFloor(Vector2 p, out Vector2 point, int radio = 6)
        {
            point = p;
            if (!Done()) return false;
            Vector2Int c = Cell(p);
            if (Free(c)) return true;
            for (int r = 1; r <= radio; r++)
            {
                float best = float.MaxValue; bool any = false;
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                    {
                        if (Mathf.Abs(dx) != r && Mathf.Abs(dy) != r) continue;
                        Vector2Int n = new Vector2Int(c.x + dx, c.y + dy);
                        if (!Free(n)) continue;
                        Vector2 w = Center(n);
                        float d = Vector2.Distance(w, p);
                        if (d < best) { best = d; point = w; any = true; }
                    }
                if (any) return true;
            }
            return false;
        }

        //--next point to walk to, going around walls. false = no map or no path (go straight)
        public static bool NextStep(Vector2 since, Vector2 until, out Vector2 step)
        {
            step = until;
            if (!Done()) return false;
            if (!Free(Cell(until)) && NearestFloor(until, out Vector2 near)) until = near;
            //--off the floor: first go back to the closest floor
            if (!Free(Cell(since))) { if (NearestFloor(since, out Vector2 lap)) { step = lap; return true; } return false; }
            Vector2Int a = Cell(since), b = Cell(until);
            if (a == b) return true;
            if (!Free(b)) return false;

            //--breadth first search, starting at the target, so it ends right next to the echo
            Dictionary<Vector2Int, Vector2Int> toward = new Dictionary<Vector2Int, Vector2Int>();
            Queue<Vector2Int> tail = new Queue<Vector2Int>();
            tail.Enqueue(b);
            toward[b] = b;
            int limit = 4000;
            while (tail.Count > 0 && limit-- > 0)
            {
                Vector2Int c = tail.Dequeue();
                if (c == a) break;
                foreach (Vector2Int d in neighbors)
                {
                    Vector2Int n = c + d;
                    if (toward.ContainsKey(n)) continue;
                    bool isEcho = n == a;
                    if (!isEcho && !Free(n)) continue;
                    //--no cutting wall corners on diagonals
                    if (d.x != 0 && d.y != 0 && (!Free(new Vector2Int(c.x + d.x, c.y)) || !Free(new Vector2Int(c.x, c.y + d.y)))) continue;
                    toward[n] = c;
                    tail.Enqueue(n);
                }
            }
            if (!toward.ContainsKey(a)) return false;
            Vector2Int next = toward[a];
            step = next == b ? until : Center(next);
            return true;
        }
    }
}
