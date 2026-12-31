using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Repercusion
{
    //--player settings kept between sessions
    public static class GameSettings
    {
        public static float Master { get => PlayerPrefs.GetFloat("opt_master", 1f); set { PlayerPrefs.SetFloat("opt_master", value); AudioListener.volume = value; } }
        public static float Music { get => PlayerPrefs.GetFloat("opt_music", 1f); set => PlayerPrefs.SetFloat("opt_music", value); }
        public static float Brightness { get => PlayerPrefs.GetFloat("opt_brightness", 0.5f); set { PlayerPrefs.SetFloat("opt_brightness", value); ApplyBrightness(); } }

        private static ColorAdjustments exposure;

        //--reference size of the in-game UI: smaller than 1920x1080 = everything looks ~20% bigger
        public static readonly Vector2 UIReference = new Vector2(1600f, 900f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply()
        {
            AudioListener.volume = Master;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => ApplyBrightness();
            ApplyBrightness();
        }

        //--a global volume on top of the others that only touches the exposure
        //--slider in the middle = no change, left darker, right brighter
        private static void ApplyBrightness()
        {
            if (exposure == null)
            {
                GameObject go = new GameObject("BrightnessVolume");
                Object.DontDestroyOnLoad(go);
                Volume v = go.AddComponent<Volume>();
                v.isGlobal = true;
                v.priority = 100f;
                v.profile = ScriptableObject.CreateInstance<VolumeProfile>();
                exposure = v.profile.Add<ColorAdjustments>(false);
                exposure.postExposure.overrideState = true;
            }
            float b = Brightness;
            exposure.postExposure.value = b < 0.5f ? Mathf.Lerp(-1f, 0f, b * 2f) : Mathf.Lerp(0f, 1.5f, (b - 0.5f) * 2f);
        }
    }
}
