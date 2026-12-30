using UnityEngine;
using UnityEngine.SceneManagement;

namespace Repercusion
{
    //--run stats for the end screen: play time and how many times she lost
    public static class RunStats
    {
        public static int Deaths;
        private static float start = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        private static void OnLoaded(Scene s, LoadSceneMode m)
        {
            //--back at the menu = a new run
            if (s.name == "MenuPrincipal" || s.name == "Intro") { Deaths = 0; start = -1f; Checkpoint.Forget(); RoomTitle.ResetShown(); DebugTools.GodMode = false; return; }
            if (start < 0f) start = Time.realtimeSinceStartup;
        }

        public static string FormattedTime()
        {
            float t = start < 0f ? 0f : Time.realtimeSinceStartup - start;
            int min = (int)(t / 60f), sec = (int)(t % 60f);
            return min + ":" + sec.ToString("00");
        }
    }
}
