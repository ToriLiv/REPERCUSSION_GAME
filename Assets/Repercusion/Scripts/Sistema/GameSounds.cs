using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--game sound effects
    public class GameSounds : MonoBehaviour
    {
        public enum Kind { Echo, Tile, Gate, Key, Trap, Charger, Whisper, Collapse, Heartbeat, Memory, Spotted }

        [FormerlySerializedAs("eco")] public AudioClip echo;
        [FormerlySerializedAs("losa")] public AudioClip tile;
        [FormerlySerializedAs("reja")] public AudioClip gate;
        [FormerlySerializedAs("llave")] public AudioClip key;
        [FormerlySerializedAs("trampa")] public AudioClip trap;
        [Range(0f, 1f)] [FormerlySerializedAs("volumen")] public float volume = 0.8f;

        [Header("Ambience (if empty, loaded from Resources/Sonidos)")]
        [FormerlySerializedAs("ambientePasillo")] public AudioClip corridorAmbience;
        [FormerlySerializedAs("ambienteSala")] public AudioClip roomAmbience;
        [Range(0f, 1f)] [FormerlySerializedAs("volumenAmbiente")] public float ambienceVolume = 0.2f;

        private static GameSounds instance;
        private AudioSource source;
        private AudioSource ambA, ambB;   //--two sources to crossfade corridor <-> room
        private readonly System.Collections.Generic.Dictionary<string, AudioClip> cache = new System.Collections.Generic.Dictionary<string, AudioClip>();

        //--works even if the scene has no GameSounds object
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Ensure()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) =>
            {
                if (instance == null && Object.FindAnyObjectByType<EcoLight>() != null) new GameObject("GameSounds").AddComponent<GameSounds>();
            };
            if (instance == null && Object.FindAnyObjectByType<EcoLight>() != null) new GameObject("GameSounds").AddComponent<GameSounds>();
        }

        //--a file in Assets/Resources/Sonidos with that name
        private AudioClip Load(string itemName)
        {
            if (cache.TryGetValue(itemName, out AudioClip c)) return c;
            c = Resources.Load<AudioClip>("Sonidos/" + itemName);
            cache[itemName] = c;
            return c;
        }

        private AudioSource Loop(AudioClip clip)
        {
            AudioSource a = gameObject.AddComponent<AudioSource>();
            a.clip = clip; a.loop = true; a.volume = 0f; a.spatialBlend = 0f; a.playOnAwake = false;
            if (clip != null) a.Play();
            return a;
        }

        private void Start()
        {
            ambA = Loop(corridorAmbience != null ? corridorAmbience : Load("ambiente_pasillo"));
            ambB = Loop(roomAmbience != null ? roomAmbience : Load("ambiente_sala"));
        }

        private void Update()
        {
            if (ambA == null) return;
            bool inRoom = RoomSanity.Active != null;
            float step = Time.unscaledDeltaTime * 0.5f;
            ambA.volume = Mathf.MoveTowards(ambA.volume, inRoom ? 0f : ambienceVolume, step);
            ambB.volume = Mathf.MoveTowards(ambB.volume, inRoom ? ambienceVolume : 0f, step);
        }

        private void Awake()
        {
            instance = this;
            source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Play(Kind kind, float extraVolume = 1f)
        {
            if (instance == null) return;
            AudioClip clip = instance.Clip(kind);
            if (clip == null) return;
            instance.source.pitch = Random.Range(0.96f, 1.04f);
            instance.source.PlayOneShot(clip, instance.volume * extraVolume);
        }

        private AudioClip Clip(Kind kind)
        {
            AudioClip assigned = null;
            switch (kind)
            {
                case Kind.Echo: assigned = echo; break;
                case Kind.Tile: assigned = tile; break;
                case Kind.Gate: assigned = gate; break;
                case Kind.Key: assigned = key; break;
                case Kind.Trap: assigned = trap; break;
            }
            return assigned != null ? assigned : Load(FileName(kind));
        }

        //--audio files keep their spanish names in Resources/Sonidos
        private static string FileName(Kind kind)
        {
            switch (kind)
            {
                case Kind.Echo: return "eco";
                case Kind.Tile: return "losa";
                case Kind.Gate: return "reja";
                case Kind.Key: return "llave";
                case Kind.Trap: return "trampa";
                case Kind.Charger: return "embestida";
                case Kind.Whisper: return "susurro";
                case Kind.Collapse: return "derrumbe";
                case Kind.Heartbeat: return "latido";
                case Kind.Memory: return "recuerdo";
                default: return "descubierta";
            }
        }
    }
}
