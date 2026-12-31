using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Repercusion.Tools
{
    //--room 4: longer corridor and a real zigzag (furniture barricades that alternate bottom / top)
    //--runs once: if the room was already stretched it does nothing
    public static class RoomFourLayout
    {
        private const string SCENE = "Assets/Repercusion/Scenes/Demo.unity";
        private const int EXTRA = 14;          //--metres added to the corridor
        private const float SPLIT_X = 33f;     //--everything right of this line moves to the right
        private const float BARRIER_WIDTH = 2.2f;

        [MenuItem("Repercusión/15. Alargar sala 4 (zigzag) + antorcha sala 2", priority = 34)]
        public static void Apply()
        {
            if (!Application.isBatchMode) EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(SCENE);
            //--room 2 gets its torch too (only once)
            AddRoomTwoTorch();
            GameObject room = GameObject.Find("Room4_Chase");
            if (room == null) { Debug.LogError("Repercusión: no encontré Room4_Chase"); return; }
            if (room.transform.Find("Barricades") != null)
            {
                Debug.Log("Repercusión: la sala 4 ya estaba alargada");
                EditorSceneManager.SaveScene(room.scene);
                return;
            }

            BoxCollider2D area = room.GetComponent<BoxCollider2D>();
            Bounds b = area.bounds;
            int yMin = Mathf.FloorToInt(b.min.y) - 4, yMax = Mathf.CeilToInt(b.max.y) + 4;

            //--1) tiles: the end of the corridor moves right and the gap is filled copying the middle of the room
            foreach (Tilemap map in Object.FindObjectsByType<Tilemap>())
            {
                map.CompressBounds();
                int xMax = map.cellBounds.xMax;
                int split = map.WorldToCell(new Vector3(SPLIT_X, b.center.y, 0f)).x;
                for (int x = xMax; x >= split; x--)
                    for (int y = yMin; y <= yMax; y++)
                    {
                        Vector3Int from = new Vector3Int(x, y, 0);
                        map.SetTile(from + new Vector3Int(EXTRA, 0, 0), map.GetTile(from));
                        map.SetTransformMatrix(from + new Vector3Int(EXTRA, 0, 0), map.GetTransformMatrix(from));
                        map.SetTile(from, null);
                    }
                //--the copied columns repeat a 12-tile stretch of the corridor (two torches wide)
                for (int x = split; x < split + EXTRA; x++)
                    for (int y = yMin; y <= yMax; y++)
                    {
                        Vector3Int source = new Vector3Int(split - 12 + ((x - split) % 12), y, 0);
                        Vector3Int to = new Vector3Int(x, y, 0);
                        map.SetTile(to, map.GetTile(source));
                        map.SetTransformMatrix(to, map.GetTransformMatrix(source));
                    }
                EditorUtility.SetDirty(map);
            }

            //--2) objects at the end of the room (door, goal, lights, decor) move with it
            foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
            {
                if (t == room.transform || t.parent == null) continue;
                //--only direct pieces: children move with their parent
                if (t.parent != room.transform && t.parent.parent != room.transform) continue;
                if (t.parent != room.transform && t.parent.position.x >= SPLIT_X) continue;
                if (t.position.x < SPLIT_X) continue;
                t.position += new Vector3(EXTRA, 0f, 0f);
            }

            //--3) the room trigger grows to the right
            area.size += new Vector2(EXTRA, 0f);
            area.offset += new Vector2(EXTRA / 2f, 0f);

            //--4) two more torches, same spacing (every 6 m)
            ChaseRoom chase = room.GetComponent<ChaseRoom>();
            Transform lastTorch = room.transform.Find("Torches/Torch_6");
            List<Light2D> lights = new List<Light2D>(chase.lights);
            if (lastTorch != null)
                for (int i = 1; i <= 2; i++)
                {
                    GameObject copy = Object.Instantiate(lastTorch.gameObject, lastTorch.parent);
                    copy.name = "Torch_" + (6 + i);
                    copy.transform.position = lastTorch.position + new Vector3(6f * i, 0f, 0f);
                    Light2D l = copy.GetComponentInChildren<Light2D>(true);
                    if (l != null) lights.Add(l);
                }
            chase.lights = lights.ToArray();

            //--5) zigzag: a furniture barricade on every obstacle, alternating bottom and top, plus two new ones
            //--the shadow is a bit slower because the path is now longer
            chase.startSpeed = 1.8f;
            chase.finalSpeed = 2.6f;
            EditorUtility.SetDirty(chase);
            BuildBarricades(room.transform, b);

            //--6) camera limits (if used) reach the new end
            TopDownCamera cam = Object.FindAnyObjectByType<TopDownCamera>();
            if (cam != null && cam.useLimits) { cam.maxLimit.x += EXTRA; EditorUtility.SetDirty(cam); }

            EditorSceneManager.MarkSceneDirty(room.scene);
            EditorSceneManager.SaveScene(room.scene);
            Debug.Log("Repercusión: sala 4 alargada " + EXTRA + " m con barricadas en zigzag");
        }

        //--one torch in room 2 (copy of a room 3 torch) against the top wall, between the watchers
        private static void AddRoomTwoTorch()
        {
            GameObject room2 = GameObject.Find("Room2_Insecurity");
            GameObject model = GameObject.Find("Room3_Failure/Torches/Torch_1");
            if (room2 == null || model == null || room2.transform.Find("Torch_1") != null) return;
            Bounds b = room2.GetComponent<BoxCollider2D>().bounds;
            GameObject torch = Object.Instantiate(model, room2.transform);
            torch.name = "Torch_1";
            torch.transform.position = new Vector3(17f, b.max.y - 0.6f, model.transform.position.z);
            EditorSceneManager.MarkSceneDirty(room2.scene);
            Debug.Log("Repercusión: antorcha agregada en la sala 2");
        }

        //--each barricade = furniture pieces stacked from one wall, one tall collider; the gap stays on the other side
        private static void BuildBarricades(Transform room, Bounds b)
        {
            Transform obstacles = room.Find("Obstacles");
            List<Transform> furniture = new List<Transform>();
            if (obstacles != null) foreach (Transform f in obstacles) furniture.Add(f);
            if (furniture.Count == 0) return;

            GameObject root = new GameObject("Barricades");
            root.transform.SetParent(room, true);

            float floorMin = b.min.y + 0.1f, floorMax = b.max.y - 0.2f;
            float[] xs = { 4.25f, 10.25f, 16.25f, 22.25f, 28.25f, 34.25f, 40.25f };
            for (int i = 0; i < xs.Length; i++)
            {
                bool fromBottom = i % 2 == 0;
                //--covers about two thirds of the corridor, leaving a passage of ~2.4 m on the other side
                float low = fromBottom ? floorMin : floorMax - 4.6f;
                float high = fromBottom ? floorMin + 4.6f : floorMax;

                GameObject barricade = new GameObject("Barricade_" + (i + 1));
                barricade.transform.SetParent(root.transform, true);
                barricade.transform.position = new Vector3(xs[i], (low + high) / 2f, 0f);
                BoxCollider2D box = barricade.AddComponent<BoxCollider2D>();
                box.size = new Vector2(BARRIER_WIDTH, high - low);

                //--furniture pieces every 1.15 m (copies of the room's furniture, without their own colliders)
                int piece = 0;
                for (float y = low + 0.35f; y < high - 0.2f; y += 1.15f, piece++)
                {
                    Transform model = furniture[(i + piece) % furniture.Count];
                    GameObject copy = Object.Instantiate(model.gameObject, barricade.transform);
                    copy.name = model.name + "_" + piece;
                    copy.transform.position = new Vector3(xs[i], y - 0.2f, model.position.z);
                    foreach (Collider2D c in copy.GetComponentsInChildren<Collider2D>(true)) Object.DestroyImmediate(c);
                }
            }
            //--the old loose furniture is now part of the barricades
            obstacles.gameObject.SetActive(false);
        }

        //--pictures of rooms 3 and 4 in Playtest/ to check the layout without opening the editor
        [MenuItem("Repercusión/16. Fotos de las salas 3 y 4", priority = 35)]
        public static void Snapshot()
        {
            EditorSceneManager.OpenScene(SCENE);
            GameObject light = new GameObject("TempLight");
            Light2D global = light.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.intensity = 1f;
            Shot("Room3_Failure", "sala3.png");
            Shot("Room4_Chase", "sala4.png");
            Object.DestroyImmediate(light);
        }

        private static void Shot(string roomName, string file)
        {
            GameObject room = GameObject.Find(roomName);
            if (room == null) return;
            Bounds b = room.GetComponent<BoxCollider2D>().bounds;
            GameObject go = new GameObject("TempCamera");
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            float aspect = (b.size.x + 4f) / (b.size.y + 6f);
            int w = 2400, h = Mathf.Clamp(Mathf.RoundToInt(w / aspect), 200, 2400);
            cam.orthographicSize = (b.size.y + 6f) / 2f;
            cam.aspect = (float)w / h;
            if (cam.orthographicSize * cam.aspect * 2f < b.size.x + 4f) cam.orthographicSize = (b.size.x + 4f) / cam.aspect / 2f;
            go.transform.position = new Vector3(b.center.x, b.center.y, -10f);
            RenderTexture rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            string folder = Path.Combine(Application.dataPath, "..", "Playtest");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, file), tex.EncodeToPNG());
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(rt);
        }
    }
}
