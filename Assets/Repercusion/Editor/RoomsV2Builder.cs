using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Repercusion.Tools
{
    //--rooms 2 and 3 (compact) in map coords
    public static partial class RepercusionTools
    {
        private static InsecurityRoom BuildRoom2V2(Order order, int wallOrder, Door room1Gate,
                                                        Sprite[] eF, Sprite[] eB, Sprite[] eR, Sprite[] eL)
        {
            GameObject old = Find("Room2_Insecurity");
            if (old != null) Undo.DestroyObjectImmediate(old);
            Vector3 center = new Vector3(20f, 63.5f, 0f);
            GameObject root = new GameObject("Room2_Insecurity");
            Undo.RegisterCreatedObjectUndo(root, "Crear Sala 2");
            root.transform.position = center;
            System.Func<float, float, Vector2> L = (x, y) => new Vector2(x - center.x, y - center.y);

            BoxCollider2D zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(20f, 11f);
            zone.offset = Vector2.zero;

            //--under the spotlights the crowd judges you
            RoomSanity sanity = root.AddComponent<RoomSanity>();
            sanity.shadowDrains = true;
            sanity.lossInShadow = 0.15f;
            sanity.lossInLight = 1.2f;
            sanity.spawnEchoes = false;
            sanity.roomInstruction = "-";
            sanity.echoFront = eF; sanity.echoBack = eB; sanity.echoRight = eR; sanity.echoLeft = eL;

            InsecurityRoom room = root.AddComponent<InsecurityRoom>();
            room.entryPoint = Child(root, "EntryPoint", L(17.5f, 59f)).transform;
            room.entranceGate = room1Gate;
            room.exitGate = CreateGate(root, "ExitGate", L(26.5f, 70.5f), order, wallOrder);

            //--three low walls in the center
            GameObject coverage = Child(root, "Cover", Vector2.zero);
            Wall(coverage, "Cover_A", 12f, 15f, 61.5f, order, wallOrder, L);
            Wall(coverage, "Cover_B", 18f, 20.5f, 61.5f, order, wallOrder, L);
            Wall(coverage, "Cover_C", 23.5f, 26f, 61.5f, order, wallOrder, L);

            //--memories under spotlights
            Vector2[] places = { new Vector2(11.2f, 67.6f), new Vector2(28.8f, 59.2f), new Vector2(22f, 60.2f) };
            string[] quotes =
            {
                "Siempre sentí que me miraban… esperando que fallara.",
                "Cada risa en la sala parecía ser sobre mí.",
                "Aprendí a hacerme pequeña para que nadie notara mis errores.",
            };
            GameObject lights = Child(root, "Spotlights", Vector2.zero);
            for (int i = 0; i < 3; i++)
            {
                Spotlight(lights, places[i], L, 1.7f, false);
                GameObject r = Child(root, "Memory_" + (i + 1), L(places[i].x, places[i].y));
                SpriteRenderer sr = r.AddComponent<SpriteRenderer>();
                sr.sprite = Art(Root() + "/Mundo/Sala1/s1_antorcha.png", 80f);
                r.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
                sr.sortingLayerID = order.layer; sr.sortingOrder = order.objects + 3;
                GameObject flame = Prop(r, "Flame", "s1_llama", new Vector2(0f, 0.75f), 80f, order, order.objects + 4);
                flame.GetComponent<SpriteRenderer>().color = new Color(0.6f, 0.8f, 1f);
                Light2D lr = r.AddComponent<Light2D>();
                lr.lightType = Light2D.LightType.Point; lr.color = new Color(0.55f, 0.72f, 1f); lr.intensity = 1.3f;
                lr.pointLightInnerRadius = 0.3f; lr.pointLightOuterRadius = 2.2f;
                MemoryPickup rec = r.AddComponent<MemoryPickup>();
                rec.quote = quotes[i];
                rec.room = room;
            }
            SpotlightPool m = Spotlight(lights, new Vector2(10.8f, 66f), L, 1.6f, true);
            m.slide = new Vector2(0f, -6f); m.secondsPerTrip = 3.5f;

            //--watchers with vision cone
            Vector2[][] patrols =
            {
                new[] { new Vector2(10.8f, 67.3f), new Vector2(28.8f, 67.3f) },   //--top lane
                new[] { new Vector2(28.8f, 59.3f), new Vector2(21.5f, 59.3f) },   //--bottom lane
                new[] { new Vector2(16.5f, 59.5f), new Vector2(16.5f, 67f) },   //--left gap
            };
            WatcherEcho[] watchers = new WatcherEcho[patrols.Length];
            for (int i = 0; i < patrols.Length; i++)
            {
                GameObject v = Child(root, "Watcher_" + (i + 1), L(patrols[i][0].x, patrols[i][0].y));
                WatcherEcho ev = v.AddComponent<WatcherEcho>();
                ev.patrol = patrols[i];
                ev.room = room;
                ev.patrolSpeed = i < 2 ? 1.8f : 2.1f;
                ev.chaseSpeed = 3.3f;
                ev.sightDistance = 5f;
                ev.viewAngle = 60f;
                ev.Prepare(eF, eB, eR, eL, order.layer, order.objects);
                if (i >= 2) v.SetActive(false);
                watchers[i] = ev;
            }
            room.watchers = watchers;

            float[] xs = { 11.5f, 14.5f, 18f, 21.5f, 29.2f };
            CrowdSilhouette[] crowd = new CrowdSilhouette[xs.Length];
            GameObject crowdGroup = Child(root, "Audience", Vector2.zero);
            for (int i = 0; i < xs.Length; i++)
            {
                GameObject s = Child(crowdGroup, "Silhouette_" + (i + 1), L(xs[i], 68.8f));
                SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
                sr.sprite = eF != null && eF.Length > 0 ? eF[0] : null;
                sr.color = new Color(0.55f, 0.55f, 0.68f, 0.5f);
                sr.sortingLayerID = order.layer; sr.sortingOrder = order.objects - 1;
                CrowdSilhouette sp = s.AddComponent<CrowdSilhouette>();
                sp.front = sr.sprite;
                sp.left = eL != null && eL.Length > 0 ? eL[0] : sr.sprite;
                sp.right = eR != null && eR.Length > 0 ? eR[0] : sr.sprite;
                sp.distance = 7f;
                crowd[i] = sp;
            }
            room.crowd = crowd;
            return room;
        }

        private static FailureRoom BuildRoom3V2(Order order, int wallOrder, Door entranceGate,
                                                    Sprite[] eF, Sprite[] eB, Sprite[] eR, Sprite[] eL)
        {
            GameObject old = Find("Room3_Failure");
            if (old != null) Undo.DestroyObjectImmediate(old);
            Vector3 center = new Vector3(5f, 90.5f, 0f);
            GameObject root = new GameObject("Room3_Failure");
            Undo.RegisterCreatedObjectUndo(root, "Crear Sala 3");
            root.transform.position = center;
            System.Func<float, float, Vector2> L = (x, y) => new Vector2(x - center.x, y - center.y);

            BoxCollider2D zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(18f, 13f);
            zone.offset = Vector2.zero;

            RoomSanity sanity = root.AddComponent<RoomSanity>();
            sanity.lossPerSecond = 0.3f;
            sanity.spawnEchoes = false;
            sanity.roomInstruction = "-";
            sanity.echoFront = eF; sanity.echoBack = eB; sanity.echoRight = eR; sanity.echoLeft = eL;

            FailureRoom room = root.AddComponent<FailureRoom>();
            room.echoFront = eF; room.echoBack = eB; room.echoRight = eR; room.echoLeft = eL;
            room.entryPoint = Child(root, "EntryPoint", L(5.5f, 85f)).transform;
            room.entranceGate = entranceGate;
            room.exitGate = CreateGate(root, "ExitGate", L(-1.5f, 98.5f), order, wallOrder);
            room.exit = Child(root, "ExitPoint", L(-1.5f, 96.3f)).transform;
            room.maxEchoes = 3;
            room.endsDemo = false;   //--escape goes on in room 4

            //--fixed rubble
            GameObject ruins = Child(root, "Rubble", Vector2.zero);
            Wall(ruins, "Rubble_A", 6.5f, 12f, 87.5f, order, wallOrder, L);
            Wall(ruins, "Rubble_B", -3.5f, 3f, 91f, order, wallOrder, L);

            GameObject key = Child(root, "FailureKey", L(5.5f, 89f));
            Drawing(key, "mundo_llave", order, order.objects + 2);
            key.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            Light2D ll = key.AddComponent<Light2D>();
            ll.lightType = Light2D.LightType.Point; ll.color = new Color(1f, 0.85f, 0.45f); ll.intensity = 1.4f;
            ll.pointLightInnerRadius = 0.3f; ll.pointLightOuterRadius = 3f;
            room.key = key.transform;

            Vector2[] torches =
            {
                new Vector2(-3.5f, 95.6f), new Vector2(12.5f, 95.6f), new Vector2(-3.5f, 89.5f),
                new Vector2(12.5f, 91.5f), new Vector2(-3.5f, 85.2f), new Vector2(12.5f, 85.2f),
            };
            List<Light2D> lights = new List<Light2D>();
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

        //--room 4 - the chase
        private static ChaseRoom BuildRoom4(Order order, int wallOrder, Door entranceGate,
                                                     Sprite[] eF, Sprite[] eB, Sprite[] eR, Sprite[] eL)
        {
            GameObject old = Find("Room4_Chase");
            if (old != null) Undo.DestroyObjectImmediate(old);
            Vector3 center = new Vector3(16.5f, 104.5f, 0f);
            GameObject root = new GameObject("Room4_Chase");
            Undo.RegisterCreatedObjectUndo(root, "Crear Sala 4");
            root.transform.position = center;
            System.Func<float, float, Vector2> L = (x, y) => new Vector2(x - center.x, y - center.y);

            BoxCollider2D zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(45f, 7f);
            zone.offset = Vector2.zero;

            RoomSanity sanity = root.AddComponent<RoomSanity>();
            sanity.lossPerSecond = 0f;
            sanity.spawnEchoes = false;
            sanity.roomInstruction = "-";
            sanity.echoFront = eF; sanity.echoBack = eB; sanity.echoRight = eR; sanity.echoLeft = eL;

            ChaseRoom room = root.AddComponent<ChaseRoom>();
            room.echoFront = eF; room.echoBack = eB; room.echoRight = eR; room.echoLeft = eL;
            room.entryPoint = Child(root, "EntryPoint", L(-2f, 102f)).transform;
            room.entranceGate = entranceGate;
            room.finalDoor = CreateGate(root, "FinalDoor", L(35.5f, 109.5f), order, wallOrder);
            room.goal = Child(root, "Goal", L(35.5f, 107.2f)).transform;

            //--walls alternating up/down
            GameObject obst = Child(root, "Obstacles", Vector2.zero);
            Wall(obst, "Block_1", 3f, 5.5f, 101f, order, wallOrder, L);
            Wall(obst, "Block_2", 9f, 11.5f, 105f, order, wallOrder, L);
            Wall(obst, "Block_3", 15f, 17.5f, 101f, order, wallOrder, L);
            Wall(obst, "Block_4", 21f, 23.5f, 105f, order, wallOrder, L);
            Wall(obst, "Block_5", 27f, 29.5f, 101f, order, wallOrder, L);

            List<Light2D> lights = new List<Light2D>();
            GameObject lightsGroup = Child(root, "Torches", Vector2.zero);
            float[] xs = { 0f, 7f, 13f, 19f, 25f, 31f };
            for (int i = 0; i < xs.Length; i++)
            {
                GameObject a = Prop(lightsGroup, "Torch_" + (i + 1), "s1_antorcha", L(xs[i], 107.4f), 80f, order, order.objects + 1);
                Prop(a, "Flame", "s1_llama", new Vector2(0f, 0.75f), 80f, order, order.objects + 2);
                GameObject lg = AddLight(a, "Light", new Vector2(0f, 0.8f), new Color(1f, 0.75f, 0.45f), 1f, 4f);
                lights.Add(lg.GetComponent<Light2D>());
            }
            room.lights = lights.ToArray();
            //--final door light
            AddLight(root, "DoorLight", L(35.5f, 107f), new Color(1f, 0.9f, 0.6f), 1.4f, 5f);
            return room;
        }
    }
}