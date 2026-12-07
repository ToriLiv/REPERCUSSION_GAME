using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Repercusion.Herramientas
{
    // Repercusión → 13. Compilar demo para Windows
    // El juego sale en ventana de 1280x720.
    // Deja a la jugadora dentro de la Sala 1, guarda y compila el juego completo
    // (Menú principal → Intro → Demo) en el Escritorio, en la carpeta "Repercusion_Build".
    // Esa carpeta completa es la que se copia al disco o USB; se abre con Repercusion.exe.
    public static class CompilarDemo
    {
        // La demo empieza dentro de la Sala 1, junto a la entrada (mismo punto que PuntoInicio de la sala)
        private static readonly Vector3 INICIO_JUGADORA = new Vector3(-8.5f, 39.5f, 0f);
        private const string ESCENA_JUEGO = "Assets/Scenes/Demo.unity";

        public static string Carpeta =>
            Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory), "Repercusion_Build");

        [MenuItem("Repercusión/13. Compilar demo para Windows", priority = 32)]
        public static void Compilar()
        {
            // Guarda lo que esté abierto sin preguntar
            EditorSceneManager.SaveOpenScenes();

            // La jugadora empieza en el inicio del juego (no junto a una sala de prueba)
            EditorSceneManager.OpenScene(ESCENA_JUEGO, OpenSceneMode.Single);
            LuzEco jugadora = Object.FindAnyObjectByType<LuzEco>();
            if (jugadora != null && jugadora.transform.position != INICIO_JUGADORA)
            {
                Undo.RecordObject(jugadora.transform, "Inicio de la jugadora");
                jugadora.transform.position = INICIO_JUGADORA;
                EditorSceneManager.MarkSceneDirty(jugadora.gameObject.scene);
                EditorSceneManager.SaveOpenScenes();
                Debug.Log("Repercusión: la jugadora vuelve al punto de inicio " + INICIO_JUGADORA);
            }

            // En ventana (no pantalla completa), 1280x720 y se puede cambiar de tamaño.
            // Alt+Enter sigue sirviendo para pasar a pantalla completa si alguien quiere.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
            AssetDatabase.SaveAssets();

            string[] escenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (escenas.Length == 0)
            {
                Debug.LogError("Repercusión: no hay escenas en Build Profiles → Scene List");
                return;
            }

            if (Directory.Exists(Carpeta)) Directory.Delete(Carpeta, true);
            Directory.CreateDirectory(Carpeta);

            BuildPlayerOptions op = new BuildPlayerOptions
            {
                scenes = escenas,
                locationPathName = Path.Combine(Carpeta, "Repercusion.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport reporte = BuildPipeline.BuildPlayer(op);
            BuildSummary r = reporte.summary;

            if (r.result == BuildResult.Succeeded)
                Debug.Log("Repercusión: juego compilado en " + Carpeta + "  (" + (r.totalSize / (1024 * 1024)) + " MB, " +
                          r.totalErrors + " errores). Escenas: " + string.Join(", ", escenas));
            else
                Debug.LogError("Repercusión: la compilación falló (" + r.result + ", " + r.totalErrors + " errores). Revisa la consola.");
        }
    }
}
