using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Repercusion.Tools
{
    //--compact room 2
    public static partial class RepercusionTools
    {
        private const int S_LEFT = -13, S_RIGHT = 14;   //--side wall columns
        private const int S2_FLOOR0 = 48, S2_WALL = 61;   //--room 2
        private const int S3_FLOOR0 = 64, S3_WALL = 81;   //--room 3
        private const int S2_GATE_X = 4, S3_GATE_X = -11;   //--first gap tile

        [MenuItem(MENU + "3g. Salas 2 y 3: Inseguridad (compacta) + El fracaso", priority = 25)]
        public static void CreateRooms2And3()
        {
            Prepare(false);
            Order order = CalculateOrder();
            int wallOrder = WallOrder(order);
            Tilemap floor = MapByName("Tilemap"), art = MapByName("Walls_Art"), col = MapByName("Walls_Collision");
            if (floor == null || col == null || art == null) { Debug.LogWarning("Repercusión: no encontré los tilemaps (Tilemap / Walls_Art / Walls_Collision)."); return; }

            //----- tile samples
            TileBase tFloor = floor.GetTile(new Vector3Int(0, 40, 0));
            TileBase tStone = col.GetTile(new Vector3Int(-13, 40, 0));
            TileBase leftSide = art.GetTile(new Vector3Int(-13, 45, 0));
            TileBase rightSide = art.GetTile(new Vector3Int(21, 45, 0));
            //--top tall wall
            int sampleRow = -1, rightSample = 21;
            if (art.GetTile(new Vector3Int(0, 70, 0)) != null && art.GetTile(new Vector3Int(0, 72, 0)) != null) sampleRow = 70;
            else if (art.GetTile(new Vector3Int(0, S3_WALL, 0)) != null && art.GetTile(new Vector3Int(0, S3_WALL + 2, 0)) != null) { sampleRow = S3_WALL; rightSample = S_RIGHT; }
            if (sampleRow < 0 || tFloor == null || tStone == null) { Debug.LogWarning("Repercusión: no encontré las piezas de pared para copiar."); return; }
            TileBase[,] wall = new TileBase[S_RIGHT - S_LEFT + 1, 3];
            for (int x = S_LEFT; x <= S_RIGHT; x++)
            {
                int source = x == S_RIGHT ? rightSample : x;
                for (int r = 0; r < 3; r++) wall[x - S_LEFT, r] = art.GetTile(new Vector3Int(source, sampleRow + r, 0));
            }
            //--if the sample has a gate gap, fill it
            for (int x = S_LEFT + 1; x < S_RIGHT; x++)
                for (int r = 0; r < 3; r++)
                    if (wall[x - S_LEFT, r] == null) wall[x - S_LEFT, r] = wall[Mathf.Min(x + 4, S_RIGHT - 1) - S_LEFT, r];

            Tilemap[] maps = { floor, art, col };
            foreach (Tilemap tm in maps) Undo.RecordObject(tm, "Salas 2 y 3");

            //----- clear old stuff above the room 1 wall
            for (int x = S_LEFT; x <= 22; x++)
                for (int y = S2_FLOOR0; y <= 90; y++)
                    foreach (Tilemap tm in maps) tm.SetTile(new Vector3Int(x, y, 0), null);

            //----- floors and side walls ---
            System.Action<int, int> Quarter = (y0, y1) =>
            {
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = S_LEFT + 1; x < S_RIGHT; x++) floor.SetTile(new Vector3Int(x, y, 0), tFloor);
                    col.SetTile(new Vector3Int(S_LEFT, y, 0), tStone); art.SetTile(new Vector3Int(S_LEFT, y, 0), leftSide);
                    col.SetTile(new Vector3Int(S_RIGHT, y, 0), tStone); art.SetTile(new Vector3Int(S_RIGHT, y, 0), rightSide);
                }
            };
            Quarter(S2_FLOOR0, S2_WALL - 1);
            Quarter(S3_FLOOR0, S3_WALL - 1);
            //--room 2 tall wall rows also get
            for (int y = S2_WALL + 1; y <= S2_WALL + 2; y++)
            {
                col.SetTile(new Vector3Int(S_LEFT, y, 0), tStone); col.SetTile(new Vector3Int(S_RIGHT, y, 0), tStone);
            }

            //----- tall walls with the gate gap ---
            System.Action<int, int> TallWallTile = (wallY, gapX) =>
            {
                for (int x = S_LEFT; x <= S_RIGHT; x++)
                {
                    bool gap = x >= gapX && x <= gapX + 2;
                    col.SetTile(new Vector3Int(x, wallY, 0), gap ? null : tStone);
                    for (int r = 0; r < 3; r++)
                    {
                        art.SetTile(new Vector3Int(x, wallY + r, 0), gap ? null : wall[x - S_LEFT, r]);
                        if (gap) floor.SetTile(new Vector3Int(x, wallY + r, 0), tFloor);
                    }
                }
            };
            TallWallTile(S2_WALL, S2_GATE_X);
            TallWallTile(S3_WALL, S3_GATE_X);

            foreach (Tilemap tm in maps) EditorUtility.SetDirty(tm);

            //--old decor left outside the new rooms
            foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                if (r == null) continue;
                Vector3 p = r.transform.position;
                if (p.x <= S_RIGHT + 0.6f || p.x > 23f || p.y < S2_FLOOR0 || p.y > 90f) continue;
                Transform t = r.transform;
                while (t.parent != null && t.parent.GetComponent<SpriteRenderer>() != null) t = t.parent;
                if (t.GetComponentInParent<InsecurityRoom>() != null || t.GetComponentInParent<FailureRoom>() != null) continue;
                Undo.DestroyObjectImmediate(t.gameObject);
            }

            //----- objects ---
            Sprite[] eF = Frames("sombra", "frente"), eB = Frames("sombra", "espalda"), eR = Frames("sombra", "derecha"), eL = Frames("sombra", "izquierda");
            TorchOrderRoom room1 = Object.FindAnyObjectByType<TorchOrderRoom>();
            Door room1Gate = room1 != null ? room1.gate : null;

            InsecurityRoom s2 = BuildRoom2(Vector2.zero, order, wallOrder, room1Gate, eF, eB, eR, eL);
            BuildRoom3(Vector2.zero, order, wallOrder, s2 != null ? s2.exitGate : null, eF, eB, eR, eL);

            SceneView view = SceneView.lastActiveSceneView;
            if (view != null) view.Frame(new Bounds(new Vector3(0.5f, 65f, 0f), new Vector3(34f, 40f, 1f)), false);
            EditorSceneManager.MarkSceneDirty(floor.gameObject.scene);
            Debug.Log("Repercusión: Sala 2 compacta y Sala 3 (El fracaso) creadas.");
        }

        private static InsecurityRoom BuildRoom2(Vector2 d, Order order, int wallOrder, Door room1Gate,
                                                      Sprite[] eF, Sprite[] eB, Sprite[] eR, Sprite[] eL)
        {
            GameObject old = Find("Room2_Insecurity");
            if (old != null) Undo.DestroyObjectImmediate(old);
            Vector3 center = new Vector3(0.5f + d.x, 54.5f + d.y, 0f);
            GameObject root = new GameObject("Room2_Insecurity");
            Undo.RegisterCreatedObjectUndo(root, "Crear Sala 2");
            root.transform.position = center;
            System.Func<float, float, Vector2> L = (x, y) => new Vector2(x + d.x - center.x, y + d.y - center.y);

            BoxCollider2D zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(S_RIGHT - S_LEFT - 1, S2_WALL - S2_FLOOR0);
            zone.offset = L((S_LEFT + 1 + S_RIGHT) * 0.5f, (S2_FLOOR0 + S2_WALL) * 0.5f);

            RoomSanity sanity = root.AddComponent<RoomSanity>();
            sanity.shadowDrains = true;
            sanity.lossInShadow = 0.9f;
            sanity.lossInLight = 0f;
            sanity.spawnEchoes = false;
            sanity.roomInstruction = "-";
            sanity.echoFront = eF; sanity.echoBack = eB; sanity.echoRight = eR; sanity.echoLeft = eL;

            InsecurityRoom room = root.AddComponent<InsecurityRoom>();
            room.entryPoint = Child(root, "EntryPoint", L(-5.5f, 49.4f)).transform;
            room.entranceGate = room1Gate;
            room.exitGate = CreateGate(root, "ExitGate", L(S2_GATE_X + 1.5f, S2_WALL + 1.5f), order, wallOrder);

            //--spotlights: four fixed and two moving
            GameObject lights = Child(root, "Spotlights", Vector2.zero);
            Vector2[] spots = { new Vector2(-8.5f, 57.5f), new Vector2(0.5f, 52.5f), new Vector2(9f, 58.5f), new Vector2(11f, 50.5f) };
            foreach (Vector2 f in spots) Spotlight(lights, f, L, 2.1f, false);
            SpotlightPool m1 = Spotlight(lights, new Vector2(-10.5f, 55f), L, 1.8f, true);
            m1.slide = new Vector2(22f, 0f); m1.secondsPerTrip = 5f;
            SpotlightPool m2 = Spotlight(lights, new Vector2(4f, 49.5f), L, 1.7f, true);
            m2.slide = new Vector2(0f, 10f); m2.secondsPerTrip = 4f;

            string[] quotes =
            {
                "Siempre sentí que me miraban… esperando que fallara.",
                "Cada risa en la sala parecía ser sobre mí.",
                "Aprendí a hacerme pequeña para que nadie notara mis errores.",
            };
            Vector2[] places = { spots[0], spots[2], spots[3] };
            for (int i = 0; i < 3; i++)
            {
                GameObject r = Child(root, "Memory_" + (i + 1), L(places[i].x, places[i].y));
                SpriteRenderer sr = r.AddComponent<SpriteRenderer>();
                sr.sprite = Art(Root() + "/Mundo/Sala1/s1_antorcha.png", 80f);
                r.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
                sr.sortingLayerID = order.layer; sr.sortingOrder = order.objects + 3;
                GameObject flame = Prop(r, "Flame", "s1_llama", new Vector2(0f, 0.75f), 80f, order, order.objects + 4);
                flame.GetComponent<SpriteRenderer>().color = new Color(0.6f, 0.8f, 1f);
                Light2D lr = r.AddComponent<Light2D>();
                lr.lightType = Light2D.LightType.Point; lr.color = new Color(0.55f, 0.72f, 1f); lr.intensity = 1.3f;
                lr.pointLightInnerRadius = 0.3f; lr.pointLightOuterRadius = 2.4f;
                MemoryPickup rec = r.AddComponent<MemoryPickup>();
                rec.quote = quotes[i];
                rec.room = room;
            }

            //--watchers: two patrol from the start, two "sleep" until
            Vector2[][] patrols =
            {
                new[] { new Vector2(-11f, 50f), new Vector2(-11f, 59.5f), new Vector2(-2f, 59.5f), new Vector2(-2f, 50f) },
                new[] { new Vector2(2f, 59.5f), new Vector2(12.5f, 59.5f), new Vector2(12.5f, 51f), new Vector2(2f, 51f) },
                new[] { new Vector2(-7f, 54.5f), new Vector2(7f, 54.5f) },
                new[] { new Vector2(7.5f, 49.5f), new Vector2(7.5f, 59.5f), new Vector2(-4f, 59.5f) },
            };
            WatcherEcho[] watchers = new WatcherEcho[patrols.Length];
            for (int i = 0; i < patrols.Length; i++)
            {
                GameObject v = Child(root, "Watcher_" + (i + 1), L(patrols[i][0].x, patrols[i][0].y));
                WatcherEcho ev = v.AddComponent<WatcherEcho>();
                ev.patrol = patrols[i];
                ev.room = room;
                ev.patrolSpeed = i < 2 ? 2.2f : 2.6f;
                ev.chaseSpeed = 3.5f;
                ev.Prepare(eF, eB, eR, eL, order.layer, order.objects);
                if (i >= 2) v.SetActive(false);
                watchers[i] = ev;
            }
            room.watchers = watchers;

            //--crowd: silhouettes on the top wall watching her
            float[] xs = { -10.5f, -6f, -1.5f, 8.5f, 12.5f };
            CrowdSilhouette[] crowd = new CrowdSilhouette[xs.Length];
            GameObject crowdGroup = Child(root, "Audience", Vector2.zero);
            for (int i = 0; i < xs.Length; i++)
            {
                GameObject s = Child(crowdGroup, "Silhouette_" + (i + 1), L(xs[i], S2_WALL - 0.2f));
                SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
                sr.sprite = eF != null && eF.Length > 0 ? eF[0] : null;
                sr.color = new Color(0.55f, 0.55f, 0.68f, 0.5f);
                sr.sortingLayerID = order.layer; sr.sortingOrder = order.objects - 1;
                CrowdSilhouette sp = s.AddComponent<CrowdSilhouette>();
                sp.front = sr.sprite;
                sp.left = eL != null && eL.Length > 0 ? eL[0] : sr.sprite;
                sp.right = eR != null && eR.Length > 0 ? eR[0] : sr.sprite;
                sp.distance = 8f;
                crowd[i] = sp;
            }
            room.crowd = crowd;
            return room;
        }

        private static FailureRoom BuildRoom3(Vector2 d, Order order, int wallOrder, Door entranceGate,
                                           Sprite[] eF, Sprite[] eB, Sprite[] eR, Sprite[] eL)
        {
            GameObject old = Find("Room3_Failure");
            if (old != null) Undo.DestroyObjectImmediate(old);
            Vector3 center = new Vector3(0.5f + d.x, 72.5f + d.y, 0f);
            GameObject root = new GameObject("Room3_Failure");
            Undo.RegisterCreatedObjectUndo(root, "Crear Sala 3");
            root.transform.position = center;
            System.Func<float, float, Vector2> L = (x, y) => new Vector2(x + d.x - center.x, y + d.y - center.y);

            BoxCollider2D zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(S_RIGHT - S_LEFT - 1, S3_WALL - S3_FLOOR0);
            zone.offset = L((S_LEFT + 1 + S_RIGHT) * 0.5f, (S3_FLOOR0 + S3_WALL) * 0.5f);

            RoomSanity sanity = root.AddComponent<RoomSanity>();
            sanity.lossPerSecond = 0.3f;
            sanity.spawnEchoes = false;
            sanity.roomInstruction = "-";
            sanity.echoFront = eF; sanity.echoBack = eB; sanity.echoRight = eR; sanity.echoLeft = eL;

            FailureRoom room = root.AddComponent<FailureRoom>();
            room.echoFront = eF; room.echoBack = eB; room.echoRight = eR; room.echoLeft = eL;
            room.entryPoint = Child(root, "EntryPoint", L(S2_GATE_X + 1.5f, S3_FLOOR0 + 1.2f)).transform;
            room.entranceGate = entranceGate;
            room.exitGate = CreateGate(root, "ExitGate", L(S3_GATE_X + 1.5f, S3_WALL + 1.5f), order, wallOrder);
            room.exit = Child(root, "ExitPoint", L(S3_GATE_X + 1.5f, S3_WALL - 0.6f)).transform;

            //--key: on a pedestal, a few steps from the entrance
            GameObject key = Child(root, "FailureKey", L(S2_GATE_X + 1.5f, S3_FLOOR0 + 5f));
            Drawing(key, "mundo_llave", order, order.objects + 2);
            key.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            Light2D ll = key.AddComponent<Light2D>();
            ll.lightType = Light2D.LightType.Point; ll.color = new Color(1f, 0.85f, 0.45f); ll.intensity = 1.4f;
            ll.pointLightInnerRadius = 0.3f; ll.pointLightOuterRadius = 3f;
            room.key = key.transform;

            //--warm torches
            Vector2[] torches =
            {
                new Vector2(-11.5f, 79f), new Vector2(12.5f, 79f), new Vector2(-11.5f, 72f),
                new Vector2(12.5f, 72f), new Vector2(-11.5f, 66f), new Vector2(12.5f, 66f),
            };
            System.Collections.Generic.List<Light2D> lights = new System.Collections.Generic.List<Light2D>();
            GameObject lightsGroup = Child(root, "Torches", Vector2.zero);
            for (int i = 0; i < torches.Length; i++)
            {
                GameObject a = Prop(lightsGroup, "Torch_" + (i + 1), "s1_antorcha", L(torches[i].x, torches[i].y), 80f, order, order.objects + 1);
                Prop(a, "Flame", "s1_llama", new Vector2(0f, 0.75f), 80f, order, order.objects + 2);
                GameObject lg = AddLight(a, "Light", new Vector2(0f, 0.8f), new Color(1f, 0.75f, 0.45f), 1.1f, 4.5f);
                lights.Add(lg.GetComponent<Light2D>());
            }
            lights.Add(ll);
            room.roomLights = lights.ToArray();
            return room;
        }

        [MenuItem(MENU + "Probar desde la Sala 4", priority = 26)]
        public static void TestRoom4()
        {
            EditorPrefs.SetInt("Repercusion_ProbarSala", 4);
            EditorApplication.isPlaying = true;
        }

        [MenuItem(MENU + "Probar desde la Sala 3", priority = 26)]
        public static void TestRoom3()
        {
            EditorPrefs.SetInt("Repercusion_ProbarSala", 3);
            EditorApplication.isPlaying = true;
        }

    }
}
