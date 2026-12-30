using System.Collections.Generic;
using System.Linq;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering.Universal;

namespace Repercusion.Tools
{
    //--adds the "Repercusión" menu in Unity
    public static partial class RepercusionTools
    {
        private const string MENU = "Repercusión/";

        //--look: black, white and grays
        private static readonly Color BACKGROUND = new Color32(6, 6, 6, 255);
        private static readonly Color WHITE = new Color32(245, 245, 245, 255);
        private static readonly Color GRAY = new Color32(140, 140, 140, 255);
        private static readonly Color DARK_GRAY = new Color32(107, 107, 107, 255);
        private static readonly Color DARK_LAYER = new Color(0.024f, 0.024f, 0.024f, 0.94f);

        private const float MARGIN = 144f;   //--design left margin
        private const float SPACING = 22f;   //--letter spacing for texts


        private static string Root()
        {
            const string end = "/Editor/RepercusionHerramientas.cs";
            foreach (string id in AssetDatabase.FindAssets("RepercusionTools t:Script"))
            {
                string p = AssetDatabase.GUIDToAssetPath(id);
                if (p.EndsWith(end)) return p.Substring(0, p.Length - end.Length);
            }
            return "Assets/Repercusion";
        }

        [MenuItem(MENU + "0. Configurar sprites", priority = 0)]
        public static void SetupMenuSprites()
        {
            int n = SetupSprites();
            EditorUtility.DisplayDialog("Repercusión", "Sprites listos (" + n + " actualizados).", "OK");
        }

        private static int SetupSprites()
        {
            int changed = 0;
            foreach (string id in AssetDatabase.FindAssets("t:Texture2D", new[] { Root() }))
            {
                string route = AssetDatabase.GUIDToAssetPath(id);
                string itemName = Path.GetFileNameWithoutExtension(route);
                bool world = itemName.StartsWith("mundo_");
                bool ui = itemName.StartsWith("ui_");
                bool px = itemName.StartsWith("px_");
                if (!world && !ui && !px) continue;

                TextureImporter ti = AssetImporter.GetAtPath(route) as TextureImporter;
                if (ti == null) continue;

                if (px)
                {
                    if (SetupPixelArt(ti)) changed++;
                    continue;
                }

                float ppu = world ? 128f : 100f;   //--world: 128 px = 1 tile
                Vector4 edge = Edge(itemName);

                bool same = ti.textureType == TextureImporterType.Sprite
                             && ti.spriteImportMode == SpriteImportMode.Single
                             && Mathf.Approximately(ti.spritePixelsPerUnit, ppu)
                             && ti.spriteBorder == edge
                             && !ti.mipmapEnabled
                             && ti.textureCompression == TextureImporterCompression.Uncompressed;
                if (same) continue;

                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = ppu;
                ti.spriteBorder = edge;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
                changed++;
            }
            return changed;
        }

        //--wall and door pixel art
        private static bool SetupPixelArt(TextureImporter ti)
        {
            TextureImporterSettings st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            bool same = ti.textureType == TextureImporterType.Sprite
                         && ti.spriteImportMode == SpriteImportMode.Single
                         && Mathf.Approximately(ti.spritePixelsPerUnit, 16f)
                         && ti.filterMode == FilterMode.Point
                         && !ti.mipmapEnabled
                         && ti.textureCompression == TextureImporterCompression.Uncompressed
                         && st.spriteMeshType == SpriteMeshType.FullRect;
            if (same) return false;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 16f;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(st);
            ti.SaveAndReimport();
            return true;
        }

        //--borders so panels and buttons stretch fine
        private static Vector4 Edge(string itemName)
        {
            switch (itemName)
            {
                case "ui_panel": return new Vector4(30, 30, 30, 30);
                case "ui_boton":
                case "ui_boton_activo": return new Vector4(46, 46, 46, 46);
                case "ui_barra_marco": return new Vector4(15, 15, 15, 15);
                case "ui_tecla": return new Vector4(20, 20, 20, 20);
                default: return Vector4.zero;
            }
        }

        private static Sprite S(string itemName)
        {
            string root = Root();
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(root + "/UI/Sprites/" + itemName + ".png");
            if (s == null) s = AssetDatabase.LoadAssetAtPath<Sprite>(root + "/Mundo/Sprites/" + itemName + ".png");
            if (s == null) Debug.LogWarning("Repercusión: no encontré el sprite " + itemName);
            return s;
        }

        //--gets everything ready before building
        private static bool Prepare(bool needsText)
        {
            SetupSprites();
            if (!needsText) return true;

            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null) return true;

            TMP_PackageResourceImporter.ImportResources(true, false, false);
            EditorUtility.DisplayDialog("Repercusión",
                "Estoy importando los recursos de TextMeshPro (los textos los necesitan).\n\n" +
                "Espera a que termine y vuelve a usar este mismo comando.", "OK");
            return false;
        }


        [MenuItem(MENU + "1. Crear escena del Menú principal", priority = 20)]
        public static void CreateMenuScene()
        {
            if (!Prepare(true)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string folder = EnsureFolder(Root(), "Escenas");
            string route = folder + "/MenuPrincipal.unity";
            if (File.Exists(route) && !EditorUtility.DisplayDialog("Repercusión",
                    "Ya existe la escena MenuPrincipal. ¿Reemplazarla?", "Reemplazar", "Cancelar"))
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            EnsureEventSystem();
            BuildMenu();

            TranslateScene(scene);
            EditorSceneManager.SaveScene(scene, route);
            AddToBuild(route, MENU_SCENE);
            EditorUtility.DisplayDialog("Repercusión",
                "Listo: escena MenuPrincipal creada y puesta primera en la lista de Build.\n\n" +
                "Ahora usa el paso 1b para la intro.", "OK");
        }

        private static void BuildMenu()
        {
            GameObject canvas = CreateCanvas("UI_MenuPrincipal", 0);
            Transform c = canvas.transform;
            MainMenu menu = canvas.AddComponent<MainMenu>();

            BackgroundWithCircles(c, 1f, true);

            //--title block
            TopLeftText(c, "Firma", "UN JUEGO DE TORILIV", 20f, GRAY, MARGIN, 146f, 900f, 30f, SPACING);
            TextMeshProUGUI title = TopLeftText(c, "Titulo", "Repercusión", 160f, WHITE, MARGIN - 6f, 178f, 1100f, 190f, 0f, true);
            title.fontStyle = FontStyles.Normal;
            TopLeftText(c, "Lema", "Ecos de lo que pudo haber sido.", 24f, new Color32(185, 185, 185, 255), MARGIN, 390f, 900f, 36f, 0f);

            //--numbered options
            GameObject buttons = NewUIObject("Botones", c);
            Stretch(buttons, 0f);
            UnityEngine.UI.Button play = Option(buttons.transform, "OpcionJugar", "01", "JUGAR", 628f);
            UnityEngine.UI.Button how = Option(buttons.transform, "OpcionComoJugar", "02", "CÓMO JUGAR", 712f);
            UnityEngine.UI.Button quit = Option(buttons.transform, "OpcionSalir", "03", "SALIR", 796f);
            UnityEventTools.AddPersistentListener(play.onClick, new UnityAction(menu.Play));
            UnityEventTools.AddPersistentListener(how.onClick, new UnityAction(menu.HowToPlay));
            UnityEventTools.AddPersistentListener(quit.onClick, new UnityAction(menu.Quit));

            BottomText(c, "Pie", "«MUJERES CREANDO VIDEOJUEGOS»  ·  UVG", 18f, DARK_GRAY, true);
            BottomText(c, "Version", "VERSIÓN DEMO", 18f, DARK_GRAY, false);

            //--"Cómo jugar" panel
            GameObject howToPlay = NewUIObject("ComoJugar", c);
            Stretch(howToPlay, 0f);
            AddImage(howToPlay, null, BACKGROUND, true);   //--solid black: covers the whole menu
            BackgroundWithCircles(howToPlay.transform, 1f, true);

            TopLeftText(howToPlay.transform, "Firma", "INSTRUCCIONES", 20f, GRAY, MARGIN, 146f, 900f, 30f, SPACING);
            TopLeftText(howToPlay.transform, "Titulo", "Cómo jugar", 120f, WHITE, MARGIN - 4f, 178f, 1100f, 150f, 0f, true);

            string rows =
                "<color=#F5F5F5>W  A  S  D</color><pos=300>Moverte (también con las flechas)\n" +
                "<color=#F5F5F5>E</color><pos=300>Dejar un eco: una copia de ti se queda donde estás\n" +
                "<color=#F5F5F5>ESC</color><pos=300>Pausa";
            TextMeshProUGUI controls = TopLeftText(howToPlay.transform, "Controles", rows, 26f, GRAY, MARGIN, 380f, 1300f, 140f, 0f);
            controls.lineSpacing = 30f;

            TopLeftText(howToPlay.transform, "Objetivo",
                "Pisa las placas para abrir las puertas. Tus ecos repiten lo que hiciste: úsalos para " +
                "sostener las placas mientras tú pasas. Reúne las <color=#F5F5F5>3 llaves</color> y vuelve a la " +
                "puerta del centro. Los peligros gastan tu <color=#F5F5F5>luz</color>; el fuego la recupera.",
                24f, GRAY, MARGIN, 560f, 1050f, 140f, 0f).lineSpacing = 20f;

            UnityEngine.UI.Button back = Option(howToPlay.transform, "OpcionVolver", "01", "VOLVER", 796f);
            UnityEventTools.AddPersistentListener(back.onClick, new UnityAction(menu.ShowButtons));
            howToPlay.SetActive(false);

            menu.buttonsPanel = buttons;
            menu.howToPlayPanel = howToPlay;
            menu.firstButton = play.gameObject;
            menu.closeHowToPlayButton = back.gameObject;
            ApplyLogo(c);   //--the drawn logo instead of the text title
            EditorUtility.SetDirty(menu);
        }


        [MenuItem(MENU + "1b. Crear escena de Intro", priority = 20)]
        public static void CreateIntroScene()
        {
            if (!Prepare(true)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string folder = EnsureFolder(Root(), "Escenas");
            string route = folder + "/Intro.unity";
            if (File.Exists(route) && !EditorUtility.DisplayDialog("Repercusión",
                    "Ya existe la escena Intro. ¿Reemplazarla?", "Reemplazar", "Cancelar"))
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();

            GameObject canvas = CreateCanvas("UI_Intro", 0);
            Transform c = canvas.transform;
            GameObject background = NewUIObject("Fondo", c);
            Stretch(background, 0f);
            AddImage(background, null, BACKGROUND);
            BackgroundWithCircles(c, 0.3f, true);

            GameObject glitch = NewUIObject("Glitch", c);
            Stretch(glitch, 0f);
            for (int i = 0; i < 6; i++)
            {
                GameObject bar = NewUIObject("Barra" + (i + 1), glitch.transform);
                AddImage(bar, null, new Color(1f, 1f, 1f, 0.6f));
                GlitchUI g = bar.AddComponent<GlitchUI>();
                g.interval = new Vector2(0.03f, 0.12f);
            }
            glitch.SetActive(false);   //--the intro turns it on at "Y el tiempo

            GameObject content = NewUIObject("Contenido", c);
            Stretch(content, 0f);
            CanvasGroup group = content.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            GameObject img = NewUIObject("Imagen", content.transform);
            Place(img, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 90f), new Vector2(1000f, 560f));
            UnityEngine.UI.Image image = AddImage(img, null, Color.white);
            image.preserveAspect = true;
            img.SetActive(false);

            TextMeshProUGUI text = MakeText(content.transform, "Texto", "", 62f, WHITE, TextAlignmentOptions.Center, false, true);
            Place(text.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(1500f, 260f));
            text.lineSpacing = 6f;

            GameObject flashGO = NewUIObject("Flash", c);
            Stretch(flashGO, 0f);
            AddImage(flashGO, null, Color.white);
            CanvasGroup flash = flashGO.AddComponent<CanvasGroup>();
            flash.alpha = 0f;
            flash.blocksRaycasts = false;

            BottomText(c, "Pista", "CLIC O ESPACIO: CONTINUAR   ·   ESC: SALTAR", 16f, DARK_GRAY, false);

            IntroSequence intro = canvas.AddComponent<IntroSequence>();
            intro.group = group;
            intro.text = text;
            intro.image = image;
            intro.flash = flash;
            intro.glitch = glitch;
            EditorUtility.SetDirty(intro);

            TranslateScene(scene);
            EditorSceneManager.SaveScene(scene, route);
            AddToBuild(route, INTRO_SCENE);
            EditorUtility.DisplayDialog("Repercusión",
                "Listo: escena Intro creada (va después del menú).\n\n" +
                "Los textos se cambian en el objeto UI_Intro, componente Intro Secuencia.\n\n" +
                "Ahora abre tu escena del juego y usa el paso 2.", "OK");
        }


        [MenuItem(MENU + "2. Agregar HUD, pausa y GameManager a esta escena", priority = 21)]
        public static void CreateHUD()
        {
            if (!Prepare(true)) return;

            if (Object.FindAnyObjectByType<HUD>() != null &&
                !EditorUtility.DisplayDialog("Repercusión", "Esta escena ya tiene un HUD. ¿Crear otro?", "Crear otro", "Cancelar"))
                return;

            EnsureEventSystem();
            BuildHUD();
            string echoPrompt = SetupPlayerAndCamera();

            Scene scene = SceneManager.GetActiveScene();
            TranslateScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);

            string buildWarning;
            if (string.IsNullOrEmpty(scene.path))
            {
                buildWarning = "La escena no está guardada: guárdala (Ctrl+S) y agrégala en File > Build Profiles > Scene List.";
            }
            else
            {
                AddToBuild(scene.path, GAME_SCENE_NAME);
                buildWarning = "La escena quedó en la lista de Build.";
            }

            EditorUtility.DisplayDialog("Repercusión", "HUD y pausa listos.\n\n" + echoPrompt + "\n\n" + buildWarning +
                                        "\n\nGuarda la escena con Ctrl+S.", "OK");
        }

        private static void BuildHUD()
        {
            GameObject canvas = CreateCanvas("UI_Juego", 10);
            Transform c = canvas.transform;
            HUD hud = canvas.AddComponent<HUD>();

            //------ light (top left)
            TopLeftText(c, "EtiquetaLuz", "LUZ", 18f, GRAY, 72f, 56f, 300f, 28f, SPACING);
            GameObject barBackground = NewUIObject("FondoBarra", c);
            Place(barBackground, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(72f, -96f), new Vector2(380f, 4f));
            AddImage(barBackground, null, new Color(1f, 1f, 1f, 0.15f));
            GameObject fill = NewUIObject("Relleno", barBackground.transform);
            Stretch(fill, 0f);
            UnityEngine.UI.Image bar = AddImage(fill, S("ui_barra_relleno"), WHITE);
            bar.type = UnityEngine.UI.Image.Type.Filled;
            bar.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            bar.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            bar.fillAmount = 1f;

            //------ keys (top right)
            TextMeshProUGUI keysLabel = TopLeftText(c, "EtiquetaLlaves", "LLAVES", 18f, GRAY, 0f, 56f, 300f, 28f, SPACING);
            Place(keysLabel.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-72f, -56f), new Vector2(300f, 28f));
            keysLabel.alignment = TextAlignmentOptions.TopRight;

            GameObject row = NewUIObject("Iconos", c);
            Place(row, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-66f, -90f), new Vector2(300f, 44f));
            UnityEngine.UI.HorizontalLayoutGroup h = row.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            h.spacing = 10f;
            h.childAlignment = TextAnchor.MiddleRight;
            h.childControlWidth = false;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            UnityEngine.UI.Image[] keys = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject l = NewUIObject("Llave" + (i + 1), row.transform);
                ((RectTransform)l.transform).sizeDelta = new Vector2(52f, 44f);
                keys[i] = AddImage(l, S("ui_icono_llave"), new Color(1f, 1f, 1f, 0.18f));
                keys[i].preserveAspect = true;
            }

            //------ echoes (bottom left, only inside a room)
            GameObject echoesPanel = NewUIObject("PanelEcos", c);
            Place(echoesPanel, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(72f, 56f), new Vector2(600f, 80f));
            TextMeshProUGUI echoesText = TopLeftText(echoesPanel.transform, "TextoEcos", "ECOS  0/1", 24f, WHITE, 0f, 0f, 600f, 34f, 12f);
            TopLeftText(echoesPanel.transform, "Pista", "E  —  DEJAR ECO", 16f, GRAY, 0f, 44f, 600f, 26f, SPACING);
            echoesPanel.SetActive(false);

            //------ pause hint
            BottomText(c, "PistaPausa", "ESC  —  PAUSA", 16f, DARK_GRAY, false);

            //------ messages
            GameObject message = NewUIObject("Mensaje", c);
            Place(message, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -150f), new Vector2(1300f, 84f));
            AddImage(message, null, new Color(0.024f, 0.024f, 0.024f, 0.75f));
            CanvasGroup group = message.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            GameObject topLine = NewUIObject("LineaArriba", message.transform);
            Place(topLine, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 1f));
            AddImage(topLine, null, new Color(1f, 1f, 1f, 0.25f));
            GameObject bottomLine = NewUIObject("LineaAbajo", message.transform);
            Place(bottomLine, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 1f));
            AddImage(bottomLine, null, new Color(1f, 1f, 1f, 0.25f));
            TextMeshProUGUI messageText = MakeText(message.transform, "Texto", "Sala 1  ·  El primer eco", 40f, WHITE,
                                                 TextAlignmentOptions.Center, false, true);
            Stretch(messageText.gameObject, 8f);

            hud.lightBar = bar;
            hud.lightIcon = null;
            hud.keyIcons = keys;
            hud.echoesPanel = echoesPanel;
            hud.echoesText = echoesText;
            hud.messageGroup = group;
            hud.messageText = messageText;
            EditorUtility.SetDirty(hud);

            //------ pause (same style as the menu)
            PauseMenu pause = canvas.AddComponent<PauseMenu>();
            GameObject layer = NewUIObject("Pausa", c);
            Stretch(layer, 0f);
            AddImage(layer, null, DARK_LAYER, true);
            BackgroundWithCircles(layer.transform, 0.5f, false);

            TopLeftText(layer.transform, "Firma", "JUEGO EN PAUSA", 20f, GRAY, MARGIN, 146f, 900f, 30f, SPACING);
            TopLeftText(layer.transform, "Titulo", "Pausa", 140f, WHITE, MARGIN - 4f, 178f, 1000f, 170f, 0f, true);

            UnityEngine.UI.Button resumeButton = Option(layer.transform, "OpcionContinuar", "01", "CONTINUAR", 544f);
            UnityEngine.UI.Button restartButton = Option(layer.transform, "OpcionReiniciarSala", "02", "REINICIAR SALA", 628f);
            UnityEngine.UI.Button menuButton = Option(layer.transform, "OpcionMenu", "03", "MENÚ PRINCIPAL", 712f);
            UnityEventTools.AddPersistentListener(resumeButton.onClick, new UnityAction(pause.Resume));
            UnityEventTools.AddPersistentListener(restartButton.onClick, new UnityAction(pause.RestartRoom));
            UnityEventTools.AddPersistentListener(menuButton.onClick, new UnityAction(pause.GoToMenu));
            layer.SetActive(false);

            pause.pausePanel = layer;
            pause.firstButton = resumeButton.gameObject;
            EditorUtility.SetDirty(pause);

            Selection.activeGameObject = canvas;
        }

        private static string SetupPlayerAndCamera()
        {
            GameObject echo = FindEcho();
            string prompt;
            if (echo == null)
            {
                prompt = "OJO: no encontré a Eco. Ponle el Tag \"Player\", selecciónala y usa " +
                        "\"Repercusión > Configurar a Eco (seleccionada)\".";
            }
            else
            {
                prompt = SetupEcho(echo);
            }

            if (Object.FindAnyObjectByType<GameManager>() == null)
            {
                GameObject gmGO = new GameObject("GameManager");
                Undo.RegisterCreatedObjectUndo(gmGO, "Crear GameManager");
                GameManager gm = gmGO.AddComponent<GameManager>();

                GameObject center = new GameObject("PuntoCentro");
                Undo.RegisterCreatedObjectUndo(center, "Crear PuntoCentro");
                center.transform.position = echo != null ? echo.transform.position : Vector3.zero;
                gm.centerPoint = center.transform;
                EditorUtility.SetDirty(gm);
                prompt += "\n\nCreé GameManager y PuntoCentro (donde reaparece Eco). Mueve PuntoCentro al centro del mapa.";
            }

            Camera cam = Camera.main;
            bool hasFollow = false;
            if (cam != null)
            {
                foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
                    if (mb != null && mb.GetType().Name == "CameraFollow" && mb.enabled) hasFollow = true;
            }
            if (cam != null && !hasFollow)
            {
                TopDownCamera follow = cam.GetComponent<TopDownCamera>();
                if (follow == null) follow = Undo.AddComponent<TopDownCamera>(cam.gameObject);
                if (echo != null) follow.goal = echo.transform;
                EditorUtility.SetDirty(follow);

                foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
                {
                    if (mb != null && mb.GetType().Name == "CameraFollow" && mb.enabled)
                    {
                        Undo.RecordObject(mb, "Desactivar CameraFollow");
                        mb.enabled = false;
                        prompt += "\nDesactivé tu CameraFollow (solo seguía en X); ahora la cámara usa CamaraTopDown.";
                    }
                }
            }
            return prompt;
        }

        [MenuItem(MENU + "Configurar a Eco (seleccionada)", priority = 40)]
        public static void SetupSelectedEco()
        {
            GameObject echo = Selection.activeGameObject;
            if (echo == null)
            {
                EditorUtility.DisplayDialog("Repercusión", "Primero selecciona a Eco en la jerarquía.", "OK");
                return;
            }
            EditorUtility.DisplayDialog("Repercusión", SetupEcho(echo), "OK");
        }

        private static string SetupEcho(GameObject echo)
        {
            if (echo.GetComponent<EcoLight>() == null) Undo.AddComponent<EcoLight>(echo);
            if (echo.GetComponent<EchoRecorder>() == null) Undo.AddComponent<EchoRecorder>(echo);
            TranslateScene(echo.scene);
            EditorSceneManager.MarkSceneDirty(echo.scene);

            string prompt = "Eco (" + echo.name + ") ya tiene LuzEco y EcoGrabadora.";
            foreach (MonoBehaviour mb in echo.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name == "PlayerEnergy" && mb.enabled)
                {
                    Undo.RecordObject(mb, "Desactivar PlayerEnergy");
                    mb.enabled = false;
                    prompt += "\nDesactivé tu PlayerEnergy (ahora la luz la maneja LuzEco).";
                }
            }
            Rigidbody2D rb = echo.GetComponent<Rigidbody2D>();
            if (rb != null && rb.gravityScale != 0f)
            {
                Undo.RecordObject(rb, "Gravedad 0");
                rb.gravityScale = 0f;
                prompt += "\nPuse Gravity Scale en 0 (top-down).";
            }
            return prompt;
        }

        private static GameObject FindEcho()
        {
            GameObject echo = GameObject.FindWithTag("Player");
            if (echo != null) return echo;
            foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name == "TopDownMovement") return mb.gameObject;
            }
            EcoLight lamp = Object.FindAnyObjectByType<EcoLight>();
            return lamp != null ? lamp.gameObject : null;
        }


        [MenuItem(MENU + "3. Crear Sala 1 (placa + puerta + llave)", priority = 22)]
        public static void CreateRoom1()
        {
            Prepare(false);
            Order order = CalculateOrder();
            Vector3 center = ViewPosition();

            GameObject root = new GameObject("Room1_FirstEcho");
            Undo.RegisterCreatedObjectUndo(root, "Crear Sala 1");
            root.transform.position = center;

            BoxCollider2D zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(12f, 8f);
            PuzzleRoom room = root.AddComponent<PuzzleRoom>();
            room.roomName = "Sala 1";
            room.subtitle = "El primer eco";
            room.maxEchoes = 1;

            GameObject start = Child(root, "PuntoInicio", new Vector2(-4.5f, 0f));
            room.startPoint = start.transform;

            //--plate
            GameObject plateGO = Child(root, "Placa", new Vector2(-1.5f, 2f));
            SpriteRenderer plateSR = Drawing(plateGO, "mundo_placa_suelta", order, order.ground);
            BoxCollider2D plateCol = plateGO.AddComponent<BoxCollider2D>();
            plateCol.isTrigger = true;
            plateCol.size = new Vector2(0.8f, 0.8f);
            PressurePlate plate = plateGO.AddComponent<PressurePlate>();
            plate.visual = plateSR;
            plate.releasedSprite = S("mundo_placa_suelta");
            plate.pressedSprite = S("mundo_placa_presionada");

            //--door (vertical, 1 x 3 tiles)
            GameObject doorGO = Child(root, "Puerta", new Vector2(2.5f, 0f));
            SpriteRenderer doorSR = Drawing(doorGO, "mundo_puerta_cerrada", order, order.objects);
            BoxCollider2D doorCol = doorGO.AddComponent<BoxCollider2D>();
            doorCol.size = new Vector2(0.8f, 3f);
            Door door = doorGO.AddComponent<Door>();
            door.plates = new[] { plate };
            door.block = doorCol;
            door.visual = doorSR;
            door.closedSprite = S("mundo_puerta_cerrada");
            door.openSprite = S("mundo_puerta_abierta");
            door.openColor = Color.white;

            //--hint before the door
            GameObject hint = Child(root, "Pista", new Vector2(1.2f, 0f));
            BoxCollider2D hintCol = hint.AddComponent<BoxCollider2D>();
            hintCol.isTrigger = true;
            hintCol.size = new Vector2(1.2f, 3f);
            MessageZone zm = hint.AddComponent<MessageZone>();
            zm.message = "La puerta se cierra si nadie pisa la placa... ¿y si te ayudas a ti misma? (R)";

            //--key behind the door
            CreateKey(root, new Vector2(4.5f, 0f), order);

            Selection.activeGameObject = root;
            TranslateScene(root.scene);
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorUtility.DisplayDialog("Repercusión",
                "Sala 1 creada donde estás mirando en la vista Scene.\n\n" +
                "1. Muévela a su lugar en el mapa.\n" +
                "2. Ajusta el área (Box Collider 2D del objeto Sala1, botón Edit Collider) para que cubra toda la sala.\n" +
                "3. Mueve la Puerta para que tape el paso hacia la llave, y PuntoInicio a la entrada.", "OK");
        }

        private static void CreateKey(GameObject parent, Vector2 local, Order order)
        {
            GameObject keyGO = Child(parent, "Llave", local);
            Drawing(keyGO, "mundo_llave", order, order.objects);
            keyGO.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            CircleCollider2D col = keyGO.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;
            keyGO.AddComponent<KeyPickup>();
        }

        //--room 1 in the top left room of the map
        [MenuItem(MENU + "3b. Crear Sala 1 en el cuarto de arriba a la izquierda", priority = 22)]
        public static void CreateRoom1TopLeft()
        {
            Prepare(false);
            Order order = CalculateOrder();
            int wallOrder = WallOrder(order);

            GameObject old = Find("Room1_FirstEcho");
            if (old != null) Undo.DestroyObjectImmediate(old);

            Vector3 center = new Vector3(4.5f, 44.5f, 0f);
            GameObject root = new GameObject("Room1_FirstEcho");
            Undo.RegisterCreatedObjectUndo(root, "Crear Sala 1");
            root.transform.position = center;

            BoxCollider2D zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(33f, 13f);
            PuzzleRoom room = root.AddComponent<PuzzleRoom>();
            room.roomName = "Sala 1";
            room.subtitle = "El primer eco";
            room.maxEchoes = 4;
            room.stillEchoes = true;
            room.autoEchoes = true;   //--stepping on a tile leaves an echo
            room.echoLife = 30f;   //--...but fades after 30 s

            System.Func<float, float, Vector2> L = (x, y) => new Vector2(x - center.x, y - center.y);

            GameObject start = Child(root, "PuntoInicio", L(17f, 40f));
            room.startPoint = start.transform;

            //--wall that splits the room, gate gap at x -7..-4
            Wall(root, "Muro_Izquierdo", -12f, -7f, 44f, order, wallOrder, L);
            Wall(root, "Muro_Derecho", -4f, 21f, 44f, order, wallOrder, L);

            //--room darkness drains light slowly
            GameObject darkTile = Child(root, "Oscuridad", Vector2.zero);
            BoxCollider2D darkCol = darkTile.AddComponent<BoxCollider2D>();
            darkCol.isTrigger = true;
            darkCol.size = new Vector2(33f, 13f);
            DangerZone darkness = darkTile.AddComponent<DangerZone>();
            darkness.hitOnEnter = 0f;
            darkness.lossPerSecond = 2f;

            //--braziers: refill light
            Brazier(root, "Brasero_Entrada", L(12.5f, 39.5f), order);
            Brazier(root, "Brasero_Reja", L(-10.5f, 39.5f), order);

            //--four tiles with symbols
            PressurePlate eyeTile = Plate(root, "Losa_Ojo", "ojo", L(0.5f, 42f), order, wallOrder + 1, false);
            PressurePlate clockTile = Plate(root, "Losa_Reloj", "reloj", L(3f, 42f), order, wallOrder + 1, false);
            PressurePlate moonTile = Plate(root, "Losa_Luna", "luna", L(5.5f, 42f), order, wallOrder + 1, false);
            PressurePlate flameTile = Plate(root, "Losa_Llama", "llama", L(8f, 42f), order, wallOrder + 1, false);

            //--start message in spanish
            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                Undo.RecordObject(gm, "Mensaje inicial");
                gm.startMessage = "La salida está sellada. Encuentra las 3 llaves";
                EditorUtility.SetDirty(gm);
            }

            //--gate
            GameObject doorGO = Child(root, "Reja", L(-5.5f, 45.5f));
            SpriteRenderer doorSR = Drawing(doorGO, "px_puerta_cerrada", order, wallOrder);
            BoxCollider2D doorCol = doorGO.AddComponent<BoxCollider2D>();
            doorCol.size = new Vector2(3f, 3f);
            Door door = doorGO.AddComponent<Door>();
            door.plates = new[] { clockTile, flameTile, eyeTile, moonTile };
            door.inOrder = true;
            door.forbiddenPlates = new PressurePlate[0];
            door.stayOpen = true;   //--once solved, the gate

            TileOrderPuzzle inOrder = root.AddComponent<TileOrderPuzzle>();
            inOrder.tiles = new[] { clockTile, flameTile, eyeTile, moonTile };
            inOrder.gate = door;
            inOrder.whisperSource = CreateSource("Titulo");
            door.block = doorCol;
            door.visual = doorSR;
            door.closedSprite = S("px_puerta_cerrada");
            door.openSprite = S("px_puerta_abierta");
            door.openColor = Color.white;
            AddLight(doorGO, "Luz", new Vector2(0f, -1.2f), new Color(0.8f, 0.9f, 0.95f), 0.35f, 3f);

            //--riddle tablet on the wall face
            GameObject tabletObj = Child(root, "Inscripcion", L(14.5f, 45.2f));
            SpriteRenderer tabletSR = Drawing(tabletObj, "px_inscripcion", order, wallOrder + 1);
            GameObject tabletLight = AddLight(tabletObj, "Luz", new Vector2(0f, -0.4f), new Color(0.45f, 1f, 0.9f), 1.2f, 3.2f);
            BrazierFlicker heartbeat = tabletObj.AddComponent<BrazierFlicker>();   //--light pulses soft so it shows
            heartbeat.render = tabletSR;
            heartbeat.frames = new Sprite[0];
            heartbeat.lamp = tabletLight.GetComponent<Light2D>();
            heartbeat.radioBase = 3.2f;
            heartbeat.baseIntensity = 1.2f;

            //--green halo behind the tablet
            GameObject halo = Child(tabletObj, "Halo", Vector2.zero);
            SpriteRenderer haloSR = Drawing(halo, "px_inscripcion", order, wallOrder);
            haloSR.color = new Color(0.45f, 1f, 0.9f, 0.35f);
            halo.transform.localScale = new Vector3(1.35f, 1.25f, 1f);
            AddLight(tabletObj, "Resplandor", Vector2.zero, new Color(0.45f, 1f, 0.9f), 0.6f, 1.4f);

            //--floating text
            GameObject prompt = Child(tabletObj, "Aviso", new Vector2(4.4f, 0.2f));   //--to the right, over the wall
            TextMeshPro promptTxt = prompt.AddComponent<TextMeshPro>();
            TMP_FontAsset title = CreateSource("Titulo");
            if (title != null) promptTxt.font = title;
            promptTxt.text = "";
            promptTxt.fontSize = 2.6f;
            promptTxt.lineSpacing = 0f;
            promptTxt.alignment = TextAlignmentOptions.Left;
            promptTxt.color = new Color(0.8f, 1f, 0.96f);
            promptTxt.rectTransform.sizeDelta = new Vector2(6.6f, 3f);
            promptTxt.sortingLayerID = order.layer;
            promptTxt.sortingOrder = order.objects + 5;

            HintTablet tablet = tabletObj.AddComponent<HintTablet>();
            tablet.title = "Tablilla de piedra";
            tablet.text = "«Primero, lo que cuenta el tiempo perdido.\nDespués, lo que arde en la oscuridad.\n" +
                             "Luego, lo que todo lo mira.\nAl final, lo que brilla sin quemar.»";
            tablet.symbols = new[] { S("px_losa_luna"), S("px_losa_ojo"), S("px_losa_llama"), S("px_losa_reloj") };
            tablet.marker = null;   //--now the guide arrow points to it
            tablet.prompt = prompt;

            CreateReadingPanel();

            //--hints
            Hint(root, "Pista_Reja", L(-5.5f, 41.5f), new Vector2(3f, 3f),
                "La reja pide las cuatro losas, en el orden de la tablilla", true, 4f);

            //--guide: step by step instructions in the room
            RoomGuide guide = root.AddComponent<RoomGuide>();
            guide.goodPlates = new PressurePlate[0];

            //--HUD help text
            GameObject gameUI = Find("UI_Juego");
            if (gameUI != null)
            {
                foreach (TMP_Text t in gameUI.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (!t.text.Contains("DEJAR ECO") && !t.text.Contains("NUEVO INTENTO") && !t.text.Contains("PISA UNA LOSA")) continue;
                    Undo.RecordObject(t, "Ayuda de ecos");
                    t.text = "PISA UNA LOSA  —  TU ECO SE QUEDA UN RATO";
                    EditorUtility.SetDirty(t);
                }
            }
            guide.gate = door;

            //--key on top, behind the gate
            CreateKey(root, L(-5.5f, 49f), order);
            Transform key = root.transform.Find("Llave");
            if (key != null)
            {
                key.localScale = new Vector3(1.4f, 1.4f, 1f);
                AddLight(key.gameObject, "Luz", Vector2.zero, new Color(1f, 0.85f, 0.5f), 0.8f, 2.2f);
            }

            //--guide arrow: points to the tablet, then next tile
            GameObject arrowGO = Child(root, "GuideArrow", L(14.5f, 47f));
            Drawing(arrowGO, "px_flecha", order, order.objects + 6);
            arrowGO.transform.localScale = new Vector3(1.3f, 1.3f, 1f);
            AddLight(arrowGO, "Luz", Vector2.zero, new Color(0.45f, 1f, 0.9f), 0.8f, 1.6f);
            GuideArrow guideArrow = root.AddComponent<GuideArrow>();
            guideArrow.tablet = tablet;
            guideArrow.tiles = new[] { clockTile, flameTile, eyeTile, moonTile };
            guideArrow.gate = door;
            guideArrow.key = key;
            guideArrow.tilesInOrder = inOrder;
            guideArrow.arrow = arrowGO.transform;

            //--eco: steps with her feet, the echo repeats the last 12 s
            GameObject playerEcho = FindEcho();
            FootMarker echoFeet = playerEcho != null ? playerEcho.GetComponent<FootMarker>() : null;
            if (echoFeet != null)
            {
                Undo.RecordObject(echoFeet, "Pies de Eco");
                echoFeet.feetOffset = new Vector2(0f, -0.9f);
                EditorUtility.SetDirty(echoFeet);
            }
            EchoRecorder grab = playerEcho != null ? playerEcho.GetComponent<EchoRecorder>() : null;
            if (grab != null)
            {
                Undo.RecordObject(grab, "Duración del eco");
                grab.maxDuration = 12f;
                EditorUtility.SetDirty(grab);
            }

            //--3/4 view: Eco collides with her feet, not the whole body
            if (playerEcho != null)
            {
                foreach (BoxCollider2D bc in playerEcho.GetComponents<BoxCollider2D>())
                {
                    if (bc.isTrigger) continue;
                    Undo.RecordObject(bc, "Colisión de Eco");
                    bc.size = new Vector2(0.7f, 0.5f);
                    bc.offset = new Vector2(0f, -0.85f);
                    EditorUtility.SetDirty(bc);
                    break;
                }
            }

            EnsureDarkness(playerEcho);

            Selection.activeGameObject = root;
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null) view.Frame(new Bounds(center, new Vector3(36f, 16f, 1f)), false);
            TranslateScene(root.scene);
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        private static PressurePlate Plate(GameObject root, string itemName, string symbol, Vector2 local, Order order, int orderInLayer, bool trap)
        {
            GameObject go = Child(root, itemName, local);
            SpriteRenderer sr = Drawing(go, "px_losa_" + symbol, order, orderInLayer);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            //--zone a bit taller downwards
            col.size = new Vector2(1.6f, 2.4f);
            col.offset = new Vector2(0f, -0.4f);
            PressurePlate plate = go.AddComponent<PressurePlate>();
            plate.visual = sr;
            plate.releasedSprite = S("px_losa_" + symbol);
            plate.pressedSprite = S("px_losa_" + symbol + "_on");
            GameObject glow = AddLight(go, "Brillo", Vector2.zero, new Color(0.45f, 1f, 0.9f), 0.9f, 1.8f);
            glow.SetActive(false);
            plate.lightOnPress = glow;
            if (trap) go.AddComponent<TrapPlate>().message = "Esa losa mentía…";
            return plate;
        }

        private static void Brazier(GameObject root, string itemName, Vector2 local, Order order)
        {
            GameObject go = Child(root, itemName, local);
            SpriteRenderer sr = Drawing(go, "px_brasero_0", order, order.objects);
            CircleCollider2D area = go.AddComponent<CircleCollider2D>();
            area.isTrigger = true;
            area.offset = new Vector2(0f, -0.5f);
            area.radius = 2.4f;
            LightSource f = go.AddComponent<LightSource>();
            f.kind = LightSource.Kind.Brazier;
            f.rechargePerSecond = 30f;

            GameObject lightGO = AddLight(go, "Luz", new Vector2(0f, 0.4f), new Color(1f, 0.82f, 0.6f), 1.1f, 4.5f);
            BrazierFlicker fire = go.AddComponent<BrazierFlicker>();
            fire.render = sr;
            fire.frames = new[] { S("px_brasero_0"), S("px_brasero_1"), S("px_brasero_2") };
            fire.lamp = lightGO.GetComponent<Light2D>();
            fire.radioBase = 4.5f;
            fire.baseIntensity = 1.1f;
        }

        private static GameObject AddLight(GameObject parent, string itemName, Vector2 local, Color color, float intensity, float radio)
        {
            GameObject go = Child(parent, itemName, local);
            Light2D l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.pointLightOuterRadius = radio;
            l.pointLightInnerRadius = radio * 0.2f;
            return go;
        }

        //--level darkness + the light Eco carries
        private static void EnsureDarkness(GameObject echo)
        {
            GameObject g = Find("Oscuridad_Global");
            if (g == null)
            {
                g = new GameObject("Oscuridad_Global");
                Undo.RegisterCreatedObjectUndo(g, "Oscuridad");
                Light2D lg = g.AddComponent<Light2D>();
                lg.lightType = Light2D.LightType.Global;
            }
            Light2D global = g.GetComponent<Light2D>();
            if (global != null)
            {
                Undo.RecordObject(global, "Oscuridad");
                global.color = new Color(0.75f, 0.85f, 0.9f);
                global.intensity = 0.1f;
            }
            if (echo != null && echo.transform.Find("LuzDeEco") == null && echo.transform.Find(InEnglish("LuzDeEco")) == null)
            {
                GameObject l = new GameObject("LuzDeEco");
                Undo.RegisterCreatedObjectUndo(l, "Luz de Eco");
                l.transform.SetParent(echo.transform, false);
                l.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                Light2D le = l.AddComponent<Light2D>();
                le.lightType = Light2D.LightType.Point;
                le.color = new Color(1f, 0.97f, 0.92f);
                le.intensity = 1f;
                le.pointLightOuterRadius = 7f;
                le.pointLightInnerRadius = 2f;
                l.AddComponent<EcoLightVisual>();
            }
            EcoLightVisual lv = echo != null ? echo.GetComponentInChildren<EcoLightVisual>() : null;
            if (lv != null)
            {
                Undo.RecordObject(lv, "Luz de Eco");
                lv.intensity = 1.25f;
                lv.maxRadius = 7.5f;
            }
        }

        //--panel to read tablets, inside the game UI
        private static void CreateReadingPanel()
        {
            GameObject ui = Find("UI_Juego");
            if (ui == null) return;
            Transform old = ui.transform.Find("PanelLectura");
            if (old == null) old = ui.transform.Find(InEnglish("PanelLectura"));
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            GameObject layer = NewUIObject("PanelLectura", ui.transform);
            Undo.RegisterCreatedObjectUndo(layer, "Panel de lectura");
            Stretch(layer, 0f);
            AddImage(layer, null, DARK_LAYER, true);
            BackgroundWithCircles(layer.transform, 0.35f, false);
            CanvasGroup group = layer.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            TextMeshProUGUI label = MakeText(layer.transform, "Firma", "TABLILLA DE PIEDRA", 20f, GRAY, TextAlignmentOptions.Center);
            label.characterSpacing = SPACING;
            Place(label.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 300f), new Vector2(900f, 40f));

            GameObject line = NewUIObject("Linea", layer.transform);
            Place(line, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 262f), new Vector2(120f, 1f));
            AddImage(line, null, new Color(1f, 1f, 1f, 0.35f));

            TextMeshProUGUI body = MakeText(layer.transform, "Texto", "", 50f, WHITE, TextAlignmentOptions.Center, false, true);
            body.lineSpacing = 18f;
            Place(body.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 40f), new Vector2(1400f, 400f));

            GameObject row = NewUIObject("Simbolos", layer.transform);
            Place(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -250f), new Vector2(700f, 110f));
            UnityEngine.UI.Image[] icons = new UnityEngine.UI.Image[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject ic = NewUIObject("Simbolo" + (i + 1), row.transform);
                Place(ic, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(-240f + i * 160f, 0f), new Vector2(96f, 96f));
                icons[i] = AddImage(ic, null, Color.white);
                icons[i].preserveAspect = true;
            }

            TextMeshProUGUI foot = MakeText(layer.transform, "Pie", "CUALQUIER TECLA  —  CERRAR", 18f, DARK_GRAY, TextAlignmentOptions.Center);
            foot.characterSpacing = SPACING;
            Place(foot.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -390f), new Vector2(900f, 40f));

            ReadingPanel panel = layer.AddComponent<ReadingPanel>();
            panel.group = group;
            panel.title = label;
            panel.text = body;
            panel.symbols = icons;
            panel.foot = foot;
            panel.autoClose = 15f;
            EditorUtility.SetDirty(panel);
        }

        //--horizontal wall from x0 to x1
        private static void Wall(GameObject root, string itemName, float x0, float x1, float yBase,
                                 Order order, int wallOrder, System.Func<float, float, Vector2> L)
        {
            float width = x1 - x0;
            GameObject wall = Child(root, itemName, L((x0 + x1) / 2f, yBase + 1.5f));
            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, 3f);

            GameObject face = Child(wall, "Cara", new Vector2(0f, -0.5f));
            SpriteRenderer sc = Drawing(face, "px_pared_cara", order, wallOrder);
            sc.drawMode = SpriteDrawMode.Tiled;
            sc.size = new Vector2(width, 2f);

            GameObject cap = Child(wall, "Tope", new Vector2(0f, 1f));
            SpriteRenderer st = Drawing(cap, "px_pared_tope", order, wallOrder);
            st.drawMode = SpriteDrawMode.Tiled;
            st.size = new Vector2(width, 1f);
        }

        private static void Hint(GameObject root, string itemName, Vector2 local, Vector2 size, string text,
                                  bool onlyOnce = true, float duration = 0f)
        {
            GameObject go = Child(root, itemName, local);
            BoxCollider2D c = go.AddComponent<BoxCollider2D>();
            c.isTrigger = true;
            c.size = size;
            MessageZone zm = go.AddComponent<MessageZone>();
            zm.message = text;
            zm.onlyOnce = onlyOnce;
            zm.duration = duration;
        }

        //--walls and floor objects go right under Eco
        private static int WallOrder(Order order)
        {
            //--floor < walls < floor things
            int wall = order.objects - 2;
            foreach (TilemapRenderer r in Object.FindObjectsByType<TilemapRenderer>())
            {
                if (r.sortingLayerID != order.layer) continue;
                if (IsWall(r.gameObject))
                {
                    if (r.sortingOrder != wall) { Undo.RecordObject(r, "Orden de paredes"); r.sortingOrder = wall; }
                    continue;
                }
                if (r.sortingOrder >= wall)
                {
                    Undo.RecordObject(r, "Orden del suelo");
                    r.sortingOrder = wall - 1;
                }
            }
            return wall;
        }


        [MenuItem(MENU + "6. Crear paredes del mapa (colisión)", priority = 25)]
        public static void CreateWalls()
        {
            Tilemap ground = null;
            foreach (Tilemap t in Object.FindObjectsByType<Tilemap>())
                if (!IsWall(t.gameObject)) { ground = t; break; }
            if (ground == null)
            {
                EditorUtility.DisplayDialog("Repercusión", "No encontré el Tilemap del suelo en esta escena.", "OK");
                return;
            }

            Transform parent = ground.transform.parent;
            GameObject old = Find("Paredes_Colision");
            if (old != null) Undo.DestroyObjectImmediate(old);

            GameObject go = new GameObject("Paredes_Colision");
            Undo.RegisterCreatedObjectUndo(go, "Crear paredes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = ground.transform.localPosition;

            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.enabled = false;   //--invisible: only collides
            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            TilemapCollider2D tc = go.AddComponent<TilemapCollider2D>();
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            go.AddComponent<CompositeCollider2D>();

            Tile wall = WallTile();
            ground.CompressBounds();
            BoundsInt b = ground.cellBounds;
            List<Vector3Int> cells = new List<Vector3Int>();
            for (int x = b.xMin - 1; x <= b.xMax; x++)
            {
                for (int y = b.yMin - 1; y <= b.yMax; y++)
                {
                    Vector3Int p = new Vector3Int(x, y, 0);
                    if (ground.HasTile(p)) continue;
                    bool skirts = false;
                    for (int dx = -1; dx <= 1 && !skirts; dx++)
                        for (int dy = -1; dy <= 1 && !skirts; dy++)
                            if ((dx != 0 || dy != 0) && ground.HasTile(new Vector3Int(x + dx, y + dy, 0)))
                                skirts = true;
                    if (skirts) cells.Add(p);
                }
            }
            TileBase[] tiles = new TileBase[cells.Count];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = wall;
            tm.SetTiles(cells.ToArray(), tiles);

            //--wall art
            Prepare(false);
            Order order = CalculateOrder();
            int wallOrder = WallOrder(order);
            GameObject oldDrawing = Find("Paredes_Dibujo");
            if (oldDrawing != null) Undo.DestroyObjectImmediate(oldDrawing);
            GameObject drawing = new GameObject("Paredes_Dibujo");
            Undo.RegisterCreatedObjectUndo(drawing, "Dibujar paredes");
            drawing.transform.SetParent(parent, false);
            drawing.transform.localPosition = ground.transform.localPosition;
            Tilemap drawingMap = drawing.AddComponent<Tilemap>();
            TilemapRenderer drawingRenderer = drawing.AddComponent<TilemapRenderer>();
            drawingRenderer.sortingLayerID = order.layer;
            drawingRenderer.sortingOrder = wallOrder;

            Tile tHigh = DrawingTile("Pared_Alta", "px_pared_alta");
            Tile tLow = DrawingTile("Pared_Baja", "px_pared_baja");
            Tile tTop = DrawingTile("Pared_Tope", "px_pared_tope");
            List<Vector3Int> pos = new List<Vector3Int>();
            List<TileBase> tls = new List<TileBase>();
            for (int x = b.xMin - 2; x <= b.xMax + 1; x++)
            {
                for (int y = b.yMin - 2; y <= b.yMax + 3; y++)
                {
                    Vector3Int p = new Vector3Int(x, y, 0);
                    if (ground.HasTile(p)) continue;
                    TileBase t = null;
                    if (ground.HasTile(new Vector3Int(x, y - 1, 0))) t = tLow;
                    else if (ground.HasTile(new Vector3Int(x, y - 2, 0))) t = tHigh;
                    else
                    {
                        for (int dx = -1; dx <= 1 && t == null; dx++)
                            for (int dy = -3; dy <= 1 && t == null; dy++)
                                if (ground.HasTile(new Vector3Int(x + dx, y + dy, 0))) t = tTop;
                    }
                    if (t != null) { pos.Add(p); tls.Add(t); }
                }
            }
            drawingMap.SetTiles(pos.ToArray(), tls.ToArray());

            Selection.activeGameObject = go;
            TranslateScene(go.scene);
            EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("Repercusión: paredes creadas (" + cells.Count + " de colisión, " + pos.Count + " dibujadas).");
        }

        private static Tile DrawingTile(string itemName, string sprite)
        {
            string folder = EnsureFolder(Root() + "/Mundo", "Tiles");
            string route = folder + "/" + itemName + ".asset";
            Tile t = AssetDatabase.LoadAssetAtPath<Tile>(route);
            if (t == null)
            {
                t = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(t, route);
            }
            t.sprite = S(sprite);
            t.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(t);
            AssetDatabase.SaveAssets();
            return t;
        }

        private static Tile WallTile()
        {
            string folder = EnsureFolder(Root() + "/Mundo", "Tiles");
            string route = folder + "/ColisionPared.asset";
            Tile t = AssetDatabase.LoadAssetAtPath<Tile>(route);
            if (t == null)
            {
                t = ScriptableObject.CreateInstance<Tile>();
                t.sprite = S("mundo_peligro");
                t.colliderType = Tile.ColliderType.Grid;
                AssetDatabase.CreateAsset(t, route);
                AssetDatabase.SaveAssets();
            }
            return t;
        }


        private static Tilemap FindFloor()
        {
            foreach (Tilemap t in Object.FindObjectsByType<Tilemap>())
                if (!IsWall(t.gameObject)) return t;
            return null;
        }

        [MenuItem(MENU + "7. Suelo de un solo color", priority = 26)]
        public static void UnifyFloor()
        {
            Tilemap ground = FindFloor();
            if (ground == null) { EditorUtility.DisplayDialog("Repercusión", "No encontré el suelo.", "OK"); return; }

            ground.CompressBounds();
            BoundsInt b = ground.cellBounds;
            Dictionary<TileBase, int> count = new Dictionary<TileBase, int>();
            List<Vector3Int> cells = new List<Vector3Int>();
            foreach (Vector3Int p in b.allPositionsWithin)
            {
                TileBase t = ground.GetTile(p);
                if (t == null) continue;
                cells.Add(p);
                count[t] = count.TryGetValue(t, out int n) ? n + 1 : 1;
            }
            //--dark green brick
            TileBase chosen = count.Keys.FirstOrDefault(t => t.name == "mainlevbuild_773");
            if (chosen == null) chosen = count.OrderByDescending(kv => kv.Value).First().Key;

            Undo.RegisterCompleteObjectUndo(ground, "Suelo de un solo color");
            int changed = 0;
            foreach (Vector3Int p in cells)
            {
                if (ground.GetTile(p) == chosen && ground.GetColor(p) == Color.white) continue;
                ground.SetTile(p, chosen);
                ground.SetColor(p, Color.white);
                changed++;
            }
            TranslateScene(ground.gameObject.scene);
            EditorSceneManager.MarkSceneDirty(ground.gameObject.scene);
            Debug.Log("Repercusión: suelo unificado con " + chosen.name + " (" + changed + " casillas cambiadas).");
        }


        private struct RoomDeco
        {
            [FormerlySerializedAs("nombre")] public string itemName; public RectInt r; public bool puzzle;
            public RoomDeco(string n, int x0, int y0, int x1, int y1, bool p = false)
            { itemName = n; r = new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1); puzzle = p; }
        }

        private static RoomDeco[] Rooms()
        {
            //--rooms of the Demo map
            return new RoomDeco[]
            {
                new RoomDeco("Deco_Inicio", -14, -6, 15, 4),
                new RoomDeco("Deco_Izquierda", -36, 13, -19, 30),
                new RoomDeco("Deco_Sala1", -12, 38, 20, 50, true),
                new RoomDeco("Deco_Centro", 43, 5, 70, 17),
                new RoomDeco("Deco_ArribaCentro", 73, 46, 94, 58),
                new RoomDeco("Deco_ArribaPasillo", 57, 38, 72, 45),
                new RoomDeco("Deco_Abajo", 86, -19, 102, 1),
                new RoomDeco("Deco_Derecha", 136, 38, 163, 42),
                new RoomDeco("Deco_Fondo", 184, 31, 205, 40),
            };
        }

        [MenuItem(MENU + "8. Decorar salas", priority = 27)]
        public static void DecorateRooms()
        {
            Prepare(false);
            Order order = CalculateOrder();
            int wall = WallOrder(order);
            Tilemap ground = FindFloor();
            if (ground == null) return;

            GameObject old = Find("Decoracion");
            if (old != null) Undo.DestroyObjectImmediate(old);
            GameObject root = new GameObject("Decoracion");
            Undo.RegisterCreatedObjectUndo(root, "Decorar salas");

            RoomDeco[] rooms = Rooms();

            //--in room 1 nothing covers the riddle
            List<Vector2> free = new List<Vector2>
            {
                new Vector2(1.5f, 39.5f), new Vector2(19.5f, 42.5f), new Vector2(9.5f, 42.5f), new Vector2(-9f, 42.5f),
                new Vector2(12.5f, 39.5f), new Vector2(-10.5f, 39.5f), new Vector2(14.5f, 43f),
                new Vector2(-5.5f, 45.5f), new Vector2(-5.5f, 49f), new Vector2(17f, 40f)
            };

            for (int i = 0; i < rooms.Length; i++)
                Decorate(rooms[i], ground, root, order, wall, 17 + i * 31, free);

            Selection.activeGameObject = root;
            TranslateScene(root.scene);
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        private static void Decorate(RoomDeco room, Tilemap ground, GameObject root, Order order, int wall,
                                   int seed, List<Vector2> free)
        {
            System.Random rnd = new System.Random(seed);
            RectInt r = room.r;
            GameObject g = new GameObject(room.itemName);
            g.transform.SetParent(root.transform, false);
            List<Vector2> occupied = new List<Vector2>(room.puzzle ? free : new List<Vector2>());
            int floor = wall + 1;

            //--banners on the top wall
            int n = r.width >= 24 ? 3 : 2;
            for (int k = 1; k <= n; k++)
            {
                int cx = r.xMin + Mathf.RoundToInt(r.width * k / (n + 1f));
                int y = r.yMax - 1;
                while (y < r.yMax + 8 && ground.HasTile(new Vector3Int(cx, y + 1, 0))) y++;
                if (!ground.HasTile(new Vector3Int(cx, y, 0))) continue;
                if (ground.HasTile(new Vector3Int(cx, y + 2, 0))) continue;
                string spr = (k % 2 == 1) ? "px_deco_estandarte" : "px_deco_estandarte_chico";
                Sprite s = S(spr);
                if (s == null) continue;
                float height = s.bounds.size.y;
                Piece(g, "Estandarte", spr, new Vector2(cx + 0.5f, y + 1f + 1.4f - height / 2f), order, floor, false);
            }

            //--rug in the middle
            Rect rug = Rect.zero;
            if (!room.puzzle && r.width >= 12 && r.height >= 8)
            {
                string spr = r.height > r.width ? "px_deco_alfombra_v" : "px_deco_alfombra";
                Vector2 c = new Vector2(r.xMin + r.width / 2f, r.yMin + r.height / 2f);
                Piece(g, "Alfombra", spr, c, order, floor, false);
                Sprite s = S(spr);
                if (s != null) rug = new Rect(c - (Vector2)s.bounds.extents, s.bounds.size);
            }

            //--candelabras with light on the top corners
            if (!room.puzzle)
            {
                foreach (float x in new[] { r.xMin + 1.2f, r.xMax - 1.2f })
                {
                    Vector2 p = new Vector2(x, r.yMax - 0.2f);
                    if (!ground.HasTile(Vector3Int.FloorToInt(new Vector3(p.x, p.y - 1f, 0)))) continue;
                    Sprite[] frames = SpritesRF("lightA");
                    GameObject cand;
                    if (frames.Length > 0)
                    {
                        cand = new GameObject("Candelabro");
                        cand.transform.SetParent(g.transform, false);
                        cand.transform.position = new Vector3(p.x, p.y + 1f, 0f);
                        SpriteRenderer sr = cand.AddComponent<SpriteRenderer>();
                        sr.sprite = frames[0];
                        sr.sortingLayerID = order.layer;
                        sr.sortingOrder = order.objects;
                        Animate(cand, sr, frames, new Vector2(0f, 0.9f), 0.85f, 3.4f);
                    }
                    else
                    {
                        cand = Piece(g, "Candelabro", "px_deco_candelabro", p, order, order.objects, false);
                        AddLight(cand, "Luz", new Vector2(0f, 0.7f), new Color(1f, 0.8f, 0.55f), 0.8f, 3.2f);
                    }
                    occupied.Add(p);
                }
            }

            //--loose things
            string[] floorBased = { "px_deco_libros" };
            string[] standing = { "px_deco_jarrones", "px_deco_jarron", "px_deco_barril", "px_deco_cubeta" };
            int amount = Mathf.Clamp(r.width * r.height / 45, 3, 9);
            int attempts = 0, placed = 0;
            while (placed < amount && attempts++ < 200)
            {
                //--stuck to the edges, out of the way
                bool stuckX = rnd.NextDouble() < 0.5;
                float x = stuckX ? (rnd.NextDouble() < 0.5 ? r.xMin + 1f : r.xMax - 0.5f)
                                  : r.xMin + 1f + (float)rnd.NextDouble() * (r.width - 2f);
                float y = stuckX ? r.yMin + 1f + (float)rnd.NextDouble() * (r.height - 2f)
                                  : (rnd.NextDouble() < 0.5 ? r.yMin + 1f : r.yMax - 0.3f);
                Vector2 p = new Vector2(x, y);
                if (!ground.HasTile(Vector3Int.FloorToInt(new Vector3(p.x, p.y, 0)))) continue;
                if (rug.width > 0 && rug.Contains(p)) continue;
                if (room.puzzle && p.y > 43.5f && p.y < 47.5f) continue;   //--the wall that splits room 1
                if (occupied.Any(o => Vector2.Distance(o, p) < 2.6f)) continue;

                bool floor2 = rnd.NextDouble() < 0.25;
                string spr = floor2 ? floorBased[rnd.Next(floorBased.Length)] : standing[rnd.Next(standing.Length)];
                Piece(g, "Deco", spr, p, order, floor2 ? floor : order.objects, rnd.NextDouble() < 0.5);
                occupied.Add(p);
                placed++;
            }
        }

        private static GameObject Piece(GameObject parent, string itemName, string sprite, Vector2 world,
                                        Order order, int orderInLayer, bool flip)
        {
            GameObject go = new GameObject(itemName);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = new Vector3(world.x, world.y, 0f);
            SpriteRenderer sr = Drawing(go, sprite, order, orderInLayer);
            sr.flipX = flip;
            return go;
        }

        //--animation frames from RF Castle pack
        private static Sprite[] SpritesRF(string itemName)
        {
            List<Sprite> list = new List<Sprite>();
            for (int i = 1; i <= 3; i++)
            {
                string route = "Assets/Paquetes/RF Castle/Animated/" + itemName + "0" + i + ".png";
                Sprite sp = AssetDatabase.LoadAllAssetsAtPath(route).OfType<Sprite>().FirstOrDefault();
                if (sp != null) list.Add(sp);
            }
            return list.ToArray();
        }

        private static void Animate(GameObject go, SpriteRenderer sr, Sprite[] frames, Vector2 localLight, float intensity, float radio)
        {
            GameObject lightGO = AddLight(go, "Luz", localLight, new Color(1f, 0.78f, 0.5f), intensity, radio);
            BrazierFlicker f = go.AddComponent<BrazierFlicker>();
            f.render = sr;
            f.frames = frames;
            f.framesPerSecond = 7f;
            f.lamp = lightGO.GetComponent<Light2D>();
            f.radioBase = radio;
            f.baseIntensity = intensity;
        }


        [MenuItem(MENU + "9. Decorar pasillos (antorchas)", priority = 28)]
        public static void DecorateCorridors()
        {
            Prepare(false);
            Order order = CalculateOrder();
            int wall = WallOrder(order);
            Tilemap ground = FindFloor();
            if (ground == null) return;
            Sprite[] torch = SpritesRF("lightB");
            if (torch.Length == 0)
            {
                EditorUtility.DisplayDialog("Repercusión", "No encontré las antorchas en Assets/Paquetes/RF Castle/Animated (lightB01..03).", "OK");
                return;
            }

            GameObject old = Find("Decoracion_Pasillos");
            if (old != null) Undo.DestroyObjectImmediate(old);
            GameObject root = new GameObject("Decoracion_Pasillos");
            Undo.RegisterCreatedObjectUndo(root, "Decorar pasillos");

            RoomDeco[] rooms = Rooms();
            System.Func<int, int, bool> F = (x, y) => ground.HasTile(new Vector3Int(x, y, 0));
            System.Func<int, int, bool> InRoom = (x, y) =>
            {
                foreach (RoomDeco sd in rooms)
                    if (x >= sd.r.xMin - 1 && x < sd.r.xMax + 1 && y >= sd.r.yMin - 1 && y < sd.r.yMax + 1) return true;
                return false;
            };

            ground.CompressBounds();
            BoundsInt b = ground.cellBounds;
            int torches = 0, banners = 0;
            for (int x = b.xMin; x < b.xMax; x++)
            {
                for (int y = b.yMin; y < b.yMax; y++)
                {
                    if (!F(x, y) || InRoom(x, y)) continue;

                    //--top wall
                    if (!F(x, y + 1) && !F(x, y + 2) && F(x - 1, y) && F(x + 1, y))
                    {
                        int m = ((x % 8) + 8) % 8;
                        if (m == 0)
                        {
                            Torch(root, torch, new Vector2(x + 0.5f, y + 2.1f), false, order, wall + 1);
                            torches++;
                        }
                        else if (m == 4)
                        {
                            Sprite s = S("px_deco_estandarte_chico");
                            if (s != null)
                            {
                                Piece(root, "Estandarte", "px_deco_estandarte_chico",
                                      new Vector2(x + 0.5f, y + 1f + 1.4f - s.bounds.size.y / 2f), order, wall + 1, false);
                                banners++;
                            }
                        }
                    }

                    //--side walls
                    bool left = !F(x - 1, y) && F(x + 1, y);
                    bool right = !F(x + 1, y) && F(x - 1, y);
                    if ((left || right) && (((y % 7) + 7) % 7 == 3) && F(x, y - 1) && F(x, y + 1))
                    {
                        float px = left ? x - 0.05f : x + 1.05f;
                        Torch(root, torch, new Vector2(px, y + 0.8f), right, order, wall + 1);
                        torches++;
                    }
                }
            }

            Selection.activeGameObject = root;
            TranslateScene(root.scene);
            EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("Repercusión: pasillos decorados (" + torches + " antorchas, " + banners + " estandartes).");
        }

        private static void Torch(GameObject parent, Sprite[] frames, Vector2 world, bool flip, Order order, int orderInLayer)
        {
            GameObject go = new GameObject("Antorcha");
            go.transform.SetParent(parent.transform, false);
            go.transform.position = new Vector3(world.x, world.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.flipX = flip;
            sr.sortingLayerID = order.layer;
            sr.sortingOrder = orderInLayer;
            Animate(go, sr, frames, new Vector2(0f, 0.3f), 0.9f, 3.6f);
        }


        private static readonly Dictionary<string, string> ENGLISH = new Dictionary<string, string>
        {
            //--game scene
            { "Sala1_ElPrimerEco", "Room1_FirstEcho" }, { "Sala2_LaInseguridad", "Room2_Insecurity" }, { "Sala3_ElFracaso", "Room3_Failure" }, { "Sala4_LaPersecucion", "Room4_Chase" }, { "Brasero_Inicio", "Brazier_Start" }, { "PuntoInicio", "StartPoint" }, { "PuntoCentro", "CenterPoint" },
            { "Muro_Izquierdo", "Wall_Left" }, { "Muro_Derecho", "Wall_Right" }, { "Cara", "Face" }, { "Tope", "Top" },
            { "Oscuridad", "Darkness" }, { "Oscuridad_Global", "GlobalDarkness" }, { "LuzDeEco", "EcoLight" },
            { "Brasero", "Brazier" }, { "Brasero_Entrada", "Brazier_Entrance" }, { "Brasero_Reja", "Brazier_Gate" },
            { "Placa", "PressurePlate" }, { "Placa_Sombra_Centro", "Plate_Shadow_Center" },
            { "Placa_Sombra_Esquina", "Plate_Shadow_Corner" }, { "Placa_Fuego_Entrada", "Plate_Fire_Entrance" },
            { "Placa_Fuego_Reja", "Plate_Fire_Gate" },
            { "Losa_Reloj", "Slab_Hourglass" }, { "Losa_Luna", "Slab_Moon" }, { "Losa_Ojo", "Slab_Eye" },
            { "Losa_Llama", "Slab_Flame" },
            { "Musica", "Music" }, { "Sonidos", "SoundEffects" }, { "Brillo", "Glow" }, { "Luz", "Light" },
            { "Reja", "Gate" }, { "Puerta", "Door" }, { "PuertaSalida", "ExitDoor" }, { "Llave", "Key" },
            { "Inscripcion", "Inscription" }, { "Marcador", "Marker" }, { "Aviso", "Prompt" },
            { "PanelLectura", "ReadingPanel" }, { "Simbolos", "Symbols" }, { "Simbolo", "Symbol" }, { "Leer_Inscripcion", "Read_Inscription" },
            { "Pista", "Hint" }, { "Pista_Entrada", "Hint_Entrance" }, { "Pista_Reja", "Hint_Gate" },
            { "ZonaPeligro", "DangerZone" }, { "PruebaLuz", "LightTest" }, { "Pocion", "Potion" },
            { "Paredes_Colision", "Walls_Collision" }, { "Paredes_Dibujo", "Walls_Art" },
            { "Decoracion", "RoomDecor" }, { "Decoracion_Pasillos", "CorridorDecor" },
            { "Deco_Inicio", "Decor_Start" }, { "Deco_Izquierda", "Decor_Left" }, { "Deco_Sala1", "Decor_Room1" },
            { "Deco_Centro", "Decor_Center" }, { "Deco_ArribaCentro", "Decor_TopCenter" },
            { "Deco_ArribaPasillo", "Decor_TopHall" }, { "Deco_Abajo", "Decor_Bottom" },
            { "Deco_Derecha", "Decor_Right" }, { "Deco_Fondo", "Decor_Far" },
            { "Deco", "Prop" }, { "Alfombra", "Rug" }, { "Estandarte", "Banner" }, { "Candelabro", "Candelabra" },
            { "Antorcha", "Torch" },
            //--UI
            { "UI_MenuPrincipal", "UI_MainMenu" }, { "UI_Juego", "UI_Game" },
            { "Firma", "Credit" }, { "Titulo", "Title" }, { "Lema", "Tagline" }, { "Pie", "Footer" },
            { "Botones", "Buttons" }, { "ComoJugar", "HowToPlay" }, { "Contenido", "Content" },
            { "Controles", "Controls" }, { "Objetivo", "Goal" }, { "Fondo", "Background" },
            { "FondoCirculos", "CirclesBackground" }, { "FondoBarra", "BarBackground" }, { "Relleno", "Fill" },
            { "Barra", "Bar" }, { "Onda", "Ring" }, { "Ondas", "Rings" }, { "Imagen", "Image" },
            { "Texto", "Text" }, { "Numero", "Number" }, { "Linea", "Line" },
            { "LineaArriba", "LineTop" }, { "LineaAbajo", "LineBottom" }, { "Mensaje", "Message" },
            { "Iconos", "Icons" }, { "EtiquetaLuz", "LightLabel" }, { "EtiquetaLlaves", "KeysLabel" },
            { "PanelEcos", "EchoesPanel" }, { "TextoEcos", "EchoesText" }, { "Pausa", "Pause" },
            { "PistaPausa", "PauseHint" }, { "Version", "Version" },
            { "OpcionJugar", "Option_Play" }, { "OpcionComoJugar", "Option_HowToPlay" },
            { "OpcionSalir", "Option_Quit" }, { "OpcionVolver", "Option_Back" },
            { "OpcionContinuar", "Option_Resume" }, { "OpcionReiniciarSala", "Option_RestartRoom" },
            { "OpcionMenu", "Option_MainMenu" },
        };

        private static string InEnglish(string itemName)
        {
            if (string.IsNullOrEmpty(itemName)) return itemName;
            if (ENGLISH.TryGetValue(itemName, out string en)) return en;
            //--"Llave1" -> "Key1", "Barra3" -> "Bar3"
            System.Text.RegularExpressions.Match m =
                System.Text.RegularExpressions.Regex.Match(itemName, @"^(.*?)(\d+)$");
            if (m.Success && ENGLISH.TryGetValue(m.Groups[1].Value, out string english2)) return english2 + m.Groups[2].Value;
            return itemName;
        }

        //--finds an object by its spanish or english name
        private static GameObject Find(string itemName)
        {
            GameObject go = GameObject.Find(itemName);
            return go != null ? go : GameObject.Find(InEnglish(itemName));
        }

        private static bool IsWall(GameObject go)
        {
            return go.name.StartsWith("Paredes_") || go.name.StartsWith("Walls_");
        }

        private static void TranslateScene(Scene scene)
        {
            if (!scene.IsValid()) return;
            foreach (GameObject root in scene.GetRootGameObjects()) Translate(root.transform);
        }

        private static void Translate(Transform t)
        {
            string en = InEnglish(t.gameObject.name);
            if (en != t.gameObject.name)
            {
                Undo.RecordObject(t.gameObject, "Nombre en inglés");
                t.gameObject.name = en;
            }
            foreach (Transform child in t) Translate(child);
        }

        //--translates and saves all Build scenes
        [MenuItem(MENU + "10. Nombres en inglés (todas las escenas)", priority = 29)]
        public static void TranslateAllScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string open = SceneManager.GetActiveScene().path;
            int n = 0;
            foreach (EditorBuildSettingsScene e in EditorBuildSettings.scenes)
            {
                if (string.IsNullOrEmpty(e.path) || !File.Exists(e.path)) continue;
                Scene scene = EditorSceneManager.OpenScene(e.path, OpenSceneMode.Single);
                TranslateScene(scene);
                EditorSceneManager.SaveScene(scene);
                n++;
            }
            if (!string.IsNullOrEmpty(open)) EditorSceneManager.OpenScene(open, OpenSceneMode.Single);
            Debug.Log("Repercusión: nombres en inglés en " + n + " escenas.");
        }

        //--replaces old R key texts with the key
        [MenuItem(MENU + "11. Textos de la tecla E (todas las escenas)", priority = 30)]
        public static void PromptTextsE()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string open = SceneManager.GetActiveScene().path;
            Dictionary<string, string> changes = new Dictionary<string, string>
            {
                { "R  —  NUEVO INTENTO", "E  —  DEJAR ECO" },
                { "<color=#F5F5F5>R</color><pos=300>Nuevo intento: tu intento anterior se queda como un eco",
                  "<color=#F5F5F5>E</color><pos=300>Dejar un eco: una copia de ti se queda donde estás" },
            };
            int n = 0;
            foreach (EditorBuildSettingsScene e in EditorBuildSettings.scenes)
            {
                if (string.IsNullOrEmpty(e.path) || !File.Exists(e.path)) continue;
                Scene scene = EditorSceneManager.OpenScene(e.path, OpenSceneMode.Single);
                bool change = false;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        string newText = t.text;
                        foreach (KeyValuePair<string, string> kv in changes) newText = newText.Replace(kv.Key, kv.Value);
                        if (newText == t.text) continue;
                        Undo.RecordObject(t, "Texto tecla E");
                        t.text = newText;
                        EditorUtility.SetDirty(t);
                        change = true;
                        n++;
                    }
                    foreach (RoomGuide g in root.GetComponentsInChildren<RoomGuide>(true))
                    {
                        if (!g.onGoodPlate.Contains("Presiona R")) continue;
                        g.onGoodPlate = g.onGoodPlate.Replace("Presiona R", "Presiona E");
                        EditorUtility.SetDirty(g);
                        change = true;
                        n++;
                    }
                }
                if (change) EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(open)) EditorSceneManager.OpenScene(open, OpenSceneMode.Single);
            Debug.Log("Repercusión: " + n + " textos cambiados a la tecla E.");
        }


        private static AudioClip Audio(string itemName)
        {
            AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(Root() + "/Audio/" + itemName + ".wav");
            if (c == null) Debug.LogWarning("Repercusión: no encontré el audio " + itemName);
            return c;
        }

        private static void SetupAudio()
        {
            foreach (string id in AssetDatabase.FindAssets("t:AudioClip", new[] { Root() + "/Audio" }))
            {
                string route = AssetDatabase.GUIDToAssetPath(id);
                AudioImporter ai = AssetImporter.GetAtPath(route) as AudioImporter;
                if (ai == null) continue;
                bool music = Path.GetFileName(route).StartsWith("musica_");
                AudioImporterSampleSettings st = ai.defaultSampleSettings;
                AudioClipLoadType charge = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                if (st.loadType == charge && ai.forceToMono) continue;
                st.loadType = charge;
                st.compressionFormat = AudioCompressionFormat.Vorbis;
                st.quality = music ? 0.6f : 0.8f;
                ai.defaultSampleSettings = st;
                ai.forceToMono = true;
                ai.SaveAndReimport();
            }
        }

        [MenuItem(MENU + "12. Música y sonidos (todas las escenas)", priority = 31)]
        public static void PutAudio()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SetupAudio();
            string open = SceneManager.GetActiveScene().path;

            foreach (EditorBuildSettingsScene e in EditorBuildSettings.scenes)
            {
                if (string.IsNullOrEmpty(e.path) || !File.Exists(e.path)) continue;
                Scene scene = EditorSceneManager.OpenScene(e.path, OpenSceneMode.Single);
                bool isGame = Object.FindAnyObjectByType<GameManager>() != null;

                //--music
                GameObject m = Find("Musica");
                if (m == null) { m = new GameObject("Musica"); Undo.RegisterCreatedObjectUndo(m, "Música"); }
                BackgroundMusic mf = m.GetComponent<BackgroundMusic>();
                if (mf == null) mf = m.AddComponent<BackgroundMusic>();
                mf.music = Audio(isGame ? "musica_calabozo" : "musica_menu");
                mf.volume = isGame ? 0.45f : 0.5f;
                EditorUtility.SetDirty(mf);

                if (isGame)
                {
                    //--effects
                    GameObject sj = Find("Sonidos");
                    if (sj == null) { sj = new GameObject("Sonidos"); Undo.RegisterCreatedObjectUndo(sj, "Sonidos"); }
                    GameSounds s = sj.GetComponent<GameSounds>();
                    if (s == null) s = sj.AddComponent<GameSounds>();
                    s.echo = Audio("sfx_eco");
                    s.tile = Audio("sfx_losa");
                    s.gate = Audio("sfx_reja");
                    s.key = Audio("sfx_llave");
                    s.trap = Audio("sfx_trampa");
                    EditorUtility.SetDirty(s);

                    //--Eco steps
                    GameObject echo = FindEcho();
                    if (echo != null)
                    {
                        Footsteps p = echo.GetComponent<Footsteps>();
                        if (p == null) p = Undo.AddComponent<Footsteps>(echo);
                        p.steps = new[] { Audio("sfx_paso_1"), Audio("sfx_paso_2"), Audio("sfx_paso_3"), Audio("sfx_paso_4") };
                        EditorUtility.SetDirty(p);
                    }
                }

                TranslateScene(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(open)) EditorSceneManager.OpenScene(open, OpenSceneMode.Single);
            Debug.Log("Repercusión: música y sonidos listos.");
        }

        //--exit door in the center room
        [MenuItem(MENU + "5b. Puerta de salida en el cuarto del centro", priority = 24)]
        public static void CenterExitDoor()
        {
            Prepare(false);
            Order order = CalculateOrder();
            int wallOrder = WallOrder(order);

            GameObject old = Find("PuertaSalida");
            if (old != null) Undo.DestroyObjectImmediate(old);

            GameObject go = new GameObject("PuertaSalida");
            Undo.RegisterCreatedObjectUndo(go, "Puerta de salida");
            go.transform.position = new Vector3(56.5f, 10f, 0f);
            go.transform.localScale = new Vector3(1.4f, 1.4f, 1f);

            SpriteRenderer sr = Drawing(go, "px_puerta_cerrada", order, order.objects);
            sr.color = new Color(1f, 0.85f, 0.55f);
            BoxCollider2D block = go.AddComponent<BoxCollider2D>();
            block.offset = new Vector2(0f, -1.1f);
            block.size = new Vector2(3f, 0.8f);
            BoxCollider2D zone = go.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.offset = new Vector2(0f, -1.6f);
            zone.size = new Vector2(3.6f, 2.4f);

            ExitDoor ps = go.AddComponent<ExitDoor>();
            ps.block = block;
            ps.visual = sr;
            ps.openSprite = S("px_puerta_abierta");
            ps.openColor = Color.white;
            ps.finalMessage = "Eco cruzó la puerta. Escapó del calabozo… por ahora.\nFin de la demo";
            ps.sceneOnFinish = "MenuPrincipal";
            ps.delayBeforeLoad = 4f;

            AddLight(go, "Luz", new Vector2(0f, 0f), new Color(1f, 0.85f, 0.55f), 1.2f, 5f);

            //--decor stuck to the door gets in the way
            foreach (SpriteRenderer other in Object.FindObjectsByType<SpriteRenderer>())
            {
                if (other == null || other.gameObject == go) continue;
                if (other.transform.parent == null || !other.transform.parent.name.StartsWith("Decor_Center")) continue;
                if (other.name == "Rug" || other.name == "Alfombra") continue;   //--rug stays under the door
                if (Vector2.Distance(other.transform.position, go.transform.position) < 4f)
                    Undo.DestroyObjectImmediate(other.gameObject);
            }

            Selection.activeGameObject = go;
            TranslateScene(go.scene);
            EditorSceneManager.MarkSceneDirty(go.scene);
        }


        [MenuItem(MENU + "4. Crear peligro, brasero y poción de prueba", priority = 23)]
        public static void CreateDangerAndLight()
        {
            Prepare(false);
            Order order = CalculateOrder();
            Vector3 center = ViewPosition();

            GameObject root = new GameObject("PruebaLuz");
            Undo.RegisterCreatedObjectUndo(root, "Crear prueba de luz");
            root.transform.position = center;

            GameObject danger = Child(root, "ZonaPeligro", new Vector2(-2.5f, 0f));
            Drawing(danger, "mundo_peligro", order, order.ground);
            danger.transform.localScale = new Vector3(2f, 2f, 1f);
            BoxCollider2D pc = danger.AddComponent<BoxCollider2D>();
            pc.isTrigger = true;
            pc.size = Vector2.one;
            danger.AddComponent<DangerZone>();

            GameObject brazier = Child(root, "Brasero", new Vector2(1f, 0f));
            Drawing(brazier, "mundo_brasero", order, order.objects);
            CircleCollider2D bc = brazier.AddComponent<CircleCollider2D>();
            bc.isTrigger = true;
            bc.radius = 1.4f;
            LightSource fb = brazier.AddComponent<LightSource>();
            fb.kind = LightSource.Kind.Brazier;

            GameObject potion = Child(root, "Pocion", new Vector2(3f, 0f));
            Drawing(potion, "mundo_pocion", order, order.objects);
            potion.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            CircleCollider2D poc = potion.AddComponent<CircleCollider2D>();
            poc.isTrigger = true;
            poc.radius = 0.45f;
            LightSource fp = potion.AddComponent<LightSource>();
            fp.kind = LightSource.Kind.Potion;

            Selection.activeGameObject = root;
            TranslateScene(root.scene);
            EditorSceneManager.MarkSceneDirty(root.scene);
        }


        [MenuItem(MENU + "5. Crear puerta de salida (centro)", priority = 24)]
        public static void CreateExitDoor()
        {
            Prepare(false);
            Order order = CalculateOrder();

            GameObject go = new GameObject("PuertaSalida");
            Undo.RegisterCreatedObjectUndo(go, "Crear puerta de salida");
            go.transform.position = ViewPosition();
            go.transform.rotation = Quaternion.Euler(0f, 0f, 90f);   //--horizontal, 3 tiles wide

            SpriteRenderer sr = Drawing(go, "mundo_puerta_cerrada", order, order.objects);
            sr.color = new Color32(255, 200, 87, 255);
            BoxCollider2D block = go.AddComponent<BoxCollider2D>();
            block.size = new Vector2(0.8f, 3f);
            BoxCollider2D zone = go.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(2.6f, 3.4f);

            ExitDoor ps = go.AddComponent<ExitDoor>();
            ps.block = block;
            ps.visual = sr;
            ps.openSprite = S("mundo_puerta_abierta");
            ps.openColor = Color.white;

            Selection.activeGameObject = go;
            TranslateScene(go.scene);
            EditorSceneManager.MarkSceneDirty(go.scene);
        }


        private static TMP_FontAsset CreateSource(string subfolder)
        {
            string folder = Root() + "/UI/Fuentes/" + subfolder;
            if (!AssetDatabase.IsValidFolder(folder)) return null;

            foreach (string id in AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { folder }))
            {
                TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(id));
                if (existing != null) return existing;
            }

            //--first time: makes the TextMeshPro font from
            foreach (string id in AssetDatabase.FindAssets("t:Font", new[] { folder }))
            {
                string route = AssetDatabase.GUIDToAssetPath(id);
                Font ttf = AssetDatabase.LoadAssetAtPath<Font>(route);
                if (ttf == null) continue;

                TMP_FontAsset newOne = TMP_FontAsset.CreateFontAsset(ttf);
                if (newOne == null) continue;
                newOne.name = Path.GetFileNameWithoutExtension(route) + " SDF";
                AssetDatabase.CreateAsset(newOne, folder + "/" + newOne.name + ".asset");
                if (newOne.atlasTextures != null && newOne.atlasTextures.Length > 0 && newOne.atlasTextures[0] != null)
                {
                    newOne.atlasTextures[0].name = newOne.name + " Atlas";
                    AssetDatabase.AddObjectToAsset(newOne.atlasTextures[0], newOne);
                }
                if (newOne.material != null)
                {
                    newOne.material.name = newOne.name + " Material";
                    AssetDatabase.AddObjectToAsset(newOne.material, newOne);
                }
                AssetDatabase.SaveAssets();
                return newOne;
            }
            return null;
        }


        private static void CreateCamera()
        {
            GameObject camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGO.tag = "MainCamera";
            camGO.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGO.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BACKGROUND;
        }

        //--black background with circles on the right and waves
        private static void BackgroundWithCircles(Transform parent, float opacity, bool withWaves)
        {
            GameObject background = NewUIObject("FondoCirculos", parent);
            Stretch(background, 0f);
            AddImage(background, S("ui_fondo_menu"), new Color(1f, 1f, 1f, opacity));

            if (!withWaves) return;
            GameObject waves = NewUIObject("Ondas", parent);
            Place(waves, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(480f, -60f), new Vector2(10f, 10f));
            UnityEngine.UI.Image[] rings = new UnityEngine.UI.Image[3];
            for (int i = 0; i < rings.Length; i++)
            {
                GameObject a = NewUIObject("Onda" + (i + 1), waves.transform);
                Place(a, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        Vector2.zero, new Vector2(40f, 40f));
                rings[i] = AddImage(a, S("ui_anillo"), new Color(1f, 1f, 1f, 0f));
            }
            EchoWaves o = waves.AddComponent<EchoWaves>();
            o.rings = rings;
            o.maxAlpha = 0.3f * opacity;
            EditorUtility.SetDirty(o);
        }

        //--text anchored top left
        private static TextMeshProUGUI TopLeftText(Transform parent, string itemName, string text, float size, Color color,
                                                      float x, float y, float width, float height, float spacing,
                                                      bool title = false)
        {
            TextMeshProUGUI t = MakeText(parent, itemName, text, size, color, TextAlignmentOptions.TopLeft, false, title);
            Place(t.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(x, -y), new Vector2(width, height));
            t.characterSpacing = spacing;
            return t;
        }

        //--small footer text on the left
        private static TextMeshProUGUI BottomText(Transform parent, string itemName, string text, float size, Color color, bool left)
        {
            TextMeshProUGUI t = MakeText(parent, itemName, text, size, color,
                                      left ? TextAlignmentOptions.BottomLeft : TextAlignmentOptions.BottomRight);
            Vector2 anchor = left ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
            Place(t.gameObject, anchor, anchor, anchor, new Vector2(left ? MARGIN : -MARGIN, 64f), new Vector2(1000f, 30f));
            t.characterSpacing = SPACING;
            return t;
        }

        //--menu option
        private static UnityEngine.UI.Button Option(Transform parent, string itemName, string number, string text, float y)
        {
            GameObject go = NewUIObject(itemName, parent);
            Place(go, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(MARGIN, -y), new Vector2(900f, 64f));
            UnityEngine.UI.Image zone = AddImage(go, null, new Color(0f, 0f, 0f, 0f), true);

            UnityEngine.UI.Button b = go.AddComponent<UnityEngine.UI.Button>();
            b.targetGraphic = zone;
            b.transition = UnityEngine.UI.Selectable.Transition.None;

            TextMeshProUGUI num = MakeText(go.transform, "Numero", number, 18f, DARK_GRAY, TextAlignmentOptions.Left);
            Place(num.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, new Vector2(60f, 40f));
            num.characterSpacing = 12f;

            GameObject line = NewUIObject("Linea", go.transform);
            Place(line, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(66f, 0f), new Vector2(84f, 2f));
            AddImage(line, null, WHITE);
            line.transform.localScale = new Vector3(0f, 1f, 1f);

            TextMeshProUGUI label = MakeText(go.transform, "Texto", text, 32f, GRAY, TextAlignmentOptions.Left);
            Place(label.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(90f, 0f), new Vector2(760f, 50f));
            label.characterSpacing = 18f;

            MenuOption option = go.AddComponent<MenuOption>();
            option.number = num;
            option.text = label;
            option.line = (RectTransform)line.transform;
            EditorUtility.SetDirty(option);
            return b;
        }

        private static GameObject CreateCanvas(string itemName, int order)
        {
            GameObject go = new GameObject(itemName, typeof(RectTransform), typeof(Canvas),
                                           typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            go.layer = 5;
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;

            UnityEngine.UI.CanvasScaler cs = go.GetComponent<UnityEngine.UI.CanvasScaler>();
            cs.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 0.5f;

            Undo.RegisterCreatedObjectUndo(go, "Crear " + itemName);
            return go;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
#if ENABLE_INPUT_SYSTEM
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem),
                                           typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
#else
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
            Undo.RegisterCreatedObjectUndo(eventSystem, "Crear EventSystem");
        }

        private static GameObject NewUIObject(string itemName, Transform parent)
        {
            GameObject go = new GameObject(itemName, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Place(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                    Vector2 position, Vector2 size)
        {
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        private static void Stretch(GameObject go, float margin)
        {
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
        }

        private static UnityEngine.UI.Image AddImage(GameObject go, Sprite sprite, Color color, bool takesClicks = false)
        {
            UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = takesClicks;
            if (sprite != null && sprite.border.sqrMagnitude > 0f) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        private static TextMeshProUGUI MakeText(Transform parent, string itemName, string text, float size, Color color,
                                             TextAlignmentOptions alignment, bool bold = false, bool title = false)
        {
            GameObject go = NewUIObject(itemName, parent);
            TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset source = CreateSource(title ? "Titulo" : "Mono");
            if (source != null) t.font = source;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            t.raycastTarget = false;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }


        private struct Order
        {
            [FormerlySerializedAs("capa")] public int layer;   //--sorting layer
            [FormerlySerializedAs("suelo")] public int ground;   //--things on the floor
            [FormerlySerializedAs("objetos")] public int objects;   //--"standing" things
        }

        //--finds Eco and floor draw order
        private static Order CalculateOrder()
        {
            Order o = new Order { layer = 0, ground = 0, objects = 0 };
            GameObject echo = FindEcho();
            SpriteRenderer echoSr = echo != null ? echo.GetComponentInChildren<SpriteRenderer>() : null;
            if (echoSr == null) return o;

            o.layer = echoSr.sortingLayerID;
            o.objects = echoSr.sortingOrder;

            int floor = int.MinValue;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>())
            {
                if (r == null || r.transform.IsChildOf(echo.transform)) continue;
                if (r.sortingLayerID != o.layer) continue;
                if (r.sortingOrder < o.objects && r.sortingOrder > floor) floor = r.sortingOrder;
            }
            //--if nothing is under Eco, floor shares her order
            o.ground = floor == int.MinValue ? o.objects : Mathf.Min(floor + 1, o.objects);
            return o;
        }

        private static SpriteRenderer Drawing(GameObject go, string sprite, Order order, int orderInLayer)
        {
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = S(sprite);
            sr.sortingLayerID = order.layer;
            sr.sortingOrder = orderInLayer;
            return sr;
        }

        private static GameObject Child(GameObject parent, string itemName, Vector2 local)
        {
            GameObject go = new GameObject(itemName);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = new Vector3(local.x, local.y, 0f);
            return go;
        }

        private static Vector3 ViewPosition()
        {
            SceneView view = SceneView.lastActiveSceneView;
            Vector3 p = view != null ? view.pivot : Vector3.zero;
            return new Vector3(Mathf.Round(p.x * 2f) / 2f, Mathf.Round(p.y * 2f) / 2f, 0f);
        }


        private static string EnsureFolder(string parent, string itemName)
        {
            string route = parent + "/" + itemName;
            if (!AssetDatabase.IsValidFolder(route)) AssetDatabase.CreateFolder(parent, itemName);
            return route;
        }

        private const int MENU_SCENE = 0, INTRO_SCENE = 1, GAME_SCENE_NAME = 2;

        //--Build list order
        private static void AddToBuild(string route, int kind)
        {
            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == route);
            EditorBuildSettingsScene newOne = new EditorBuildSettingsScene(route, true);

            int pos = 0;
            if (kind >= INTRO_SCENE && list.Count > pos && list[pos].path.EndsWith("/MenuPrincipal.unity")) pos++;
            if (kind >= GAME_SCENE_NAME && list.Count > pos && list[pos].path.EndsWith("/Intro.unity")) pos++;
            list.Insert(Mathf.Min(pos, list.Count), newOne);
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static Sprite Art(string route, float ppu)
        {
            TextureImporter ti = AssetImporter.GetAtPath(route) as TextureImporter;
            if (ti == null) { Debug.LogWarning("Repercusión: falta " + route); return null; }
            if (ti.textureType != TextureImporterType.Sprite || !Mathf.Approximately(ti.spritePixelsPerUnit, ppu)
                || ti.filterMode != FilterMode.Bilinear)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = ppu;
                ti.filterMode = FilterMode.Bilinear;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(route);
        }

        private static Sprite[] Frames(string prefix, string row)
        {
            string dir = Root() + "/Personajes/";
            Sprite[] s = new Sprite[4];
            //--frame 0 is the idle pose
            int start = row == "frente" ? 0 : 1;
            for (int i = 0; i < 4; i++) s[i] = Art(dir + prefix + "_" + row + "_" + ((i + start) % 4) + ".png", 192f);
            return s;
        }

        private static GameObject Prop(GameObject parent, string itemName, string file, Vector2 local, float ppu, Order order, int orderInLayer)
        {
            GameObject go = Child(parent, itemName, local);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art(Root() + "/Mundo/Sala1/" + file + ".png", ppu);
            sr.sortingLayerID = order.layer;
            sr.sortingOrder = orderInLayer;
            return go;
        }

        //--wall with the tallest face
        private static void TallWall(GameObject root, string itemName, float x0, float x1, float yBase, float height,
                                     Order order, int wallOrder, System.Func<float, float, Vector2> L)
        {
            float width = x1 - x0;
            GameObject wall = Child(root, itemName, L((x0 + x1) / 2f, yBase));
            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height + 1f);
            col.offset = new Vector2(0f, (height + 1f) / 2f);

            GameObject face = Child(wall, "Cara", new Vector2(0f, height / 2f));
            SpriteRenderer sc = Drawing(face, "px_pared_cara", order, wallOrder);
            sc.drawMode = SpriteDrawMode.Tiled;
            sc.size = new Vector2(width, height);

            GameObject cap = Child(wall, "Tope", new Vector2(0f, height + 0.5f));
            SpriteRenderer st = Drawing(cap, "px_pared_tope", order, wallOrder);
            st.drawMode = SpriteDrawMode.Tiled;
            st.size = new Vector2(width, 1f);
        }

        //--solid collider on a prop base
        private static void Solid(GameObject go, Vector2 size, Vector2 offset)
        {
            if (go == null) return;
            BoxCollider2D c = null;
            foreach (BoxCollider2D b in go.GetComponents<BoxCollider2D>()) if (!b.isTrigger) c = b;
            if (c == null) c = go.AddComponent<BoxCollider2D>();
            c.isTrigger = false;
            c.size = size;
            c.offset = offset;
        }

        [MenuItem(MENU + "3d. Sala 1: quitar bordes negros sobre la pared alta", priority = 23)]
        public static void ClearRoom1Edges()
        {
            //--room 1 tall wall takes x -12..21, y 43.5..48
            int cleared = 0;
            foreach (Tilemap tm in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            {
                string n = tm.gameObject.name;
                if (!(n.Contains("Wall") || n.Contains("Pared"))) continue;
                Undo.RecordObject(tm, "Quitar bordes negros");
                for (int x = -12; x < 21; x++)
                    for (int y = 44; y < 48; y++)
                    {
                        Vector3Int cell = tm.WorldToCell(new Vector3(x + 0.5f, y + 0.5f, 0f));
                        if (tm.HasTile(cell)) { tm.SetTile(cell, null); cleared++; }
                    }
            }
            Debug.Log("Repercusión: " + cleared + " tiles quitados sobre la pared de la Sala 1.");
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        [MenuItem(MENU + "3e. Agregar pared, tope y reja a la paleta de tiles", priority = 24)]
        public static void AddWallToPalette()
        {
            string folder = Root() + "/Mundo/Tiles";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root() + "/Mundo", "Tiles");

            string[] names = { "px_pared_cara", "px_pared_tope", "px_puerta_cerrada" };
            var tiles = new List<TileBase>();
            foreach (string n in names)
            {
                Sprite sp = S(n);
                if (sp == null) { Debug.LogWarning("Repercusión: no encontré el sprite " + n); continue; }
                string route = folder + "/tile_" + n.Replace("px_", "") + ".asset";
                Tile t = AssetDatabase.LoadAssetAtPath<Tile>(route);
                if (t == null) { t = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(t, route); }
                t.sprite = sp;
                t.colliderType = Tile.ColliderType.Grid;
                EditorUtility.SetDirty(t);
                tiles.Add(t);
            }
            AssetDatabase.SaveAssets();

            //--find the palette
            string palettePath = null;
            foreach (string guid in AssetDatabase.FindAssets("t:GridPalette"))
            {
                string r = AssetDatabase.GUIDToAssetPath(guid);
                if (palettePath == null || r.ToLower().Contains("pallete") || r.ToLower().Contains("palette")) palettePath = r;
                if (r.ToLower().Contains("pallete")) break;
            }
            if (palettePath == null) { Debug.LogWarning("Repercusión: no encontré la paleta de tiles."); return; }

            GameObject root = PrefabUtility.LoadPrefabContents(palettePath);
            Tilemap tm = root.GetComponentInChildren<Tilemap>();
            if (tm != null)
            {
                tm.CompressBounds();
                BoundsInt b = tm.cellBounds;
                int x = b.size.x > 0 ? b.xMax + 1 : 0;
                int y = b.size.y > 0 ? b.yMin : 0;
                foreach (TileBase t in tiles)
                {
                    bool ya = false;
                    foreach (Vector3Int c in tm.cellBounds.allPositionsWithin) if (tm.GetTile(c) == t) ya = true;
                    if (ya) continue;
                    tm.SetTile(new Vector3Int(x, y, 0), t);
                    x += 2;
                }
                PrefabUtility.SaveAsPrefabAsset(root, palettePath);
            }
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.Refresh();
            Debug.Log("Repercusión: pared, tope y reja agregados a la paleta " + palettePath + " (tiles en " + folder + ").");
        }

        private static Tilemap MapByName(string n)
        {
            foreach (Tilemap tm in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
                if (tm.gameObject.name == n) return tm;
            return null;
        }

        //--copies tiles from a rectangle
        private static void CopyBlock(Tilemap[] maps, int x0, int x1, int y0, int y1, int dy)
        {
            foreach (Tilemap tm in maps)
            {
                if (tm == null) continue;
                Undo.RecordObject(tm, "Copiar sala");
                //--read everything first
                var copy = new TileBase[x1 - x0 + 1, y1 - y0 + 1];
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                        copy[x - x0, y - y0] = tm.GetTile(new Vector3Int(x, y, 0));
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                        tm.SetTile(new Vector3Int(x, y + dy, 0), copy[x - x0, y - y0]);
            }
        }

        [MenuItem(MENU + "3f. Sala 2: La inseguridad (luz y sombra)", priority = 25)]
        public static void CreateRoom2Insecurity()
        {
            Prepare(false);
            Order order = CalculateOrder();
            int wallOrder = WallOrder(order);
            Tilemap floor = MapByName("Tilemap"), art = MapByName("Walls_Art"), col = MapByName("Walls_Collision");
            if (floor == null || col == null) { Debug.LogWarning("Repercusión: no encontré los tilemaps (Tilemap / Walls_Collision)."); return; }
            Tilemap[] maps = { floor, art, col };
            const int DY = 16;   //--room 2 sits right on top

            //--0) clean what is above room 1
            foreach (Tilemap tm in maps)
            {
                if (tm == null) continue;
                Undo.RecordObject(tm, "Limpiar");
                for (int x = -14; x <= 22; x++)
                    for (int y = 54; y <= 75; y++) tm.SetTile(new Vector3Int(x, y, 0), null);
            }

            //--1) copy of the room 1 layout
            CopyBlock(maps, -13, 21, 35, 53, DY);

            TileBase tStone = col.GetTile(new Vector3Int(-13, 40, 0));
            //--copy top wall has the old gap
            for (int x = -8; x <= -4; x++)
                for (int y = 67; y <= 69; y++)
                    foreach (Tilemap tm in maps)
                        if (tm != null) tm.SetTile(new Vector3Int(x, y, 0), tm.GetTile(new Vector3Int(-10, y, 0)));

            //--close the south entrance from the copy
            for (int x = 13; x <= 20; x++)
            {
                for (int y = 51; y <= 53; y++)
                    if (art != null) art.SetTile(new Vector3Int(x, y, 0), art.GetTile(new Vector3Int(0, y, 0)));
                col.SetTile(new Vector3Int(x, 53, 0), tStone);
            }

            //--2) no corridor
            TileBase tFloor = floor.GetTile(new Vector3Int(0, 40, 0));
            TileBase tArtSide = art != null ? art.GetTile(new Vector3Int(-13, 45, 0)) : null;
            TileBase tArtSideRight = art != null ? art.GetTile(new Vector3Int(21, 45, 0)) : null;
            for (int y = 48; y <= 55; y++)
            {
                for (int x = -12; x <= 20; x++)
                {
                    floor.SetTile(new Vector3Int(x, y, 0), tFloor);
                    col.SetTile(new Vector3Int(x, y, 0), null);
                    if (art != null) art.SetTile(new Vector3Int(x, y, 0), null);
                }
                col.SetTile(new Vector3Int(-13, y, 0), tStone);
                col.SetTile(new Vector3Int(21, y, 0), tStone);
                if (art != null) { art.SetTile(new Vector3Int(-13, y, 0), tArtSide); art.SetTile(new Vector3Int(21, y, 0), tArtSideRight); }
            }
            //--gap for the exit gate on top
            for (int x = 14; x <= 16; x++)
                for (int y = 67; y <= 69; y++) { col.SetTile(new Vector3Int(x, y, 0), null); if (art != null) art.SetTile(new Vector3Int(x, y, 0), null); }

            //--3) room objects
            GameObject old = Find("Room2_Insecurity");
            if (old != null) Undo.DestroyObjectImmediate(old);
            Vector3 center = new Vector3(4.5f, 60f, 0f);
            GameObject root = new GameObject("Room2_Insecurity");
            Undo.RegisterCreatedObjectUndo(root, "Crear Sala 2");
            root.transform.position = center;
            System.Func<float, float, Vector2> L = (x, y) => new Vector2(x - center.x, y - center.y);

            BoxCollider2D zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(33f, 18.5f);
            zone.offset = L(4.5f, 57.5f);

            RoomSanity sanity = root.AddComponent<RoomSanity>();
            sanity.shadowDrains = true;
            sanity.lossInShadow = 0.7f;
            sanity.lossInLight = 0f;
            sanity.spawnEchoes = false;
            sanity.roomInstruction = "-";
            sanity.echoFront = Frames("sombra", "frente"); sanity.echoBack = Frames("sombra", "espalda");
            sanity.echoRight = Frames("sombra", "derecha"); sanity.echoLeft = Frames("sombra", "izquierda");

            InsecurityRoom room = root.AddComponent<InsecurityRoom>();
            GameObject entrance = Child(root, "EntryPoint", L(-5.5f, 49.6f));
            room.entryPoint = entrance.transform;

            //--entrance gate is the room 1 exit gate
            TorchOrderRoom room1 = Object.FindAnyObjectByType<TorchOrderRoom>();
            room.entranceGate = room1 != null ? room1.gate : null;
            room.exitGate = CreateGate(root, "ExitGate", L(15.5f, 68.5f), order, wallOrder);

            //--spotlights (light pools)
            GameObject lights = Child(root, "Spotlights", Vector2.zero);
            Vector2[] spots = { new Vector2(-8f, 62f), new Vector2(2f, 57.5f), new Vector2(8f, 64f), new Vector2(17f, 58f) };
            foreach (Vector2 f in spots) Spotlight(lights, f, L, 2.1f, false);
            SpotlightPool mobile = Spotlight(lights, new Vector2(-4f, 60f), L, 1.8f, true);
            mobile.slide = new Vector2(14f, 0f);
            mobile.secondsPerTrip = 6f;

            string[] quotes =
            {
                "Siempre sentí que me miraban… esperando que fallara.",
                "Cada risa en el pasillo parecía ser sobre mí.",
                "Aprendí a hacerme pequeña para que nadie notara mis errores.",
            };
            Vector2[] places = { spots[0], spots[2], spots[3] };
            for (int i = 0; i < 3; i++)
            {
                GameObject r = Child(root, "Memory_" + (i + 1), L(places[i].x, places[i].y));
                //--little lamp: small pedestal with blue flame and light
                SpriteRenderer sr = r.AddComponent<SpriteRenderer>();
                sr.sprite = Art(Root() + "/Mundo/Sala1/s1_antorcha.png", 80f);   //--same PPU as room 1 torches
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

            //--watching echoes
            Vector2[][] patrols =
            {
                new[] { new Vector2(-10f, 56.5f), new Vector2(-10f, 65f), new Vector2(-1f, 65f), new Vector2(-1f, 56.5f) },
                new[] { new Vector2(6f, 56.5f), new Vector2(19f, 56.5f), new Vector2(19f, 62f), new Vector2(6f, 62f) },
            };
            for (int i = 0; i < patrols.Length; i++)
            {
                GameObject v = Child(root, "Watcher_" + (i + 1), L(patrols[i][0].x, patrols[i][0].y));
                WatcherEcho ev = v.AddComponent<WatcherEcho>();
                ev.patrol = patrols[i];
                ev.room = room;
                ev.Prepare(sanity.echoFront, sanity.echoBack, sanity.echoRight, sanity.echoLeft, order.layer, order.objects);
            }

            EditorUtility.SetDirty(floor); if (art != null) EditorUtility.SetDirty(art); EditorUtility.SetDirty(col);
            Selection.activeGameObject = root;
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null) view.Frame(new Bounds(new Vector3(4.5f, 56f, 0f), new Vector3(40f, 30f, 1f)), false);
            EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("Repercusión: Sala 2 creada (pasillo + sala + reflectores + recuerdos + vigías).");
        }

        private static Door CreateGate(GameObject root, string itemName, Vector2 local, Order order, int wallOrder)
        {
            GameObject g = Child(root, itemName, local);
            Drawing(g, "px_puerta_cerrada", order, wallOrder + 2);
            BoxCollider2D c = g.AddComponent<BoxCollider2D>();
            c.size = new Vector2(3f, 3f);
            Door p = g.AddComponent<Door>();
            p.plates = new PressurePlate[0];
            p.forbiddenPlates = new PressurePlate[0];
            p.manual = true;
            p.closedSprite = S("px_puerta_cerrada");
            p.openSprite = S("px_puerta_abierta");
            return p;
        }

        private static SpotlightPool Spotlight(GameObject parent, Vector2 world, System.Func<float, float, Vector2> L, float radio, bool moves)
        {
            GameObject g = Child(parent, moves ? "MovingSpotlight" : "Spotlight", L(world.x, world.y));
            Light2D l = g.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = new Color(1f, 0.95f, 0.82f);
            l.intensity = 1.2f;
            l.pointLightInnerRadius = radio * 0.55f;
            l.pointLightOuterRadius = radio * 1.15f;
            SpotlightPool r = g.AddComponent<SpotlightPool>();
            r.radio = radio;
            r.isMoving = moves;
            return r;
        }

        [MenuItem(MENU + "Probar desde la Sala 2", priority = 26)]
        public static void TestRoom2()
        {
            EditorPrefs.SetInt("Repercusion_ProbarSala", 2);
            EditorApplication.isPlaying = true;
        }

        [MenuItem(MENU + "3c. Sala 1: La ambición (antorchas + cordura)", priority = 22)]
        public static void CreateRoom1Ambition()
        {
            Prepare(false);
            AssetDatabase.Refresh();
            Order order = CalculateOrder();
            int wallOrder = WallOrder(order);

            GameObject old = Find("Room1_FirstEcho");
            if (old != null) Undo.DestroyObjectImmediate(old);

            Vector3 center = new Vector3(4.5f, 44.5f, 0f);
            GameObject root = new GameObject("Room1_FirstEcho");
            Undo.RegisterCreatedObjectUndo(root, "Crear Sala 1");
            root.transform.position = center;
            System.Func<float, float, Vector2> L = (x, y) => new Vector2(x - center.x, y - center.y);

            //--room area
            BoxCollider2D zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = new Vector2(33f, 6.5f);
            zone.offset = L(4.5f, 41f);

            TallWall(root, "Muro_Izquierdo", -12f, -7f, 43.5f, 3.5f, order, wallOrder, L);
            TallWall(root, "Muro_Derecho", -4f, 21f, 43.5f, 3.5f, order, wallOrder, L);

            //--echo sprites
            RoomSanity sanity = root.AddComponent<RoomSanity>();
            sanity.echoFront = Frames("sombra", "frente");
            sanity.echoBack = Frames("sombra", "espalda");
            sanity.echoRight = Frames("sombra", "derecha");
            sanity.echoLeft = Frames("sombra", "izquierda");

            //--start: bottom left, next to a brazier
            GameObject start = Child(root, "PlayerStart", L(-8.5f, 39.5f));
            Brazier(root, "Brazier_Start", L(-10.5f, 40f), order);

            //--board on the top wall
            GameObject board = Prop(root, "Chalkboard", "s1_pizarron", L(6.5f, 45.3f), 125f, order, wallOrder + 1);

            //--four color tiles with a torch behind
            string[] colors = { "amarilla", "azul", "verde", "morada" };
            Color[] tones = { new Color(1f, 0.85f, 0.35f), new Color(0.4f, 0.6f, 1f), new Color(0.4f, 1f, 0.5f), new Color(0.8f, 0.45f, 1f) };
            var tiles = new Dictionary<string, TorchOrderRoom.TorchTile>();
            GameObject arrowSet = null;
            float pathX = 2.5f + 1.5f * 2.6f;
            for (int i = 0; i < 4; i++)
            {
                float x = 2.5f + i * 2.6f;
                GameObject tile = Prop(root, "Tile_" + colors[i], "s1_losa_" + colors[i], L(x, 40.3f), 125f, order, order.objects - 1);
                BoxCollider2D col = tile.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.5f, 1.3f);

                GameObject glowGO = Child(tile, "Glow", Vector2.zero);
                Light2D lb = glowGO.AddComponent<Light2D>();
                lb.lightType = Light2D.LightType.Point; lb.color = tones[i]; lb.intensity = 0.6f; lb.pointLightOuterRadius = 1.4f;

                GameObject ant = Prop(root, "Torch_" + colors[i], "s1_antorcha", L(x, 43.1f), 80f, order, order.objects);
                //--solid base: Eco can't walk through the torch
                BoxCollider2D previousBase = ant.AddComponent<BoxCollider2D>();
                previousBase.size = new Vector2(1f, 0.9f);
                previousBase.offset = new Vector2(0f, -0.35f);
                GameObject flame = Prop(ant, "Flame", "s1_llama", new Vector2(0f, 0.75f), 80f, order, order.objects + 1);
                Light2D lf = flame.AddComponent<Light2D>();
                lf.lightType = Light2D.LightType.Point; lf.color = Color.Lerp(new Color(1f, 0.75f, 0.45f), tones[i], 0.35f);
                lf.intensity = 1.2f; lf.pointLightOuterRadius = 3.5f; lf.pointLightInnerRadius = 0.5f;
                flame.SetActive(false);
                ant.AddComponent<HeightSorting>().foot = -0.7f;
                HeightSorting ol = flame.AddComponent<HeightSorting>(); ol.foot = -0.7f - 0.75f; ol.extra = 1;

                tiles[colors[i]] = new TorchOrderRoom.TorchTile { color = colors[i], area = col, flame = flame };
                glowGO.SetActive(true);
            }

            //--well lit board
            AddLight(board, "Light", new Vector2(0f, -0.3f), new Color(0.85f, 0.9f, 1f), 2.2f, 6.5f);

            //--little light path
            GameObject path = Child(root, "LightPath", Vector2.zero);
            for (float xc = -7f; xc < pathX - 0.5f; xc += 1.5f)
                AddLight(path, "Dot", L(xc, 39.4f), new Color(1f, 0.8f, 0.55f), 1.2f, 1.6f);
            for (float yc = 39.4f; yc <= 44.2f; yc += 1.2f)
                AddLight(path, "Dot", L(pathX, yc), new Color(1f, 0.8f, 0.55f), 1.2f, 1.6f);

            GameObject table = Prop(root, "Table", "s1_mesa", L(17f, 40.5f), 125f, order, order.objects);
            Solid(table, new Vector2(2f, 0.8f), new Vector2(0f, -0.5f));
            table.AddComponent<HeightSorting>().foot = -0.9f;
            Solid(root.transform.Find("Brazier_Start")?.gameObject, new Vector2(0.9f, 0.5f), new Vector2(0f, -0.6f));

            //--arrows at the start
            GameObject arrows = Child(root, "GuideArrows", Vector2.zero);
            float[] fx = { -6f, -2f, 2f };
            foreach (float f in fx)
            {
                GameObject a = Prop(arrows, "Arrow", "s1_flecha", L(f, 39.4f), 110f, order, order.objects + 2);
                a.AddComponent<PulsingArrow>();
            }
            GameObject up = Prop(arrows, "Arrow", "s1_flecha", L(pathX, 42.2f), 110f, order, order.objects + 2);
            up.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            up.AddComponent<PulsingArrow>();
            arrowSet = arrows;

            //--remove old decor
            GameObject deco = Find("RoomDecor");
            if (deco != null)
            {
                Bounds area = new Bounds(center + (Vector3)zone.offset, new Vector3(zone.size.x, zone.size.y, 10f));
                foreach (SpriteRenderer sr in deco.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr == null) continue;
                    Vector3 pos = sr.transform.position; pos.z = 0f;
                    if (area.Contains(pos) && pos.y < 43f) Undo.DestroyObjectImmediate(sr.gameObject);
                }
            }

            //--keys are only used in room 3
            foreach (string n in new[] { "KeysLabel", "Icons", "LlavesLabel", "Iconos" })
            {
                GameObject ui = Find(n);
                if (ui != null) { Undo.RecordObject(ui, "Ocultar llaves"); ui.SetActive(false); }
            }

            //--gate (existing door asset), in the wall gap
            GameObject doorGO = Child(root, "Gate", L(-5.5f, 45.5f));
            Drawing(doorGO, "px_puerta_cerrada", order, wallOrder);
            BoxCollider2D doorCol = doorGO.AddComponent<BoxCollider2D>();
            doorCol.size = new Vector2(3f, 3f);
            Door door = doorGO.AddComponent<Door>();
            door.plates = new PressurePlate[0];
            door.forbiddenPlates = new PressurePlate[0];
            door.stayOpen = true;
            door.closedSprite = S("px_puerta_cerrada");
            door.openSprite = S("px_puerta_abierta");

            TorchOrderRoom game = root.AddComponent<TorchOrderRoom>();
            game.order = new[] { tiles["azul"], tiles["amarilla"], tiles["verde"], tiles["morada"] };
            game.gate = door;
            game.sanity = sanity;
            game.board = board.transform;
            game.arrows = arrowSet;

            //--echo with new sprites, starting in the room
            GameObject echo = FindEcho();
            if (echo != null)
            {
                Undo.RecordObject(echo.transform, "Inicio");
                echo.transform.position = start.transform.position;
                foreach (DirectionSprites ds in echo.GetComponentsInChildren<DirectionSprites>())
                {
                    Undo.RecordObject(ds, "Sprites de Eco");
                    ds.front = Frames("eco", "frente"); ds.back = Frames("eco", "espalda");
                    ds.right = Frames("eco", "derecha"); ds.left = Frames("eco", "izquierda");
                    SpriteRenderer sr = ds.GetComponent<SpriteRenderer>();
                    if (sr != null) { Undo.RecordObject(sr, "Sprite"); sr.sprite = ds.front[0]; sr.color = Color.white; }
                    EditorUtility.SetDirty(ds);
                }
            }
            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                Undo.RecordObject(gm, "Mensaje inicial");
                gm.startMessage = "";
                EditorUtility.SetDirty(gm);
            }

            EnsureDarkness(echo);
            Selection.activeGameObject = root;
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null) view.Frame(new Bounds(center, new Vector3(36f, 16f, 1f)), false);
            EditorSceneManager.MarkSceneDirty(root.scene);
        }
    }
}
