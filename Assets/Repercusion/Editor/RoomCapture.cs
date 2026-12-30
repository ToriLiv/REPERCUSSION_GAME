using System.IO;
using UnityEditor;
using UnityEngine;

namespace Repercusion.Tools
{
    //--renders each room to Capturas/room_N.png so the decor can be checked without playing
    public static class RoomCapture
    {
        [MenuItem("Repercusión/Diagnóstico: capturar salas", priority = 80)]
        public static void CaptureRooms()
        {
            Directory.CreateDirectory("Capturas");
            int i = 0;
            foreach (RoomSanity r in Object.FindObjectsByType<RoomSanity>(FindObjectsInactive.Include))
            {
                BoxCollider2D a = r.GetComponent<BoxCollider2D>();
                if (a == null) continue;
                Bounds b = a.bounds;
                i++;
                Capture(b.center + new Vector3(0f, 1f, 0f), Mathf.Max(b.size.y + 4f, (b.size.x + 4f) * 9f / 16f), "Capturas/room_" + r.name + ".png");
            }
            Debug.Log("Repercusión: " + i + " capturas en la carpeta Capturas.");
        }

        //--one picture per corridor stretch, framed on the corridor props
        [MenuItem("Repercusión/Diagnóstico: capturar pasillos", priority = 80)]
        public static void CaptureCorridors()
        {
            Directory.CreateDirectory("Capturas");
            GameObject root = GameObject.Find("Corridor_Props");
            if (root == null) { Debug.LogWarning("Repercusión: no hay Corridor_Props."); return; }
            //--groups the props by height: each band of 6 units is a stretch
            var bands = new System.Collections.Generic.Dictionary<int, Bounds>();
            var list = new System.Collections.Generic.List<SpriteRenderer>(root.GetComponentsInChildren<SpriteRenderer>());
            //--also the props placed by hand outside the rooms
            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
                if (sr.transform.parent == null && sr.sprite != null && sr.sprite.name.StartsWith("Props_") && !InsideRoom(sr.bounds.center)) list.Add(sr);
            foreach (SpriteRenderer sr in list)
            {
                int k = Mathf.FloorToInt(sr.bounds.center.y / 6f);
                if (bands.TryGetValue(k, out Bounds b)) { b.Encapsulate(sr.bounds); bands[k] = b; } else bands[k] = sr.bounds;
            }
            foreach (var kv in bands)
            {
                Bounds b = kv.Value;
                Capture(b.center, Mathf.Max(b.size.y + 5f, (b.size.x + 4f) * 9f / 16f), "Capturas/corridor_" + kv.Key + ".png");
            }
            Debug.Log("Repercusión: " + bands.Count + " capturas de pasillos.");
        }

        private static bool InsideRoom(Vector3 p)
        {
            foreach (RoomSanity r in Object.FindObjectsByType<RoomSanity>(FindObjectsInactive.Include))
            {
                BoxCollider2D a = r.GetComponent<BoxCollider2D>();
                if (a != null && a.bounds.Contains(new Vector3(p.x, p.y, a.bounds.center.z))) return true;
            }
            return false;
        }

        //--writes Capturas/props_list.txt: corridor props and loose sprites, to see the hand-made changes
        [MenuItem("Repercusión/Diagnóstico: listar props", priority = 81)]
        public static void ListProps()
        {
            Directory.CreateDirectory("Capturas");
            var sb = new System.Text.StringBuilder();
            GameObject corridor = GameObject.Find("Corridor_Props");
            sb.AppendLine("== Corridor_Props: " + (corridor != null ? corridor.transform.childCount.ToString() : "none"));
            if (corridor != null)
                foreach (Transform t in corridor.transform)
                    sb.AppendLine(t.name + " active=" + t.gameObject.activeSelf + " pos=" + t.position + " scale=" + t.localScale);
            sb.AppendLine("== Loose sprites (no parent, or parent without a room)");
            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                if (sr.sprite == null) continue;
                string sn = sr.sprite.name;
                if (!sn.StartsWith("Props_")) continue;
                Transform p = sr.transform.parent;
                if (p != null && (p.name == "Decor_Props" || p.name == "Corridor_Props" || p.GetComponent<SpriteRenderer>() != null || p.name.StartsWith("Seats") || p.name.StartsWith("Furniture"))) continue;
                sb.AppendLine(sr.name + " sprite=" + sn + " parent=" + (p != null ? p.name : "-") + " pos=" + sr.transform.position + " size=" + sr.bounds.size);
            }
            File.WriteAllText("Capturas/props_list.txt", sb.ToString());
            Debug.Log("Repercusión: lista en Capturas/props_list.txt");
        }

        private static void Capture(Vector3 center, float height, string file)
        {
            GameObject go = new GameObject("TempCaptureCam");
            go.hideFlags = HideFlags.HideAndDontSave;
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = height / 2f;
            cam.transform.position = new Vector3(center.x, center.y, -20f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            RenderTexture rt = new RenderTexture(1600, 900, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
