using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Repercusion.Tools
{
    //--the drawn logo replaces the text title of the main menu
    public static partial class RepercusionTools
    {
        private const string LOGO_PATH = "Assets/Repercusion/Arte/repercusion_logo.png";
        private const float LOGO_HEIGHT = 380f;

        [MenuItem(MENU + "20. Poner el logo en el Menú principal", priority = 39)]
        public static void PutLogoInMenu()
        {
            string route = Root() + "/Escenas/MenuPrincipal.unity";
            //--opened next to the current scene, so the open scene and its unsaved changes are not touched
            Scene menu = SceneManager.GetSceneByPath(route);
            bool wasOpen = menu.IsValid() && menu.isLoaded;
            if (!wasOpen) menu = EditorSceneManager.OpenScene(route, OpenSceneMode.Additive);

            int n = 0;
            foreach (GameObject root in menu.GetRootGameObjects())
                if (root.GetComponent<MainMenu>() != null) { ApplyLogo(root.transform); n++; }

            EditorSceneManager.SaveScene(menu);
            foreach (GameObject root in menu.GetRootGameObjects())
                if (root.GetComponent<MainMenu>() != null) PreviewCanvas(root.GetComponent<Canvas>(), "Capturas/menu_logo.png");
            if (!wasOpen) EditorSceneManager.CloseScene(menu, true);
            Debug.Log(n > 0 ? "Repercusión: logo puesto en el Menú principal." : "Repercusión: no encontré el menú en MenuPrincipal.");
        }

        //--renders an overlay canvas to a png through a temporary camera, then puts it back as it was
        private static void PreviewCanvas(Canvas canvas, string file)
        {
            if (canvas == null) return;
            System.IO.Directory.CreateDirectory("Capturas");
            RenderMode mode = canvas.renderMode;
            Camera oldCam = canvas.worldCamera;
            GameObject camGO = new GameObject("TempPreviewCam");
            camGO.hideFlags = HideFlags.HideAndDontSave;
            Camera cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            RenderTexture rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            System.IO.File.WriteAllBytes(file, tex.EncodeToPNG());
            RenderTexture.active = null;
            canvas.renderMode = mode;
            canvas.worldCamera = oldCam;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGO);
        }

        //--hides the text title (it stays there, only turned off) and puts the logo image in its place
        private static void ApplyLogo(Transform canvas)
        {
            Sprite logo = AssetDatabase.LoadAssetAtPath<Sprite>(LOGO_PATH);
            if (logo == null) { Debug.LogWarning("Repercusión: no encontré " + LOGO_PATH); return; }
            TextureImporter ti = AssetImporter.GetAtPath(LOGO_PATH) as TextureImporter;
            //--one single sprite for the whole image (the old logo was sliced in pieces)
            if (ti != null && (ti.mipmapEnabled || ti.spriteImportMode != SpriteImportMode.Single || ti.maxTextureSize < 4096))
            {
                ti.mipmapEnabled = false;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.maxTextureSize = 4096;
                ti.SaveAndReimport();
                logo = AssetDatabase.LoadAssetAtPath<Sprite>(LOGO_PATH);
            }

            Transform title = canvas.Find("Titulo") ?? canvas.Find("Title");
            if (title != null) title.gameObject.SetActive(false);

            Transform old = canvas.Find("Logo");
            GameObject go = old != null ? old.gameObject : NewUIObject("Logo", canvas);
            if (title != null) go.transform.SetSiblingIndex(title.GetSiblingIndex() + 1);
            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            if (img == null) img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = logo;
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;

            //--the letters line up with the left margin: the png has empty space around the drawing
            float width = LOGO_HEIGHT * logo.rect.width / logo.rect.height;
            float emptyLeft = width * 108f / 2600f;   //--108 px of 2600 in the drawing
            //--same top as the text title had (a little higher: the png has empty space on top)
            float top = title != null ? title.GetComponent<RectTransform>().anchoredPosition.y + 28f : -150f;
            float left = title != null ? title.GetComponent<RectTransform>().anchoredPosition.x + 6f : MARGIN;
            Place(go, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                  new Vector2(left - emptyLeft, top), new Vector2(width, LOGO_HEIGHT));

            //--the tagline goes right under the letters (they end a bit past the middle of the image)
            Transform motto = canvas.Find("Lema") ?? canvas.Find("Tagline");
            if (motto != null)
            {
                RectTransform rt = motto.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, top - LOGO_HEIGHT * 0.58f);
            }
            EditorUtility.SetDirty(canvas.gameObject);
        }
    }
}
