using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Repercusion.Tools
{
    //--Repercusión > 13
    public static class BuildDemo
    {
        //--demo starts inside room 1, by the entrance
        private static readonly Vector3 PLAYER_START = new Vector3(-8.5f, 39.5f, 0f);
        private const string GAME_SCENE = "Assets/Repercusion/Escenas/Demo.unity";

        public static string Folder =>
            Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory), "Repercusion_Build");

        [MenuItem("Repercusión/13. Compilar demo para Windows", priority = 32)]
        public static void Build()
        {
            //--saves what's open without asking
            EditorSceneManager.SaveOpenScenes();

            //--player starts at the game start
            EditorSceneManager.OpenScene(GAME_SCENE, OpenSceneMode.Single);
            EcoLight player = Object.FindAnyObjectByType<EcoLight>();
            if (player != null && player.transform.position != PLAYER_START)
            {
                Undo.RecordObject(player.transform, "Inicio de la jugadora");
                player.transform.position = PLAYER_START;
                EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
                EditorSceneManager.SaveOpenScenes();
                Debug.Log("Repercusión: la jugadora vuelve al punto de inicio " + PLAYER_START);
            }

            //--windowed, 1280x720 and resizable
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
            AssetDatabase.SaveAssets();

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
                locationPathName = Path.Combine(Folder, "Repercusion.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(op);
            BuildSummary r = report.summary;

            if (r.result == BuildResult.Succeeded)
                Debug.Log("Repercusión: juego compilado en " + Folder + "  (" + (r.totalSize / (1024 * 1024)) + " MB, " +
                          r.totalErrors + " errores). Escenas: " + string.Join(", ", scenes));
            else
                Debug.LogError("Repercusión: la compilación falló (" + r.result + ", " + r.totalErrors + " errores). Revisa la consola.");
        }
    }
}
