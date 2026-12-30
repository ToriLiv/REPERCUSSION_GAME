using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Repercusion.Tools
{
    //--HUD style
    public static partial class RepercusionTools
    {
        [MenuItem(MENU + "14. Estilo de la UI (HUD)", priority = 33)]
        public static void UIStyleData()
        {
            GameObject ui = Find("UI_Game");
            if (ui == null) { Debug.LogWarning("Repercusión: no encontré UI_Game en esta escena."); return; }
            TMP_FontAsset serif = CreateSource("Titulo");
            Color cream = new Color(0.93f, 0.86f, 0.72f), amber = new Color(0.96f, 0.68f, 0.32f);

            Transform label = UIChild(ui.transform, "LightLabel"), bar = UIChild(ui.transform, "BarBackground");
            Transform goal = UIChild(ui.transform, "ObjectiveLabel"), pause = UIChild(ui.transform, "PauseHint");

            TMP_Text t;
            if (label != null && (t = label.GetComponent<TMP_Text>()) != null)
            {
                Undo.RecordObject(t, "Estilo UI");
                if (serif != null) t.font = serif;
                t.text = "Cordura"; t.color = cream; t.characterSpacing = 6f; t.fontStyle = FontStyles.SmallCaps;
            }
            if (goal != null && (t = goal.GetComponent<TMP_Text>()) != null)
            {
                Undo.RecordObject(t, "Estilo UI");
                if (serif != null) t.font = serif;
                t.color = new Color(0.84f, 0.78f, 0.66f); t.characterSpacing = 2f; t.fontStyle = FontStyles.Italic;
            }
            if (pause != null && (t = pause.GetComponent<TMP_Text>()) != null)
            {
                Undo.RecordObject(t, "Estilo UI");
                if (serif != null) t.font = serif;
                t.color = new Color(0.9f, 0.85f, 0.75f, 0.45f); t.characterSpacing = 4f;
            }
            if (bar != null)
            {
                Image background = bar.GetComponent<Image>();
                if (background != null) { Undo.RecordObject(background, "Estilo UI"); background.color = new Color(0.07f, 0.05f, 0.05f, 0.9f); }
                RectTransform rb = bar as RectTransform;
                if (rb != null && rb.sizeDelta.y < 8f) { Undo.RecordObject(rb, "Estilo UI"); rb.sizeDelta = new Vector2(rb.sizeDelta.x, 8f); }
                foreach (Image child in bar.GetComponentsInChildren<Image>(true))
                    if (child.transform != bar) { Undo.RecordObject(child, "Estilo UI"); child.color = amber; }
                //--thin gold border around the bar
                Outline o = bar.GetComponent<Outline>();
                if (o == null) o = Undo.AddComponent<Outline>(bar.gameObject);
                o.effectColor = new Color(0.75f, 0.58f, 0.3f, 0.6f); o.effectDistance = new Vector2(1.5f, -1.5f);
            }

            //--(older version made a panel
            Transform old = ui.transform.Find("HudPanel");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            //--the HUD script colors the bar every frame
            Repercusion.HUD hud = ui.GetComponentInChildren<Repercusion.HUD>(true);
            if (hud == null) hud = Object.FindAnyObjectByType<Repercusion.HUD>(FindObjectsInactive.Include);
            if (hud != null)
            {
                Undo.RecordObject(hud, "Estilo UI");
                hud.lightColor = amber;
                hud.lowLightColor = new Color(0.75f, 0.15f, 0.12f);
            }

            EditorSceneManager.MarkSceneDirty(ui.scene);
            Debug.Log("Repercusión: estilo de la UI aplicado (Ctrl+Z para deshacer).");
        }

        private static Transform UIChild(Transform root, string itemName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == itemName) return t;
            return null;
        }
    }
}
