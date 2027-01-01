using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Repercusion.Tools
{
    //--new props dropped in the scene keep the sprite name (Props_Sala1 1_6 (1)...).
    //--this gives them a clear English name, swaps the sprites that came with a piece of another prop
    //--for the clean copy (Art/Props_Limpios) and adds a solid foot to the ones that stand on the floor
    public static class TidyNewProps
    {
        //--sprite name -> object name (and whether it stands on the floor = gets a collider)
        private static readonly Dictionary<string, (string name, bool solid)> NAMES = new Dictionary<string, (string, bool)>
        {
            { "Props_Sala1 1_3", ("Lantern", true) },
            { "Props_Sala1 1_6", ("TheaterChairs", true) },
            { "Props_Sala1 1_11", ("Obelisk", true) },
            { "Props_Sala1 1_16", ("WingedTrophy", true) },
            { "Props_Sala1 1_18", ("Map", false) },
            { "Props_Sala1 1_23", ("MedalCase", true) },
            { "Props_Sala1v2_0", ("PotionShelf", true) },
            { "Props_Sala1v2_2", ("Spotlight", true) },
            { "Props_Sala1v2_3", ("Chair", true) },
            { "Props_Sala1v2_6", ("TheaterChairs", true) },
            { "Props_Sala1v2_15", ("FileCabinet", true) },
            { "Props_Sala1v2_18", ("Crate", true) },
        };

        //--sprites cut with a piece of the neighbour prop -> clean copy
        private static readonly Dictionary<string, string> CLEAN = new Dictionary<string, string>
        {
            { "Props_Sala1 1_6", "Assets/Repercusion/Art/Props_Limpios/Props_Sala1 1_6.png" },
            { "Props_Sala1 1_18", "Assets/Repercusion/Art/Props_Limpios/Props_Sala1 1_18.png" },
        };

        [MenuItem("Repercusión/21. Ordenar props nuevos (nombres, sprites limpios, choques)", priority = 40)]
        public static void Tidy()
        {
            //--from the command line no scene is open: open the demo
            if (GameObject.Find("Room3_Failure") == null) EditorSceneManager.OpenScene("Assets/Repercusion/Scenes/Demo.unity");
            //--names already used, so the new ones get the next free number
            HashSet<string> used = new HashSet<string>();
            foreach (Transform t in Object.FindObjectsByType<Transform>()) used.Add(t.name);

            int count = 0;
            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
            {
                if (sr.sprite == null) continue;
                string spriteName = sr.sprite.name;
                bool isNew = sr.gameObject.name.StartsWith("Props_");

                //--clean sprite for every object that shows a cut sprite (new or old)
                if (CLEAN.TryGetValue(spriteName, out string path))
                {
                    Sprite clean = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (clean != null) { Undo.RecordObject(sr, "Props"); sr.sprite = clean; }
                }
                if (!isNew || !NAMES.TryGetValue(spriteName, out var info)) continue;

                //--name: Chair_1, Chair_2... (first free number)
                Undo.RecordObject(sr.gameObject, "Props");
                int n = 1;
                while (used.Contains(info.name + "_" + n)) n++;
                sr.gameObject.name = info.name + "_" + n;
                used.Add(sr.gameObject.name);

                count++;
            }

            //--every solid new prop that is not height sorted yet: collider the size of its drawing and
            //--height sorting, like the barricade furniture, so she can't walk or be drawn over it
            HashSet<string> solidNames = new HashSet<string>();
            foreach (var pair in NAMES) if (pair.Value.solid) solidNames.Add(pair.Value.name);
            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
            {
                if (sr.sprite == null) continue;
                string name = sr.gameObject.name;
                int cut = name.LastIndexOf('_');
                if (cut <= 0 || !solidNames.Contains(name.Substring(0, cut))) continue;
                if (sr.GetComponent<HeightSorting>() != null && sr.GetComponent<BoxCollider2D>() == null) continue;
                BoxCollider2D off = sr.GetComponent<BoxCollider2D>();
                if (off != null && !off.enabled) continue;   //--collider turned off on purpose (a trophy on a shelf): leave it   //--older decor without collider stays as it was
                SolidLikeFurniture(sr);
                count++;
            }
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Repercusión: " + count + " props nuevos ordenados");
        }

        //--collider on the base of the drawing (top-down style) and height sorting from its base
        private static void SolidLikeFurniture(SpriteRenderer sr)
        {
            Bounds local = sr.sprite.bounds;
            Vector3 scale = sr.transform.lossyScale;
            float sy = Mathf.Max(0.01f, Mathf.Abs(scale.y));
            float baseH = TidyBarricades.BaseHeight(local.size.y * sy) / sy;   //--in the sprite's own units
            foreach (BoxCollider2D old in sr.GetComponents<BoxCollider2D>()) Undo.DestroyObjectImmediate(old);
            BoxCollider2D c = Undo.AddComponent<BoxCollider2D>(sr.gameObject);
            c.size = new Vector2(local.size.x * 0.85f, baseH);
            c.offset = new Vector2(local.center.x, local.min.y + baseH / 2f);

            HeightSorting hs = sr.GetComponent<HeightSorting>();
            if (hs == null) hs = Undo.AddComponent<HeightSorting>(sr.gameObject);
            Undo.RecordObject(hs, "Props");
            hs.foot = local.min.y * scale.y;   //--the base of the drawing, in world units from its pivot
        }
    }
}
