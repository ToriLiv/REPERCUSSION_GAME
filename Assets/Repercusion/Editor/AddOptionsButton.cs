using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

namespace Repercusion
{
    //--adds the gear button that opens the options, in the menu and in the game
    public static class AddOptionsButton
    {
        private const string ICON = "Assets/Repercusion/UI/ui_icono_config.png";

        [MenuItem("Repercusion/Setup/Add Options Button")]
        private static void Run()
        {
            EditorSceneManager.SaveOpenScenes();
            Sprite gear = Icon();

            var menuScene = EditorSceneManager.OpenScene("Assets/Repercusion/Escenas/MenuPrincipal.unity");
            MainMenu menu = Object.FindAnyObjectByType<MainMenu>(FindObjectsInactive.Include);
            if (menu != null)
            {
                GameObject old = GameObject.Find("Option_Options");
                if (old != null) Object.DestroyImmediate(old);
                Gear(menu.transform, gear, new Vector2(1f, 1f), new Vector2(-72f, -56f), new UnityAction(menu.OpenOptions));
                EditorSceneManager.SaveScene(menuScene);
            }

            var demo = EditorSceneManager.OpenScene("Assets/Repercusion/Escenas/Demo.unity");
            PauseMenu pause = Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
            HUD hud = Object.FindAnyObjectByType<HUD>(FindObjectsInactive.Include);
            if (pause != null && hud != null)
            {
                Gear(hud.transform, gear, new Vector2(1f, 1f), new Vector2(-56f, -54f), new UnityAction(pause.OpenOptions));
                //--sanity back to its corner, keys move left so the gear fits on the right
                Move(hud.transform, "LightLabel", 72f);
                Move(hud.transform, "BarBackground", 72f);
                Move(hud.transform, "KeysLabel", -124f);
                Move(hud.transform, "Icons", -118f);
            }
            File.WriteAllText("hud_log.txt", Dump(hud));
            EditorSceneManager.SaveScene(demo);
        }

        private static void Move(Transform canvas, string name, float x)
        {
            RectTransform r = canvas.Find(name) as RectTransform;
            if (r == null) return;
            r.anchoredPosition = new Vector2(x, r.anchoredPosition.y);
            EditorUtility.SetDirty(r);
        }

        private static Sprite Icon()
        {
            TextureImporter ti = AssetImporter.GetAtPath(ICON) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(ICON);
        }

        private static void Gear(Transform canvas, Sprite icon, Vector2 corner, Vector2 pos, UnityAction action)
        {
            Transform existing = canvas.Find("Button_Options");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            GameObject go = new GameObject("Button_Options", typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(canvas, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(44f, 44f);
            UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = icon;
            img.preserveAspect = true;
            img.color = new Color(1f, 1f, 1f, 0.55f);
            UnityEngine.UI.Button b = go.AddComponent<UnityEngine.UI.Button>();
            UnityEngine.UI.ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(1.6f, 1.6f, 1.6f, 1.6f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            b.colors = cb;
            UnityEngine.UI.Navigation nav = b.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; b.navigation = nav;
            UnityEventTools.AddPersistentListener(b.onClick, action);
            Undo.RegisterCreatedObjectUndo(go, "Options button");
        }

        private static string Dump(HUD hud)
        {
            if (hud == null) return "no hud";
            string s = "";
            var cs = hud.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (cs != null) s += "scaler " + cs.uiScaleMode + " " + cs.referenceResolution + " match " + cs.matchWidthOrHeight + "\n";
            foreach (RectTransform r in hud.GetComponentsInChildren<RectTransform>(true))
            {
                TMP_Text t = r.GetComponent<TMP_Text>();
                s += r.name + " | parent=" + (r.parent ? r.parent.name : "") + " amin=" + r.anchorMin + " amax=" + r.anchorMax + " piv=" + r.pivot + " pos=" + r.anchoredPosition + " size=" + r.sizeDelta + " scale=" + r.localScale + (t ? " text='" + t.text + "' fs=" + t.fontSize + " align=" + t.alignment : "") + "\n";
            }
            return s;
        }
    }
}
