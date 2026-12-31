using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Repercusion.Tools
{
    //--Repercusión > 14: builds the demo for the browser (itch.io)
    public static class BuildWeb
    {
        //--output folder: Desktop/REPERCUSION, where the builds are kept
        public static string Folder =>
            Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory), "REPERCUSION", "Repercusion_Web");

        [MenuItem("Repercusión/14. Compilar demo para Web", priority = 33)]
        public static void Build()
        {
            //--gzip files, and the page unpacks them itself if the server can't (itch.io needs this)
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            //--unique file names every build, so the browser and itch never load an old cached copy
            PlayerSettings.WebGL.nameFilesAsHashes = true;

            //--keeps the game drawing when the page has focus elsewhere
            //--(itch.io's fullscreen button is outside the game, so without this the screen stays black until a click)
            PlayerSettings.runInBackground = true;

            //--same 1280x720 canvas as the Windows build
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            AssetDatabase.SaveAssets();

            //--same scene list as the Windows build: menu, intro, demo
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("Repercusión: no hay escenas en Build Profiles → Scene List");
                return;
            }

            if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
            Directory.CreateDirectory(Folder);

            BuildPlayerOptions op = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Folder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(op);
            BuildSummary r = report.summary;

            if (r.result == BuildResult.Succeeded)
            {
                FitToWindow();
                Debug.Log("Repercusión: versión web compilada en " + Folder + "  (" + (r.totalSize / (1024 * 1024)) + " MB, " +
                          r.totalErrors + " errores). Sube el contenido de esa carpeta en un .zip a itch.io");
            }
            else
                Debug.LogError("Repercusión: la compilación web falló (" + r.result + ", " + r.totalErrors + " errores). Revisa la consola.");
        }

        //--Unity's page draws the game at a fixed 1280x720; in a smaller window (like itch.io's) the edges get cut.
        //--These rules make the canvas fill the window instead, so it scales to any size.
        private static void FitToWindow()
        {
            string css = Path.Combine(Folder, "TemplateData", "style.css");
            if (!File.Exists(css)) return;
            File.AppendAllText(css,
                "\n/* Repercusion: fill the window */\n" +
                "html, body { width: 100%; height: 100%; overflow: hidden; background: #000 }\n" +
                "#unity-container.unity-desktop { left: 0; top: 0; transform: none; width: 100%; height: 100% }\n" +
                "#unity-container.unity-desktop #unity-canvas { width: 100% !important; height: 100% !important }\n" +
                "#unity-footer { display: none }\n");
            KeepKeyboardFocus();
        }

        //--itch.io's fullscreen button changes the page size and the game loses the keyboard until you click it.
        //--this little script gives the keyboard back to the game every time the size changes or the mouse moves over it
        private static void KeepKeyboardFocus()
        {
            string html = Path.Combine(Folder, "index.html");
            if (!File.Exists(html)) return;
            string page = File.ReadAllText(html);
            if (page.Contains("Repercusion: keep focus")) return;
            string script =
                "    <script>/* Repercusion: keep focus */\n" +
                "      (function () {\n" +
                "        function focusGame() { var c = document.querySelector('#unity-canvas'); if (c) { window.focus(); c.focus(); } }\n" +
                "        window.addEventListener('resize', function () { setTimeout(focusGame, 50); });\n" +
                "        document.addEventListener('fullscreenchange', focusGame);\n" +
                "        document.addEventListener('mousemove', focusGame);\n" +
                "        window.addEventListener('load', focusGame);\n" +
                "      })();\n" +
                "    </script>\n";
            File.WriteAllText(html, page.Replace("</body>", script + "  </body>"));
        }
    }
}
