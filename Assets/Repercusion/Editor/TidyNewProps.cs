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
            { "Props_Sala1v2_3", ("Chair", true) },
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

                //--solid foot, like the furniture of the rooms: she bumps into the base, not the whole drawing
                if (info.solid && sr.GetComponent<Collider2D>() == null)
                {
                    Vector2 size = sr.sprite.bounds.size;
                    Vector2 center = sr.sprite.bounds.center;
                    BoxCollider2D c = Undo.AddComponent<BoxCollider2D>(sr.gameObject);
                    c.size = new Vector2(size.x * 0.8f, 0.3f);
                    c.offset = new Vector2(center.x, center.y - size.y / 2f + 0.15f);
                }
                count++;
            }
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Repercusión: " + count + " props nuevos ordenados");
        }
    }
}
