using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Repercusion
{
    //--every button of the game sounds when it is pressed (mouse, Enter or Space), in every scene
    public class UIClickSound : MonoBehaviour
    {
        //--name of the file in Resources/Sonidos (ui_click_1 .. ui_click_4)
        public static string clickSound = "ui_click_1";
        public static float volume = 0.8f;

        private static UIClickSound instance;
        private AudioSource source;
        private AudioClip clip;
        private string loaded;
        private readonly HashSet<Button> hooked = new HashSet<Button>();
        private float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            GameObject go = new GameObject("UIClickSound");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<UIClickSound>();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (instance != null) instance.nextScan = 0f; };
        }

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;   //--also in the pause menu
        }

        //--buttons made later (pause, options, game over...) are found too
        private void Update()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.3f;
            foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                if (b == null || !hooked.Add(b)) continue;
                b.onClick.AddListener(Play);
            }
        }

        public static void Play()
        {
            if (instance == null) return;
            if (instance.clip == null || instance.loaded != clickSound)
            {
                instance.clip = Resources.Load<AudioClip>("Sonidos/" + clickSound);
                instance.loaded = clickSound;
            }
            if (instance.clip == null) return;
            instance.source.pitch = Random.Range(0.97f, 1.03f);
            instance.source.PlayOneShot(instance.clip, volume);
        }
    }
}
