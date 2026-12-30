using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--scene background music from Resources/Musica (menu or rooms),
    //--and crossfades to the chase track when a chase starts
    public class BackgroundMusic : MonoBehaviour
    {
        [FormerlySerializedAs("musica")] public AudioClip music;
        [Range(0f, 1f)] [FormerlySerializedAs("volumen")] public float volume = 0.5f;
        [FormerlySerializedAs("fundidoEntrada")] public float fadeIn = 2.5f;

        private static BackgroundMusic instance;
        private AudioSource source, next;
        private float t;
        private bool chase;

        //--works even if the scene has no music object
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Ensure()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Create();
            Create();
        }

        private static void Create()
        {
            if (Object.FindAnyObjectByType<BackgroundMusic>() == null) new GameObject("Music").AddComponent<BackgroundMusic>();
        }

        private void Awake()
        {
            instance = this;
            //--the tracks in Resources/Musica win over whatever the scene had
            bool menu = Object.FindAnyObjectByType<EcoLight>() == null;
            AudioClip own = Resources.Load<AudioClip>(menu ? "Musica/musica_menu" : "Musica/musica_salas");
            if (own != null) music = own;
            source = CreateSource(music);
            next = CreateSource(null);
        }

        private AudioSource CreateSource(AudioClip clip)
        {
            AudioSource a = gameObject.AddComponent<AudioSource>();
            a.clip = clip; a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f; a.ignoreListenerPause = true;
            return a;
        }

        private void OnDestroy() { if (instance == this) instance = null; }

        private void Start() { if (music != null) source.Play(); }

        //--called when a chase begins (key in room 3, room 4)
        public static void Chase()
        {
            if (instance == null || instance.chase) return;
            AudioClip c = Resources.Load<AudioClip>("Musica/musica_persecucion");
            if (c == null) return;
            instance.chase = true;
            instance.next.clip = c;
            instance.next.volume = 0f;
            instance.next.Play();
        }

        //--lowers the music for a moment so a hit is heard
        private float duckUntil;
        public static void Duck(float seconds) { if (instance != null) instance.duckUntil = Time.unscaledTime + seconds; }

        private float Vol => volume * GameSettings.Music;

        private void Update()
        {
            float duck = Time.unscaledTime < duckUntil ? 0.35f : 1f;
            //--slider moved up: follow it
            if (source != null && !chase && t >= fadeIn && duck == 1f) source.volume = Vol;
            if (source != null) source.volume = Mathf.Min(source.volume, Vol * duck + 0.0001f);
            if (next != null && Time.unscaledTime < duckUntil) next.volume = Mathf.Min(next.volume, Vol * duck);
            float dt = Time.unscaledDeltaTime;
            if (chase)
            {
                source.volume = Mathf.MoveTowards(source.volume, 0f, dt * Vol / 1.5f);
                next.volume = Mathf.MoveTowards(next.volume, Vol, dt * Vol / 1.5f);
                return;
            }
            if (t >= fadeIn) return;
            t += dt;
            source.volume = Vol * Mathf.Clamp01(t / Mathf.Max(0.01f, fadeIn));
        }
    }
}
