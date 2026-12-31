using UnityEngine;
using UnityEngine.Serialization;

namespace Repercusion
{
    //--camera following Eco on X
    public class TopDownCamera : MonoBehaviour
    {
        [FormerlySerializedAs("objetivo")] public Transform goal;
        [Tooltip("Higher = slower")]
        [FormerlySerializedAs("suavizado")] public float smoothing = 0.15f;
        [FormerlySerializedAs("desfase")] public Vector2 offset = Vector2.zero;

        [Tooltip("If Eco teleports further than this the camera snaps")]
        [FormerlySerializedAs("distanciaSalto")] public float jumpDistance = 8f;

        [Header("Map limits (optional)")]
        [FormerlySerializedAs("usarLimites")] public bool useLimits = false;
        [FormerlySerializedAs("limiteMin")] public Vector2 minLimit = new Vector2(-50f, -50f);
        [FormerlySerializedAs("limiteMax")] public Vector2 maxLimit = new Vector2(50f, 50f);

        //--camera shake
        public static float Shake;
        private static float hit;
        public static void Kick(float strength) { hit = Mathf.Max(hit, strength); }

        [Header("Sanity shake")]
        [FormerlySerializedAs("temblorCordura")] public bool sanityShake = true;
        [Range(0f, 1f)] [FormerlySerializedAs("empiezaEn")] public float startsAt = 0.4f;
        [FormerlySerializedAs("temblorMaximo")] public float maxShake = 0.08f;
        [Range(0f, 1f)] [FormerlySerializedAs("latidoEn")] public float heartbeatAt = 0.15f;
        [FormerlySerializedAs("fuerzaLatido")] public float heartbeatStrength = 0.12f;

        [Header("Corridors")]
        [Tooltip("Camera zooms out a bit in corridors and closes in inside rooms")]
        [FormerlySerializedAs("efectoPasillos")] public bool corridorEffect = true;
        [Range(1f, 1.3f)] [FormerlySerializedAs("alejarEnPasillo")] public float zoomOutInCorridor = 1.12f;
        private Camera cam;
        private float baseSize, zoom = 1f;
        private bool wasInRoom;

        private float nextHeartbeat;
        private Vector3 speed;
        private Vector3 baseCam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart() { Shake = 0f; hit = 0f; }

        //--the scene camera uses CameraFollow: this one takes over so shakes, hits and corridor zoom work
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Ensure()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Put();
            Put();
        }

        private static void Put()
        {
            Camera c = Camera.main;
            if (c == null || FindAnyObjectByType<EcoLight>() == null || c.GetComponent<TopDownCamera>() != null) return;
            CameraFollow old = c.GetComponent<CameraFollow>();
            if (old != null) old.enabled = false;
            c.gameObject.AddComponent<TopDownCamera>();
        }

        private void Start()
        {
            if (goal == null)
            {
                EcoLight echo = FindAnyObjectByType<EcoLight>();
                if (echo != null) goal = echo.transform;
            }
            cam = GetComponent<Camera>();
            if (cam != null) baseSize = cam.orthographicSize;
            baseCam = transform.position;
            if (goal != null) { baseCam = Target(); transform.position = baseCam; }
        }

        private void LateUpdate()
        {
            if (goal == null) return;
            Vector3 target = Target();

            if (Vector2.Distance(baseCam, target) > jumpDistance)
            {
                baseCam = target;
                speed = Vector3.zero;
            }
            else baseCam = Vector3.SmoothDamp(baseCam, target, ref speed, smoothing);

            float strength = Shake + hit;
            hit = Mathf.MoveTowards(hit, 0f, Time.deltaTime * 1.5f);
            //--paused (timeScale 0): no shake. Before, the hit never faded while paused and the screen kept trembling
            Vector3 shake = strength > 0f && Time.timeScale > 0f ? (Vector3)(Random.insideUnitCircle * strength) : Vector3.zero;
            transform.position = baseCam + shake + SanityShake() + Corridor();
        }

        //--the lower the sanity, the more it shakes. smooth noise so it doesn't make you dizzy
        private Vector3 SanityShake()
        {
            if (!sanityShake || Time.timeScale == 0f) return Vector3.zero;
            if (RoomSanity.Active == null || EcoLight.Player == null) return Vector3.zero;

            float sanity = EcoLight.Player.NormalizedLight;
            if (sanity >= startsAt) return Vector3.zero;

            float nerves = 1f - sanity / startsAt;   //--0 at the start, 1 when empty
            float t = Time.time * Mathf.Lerp(2f, 7f, nerves);
            Vector2 noise = new Vector2(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f) * 2f;

            //--heartbeat thump when it's almost over
            if (sanity < heartbeatAt && Time.time > nextHeartbeat)
            {
                Kick(heartbeatStrength);
                GameSounds.Play(GameSounds.Kind.Heartbeat);
                nextHeartbeat = Time.time + Mathf.Lerp(0.6f, 1.1f, sanity / heartbeatAt);
            }
            return (Vector3)(noise * maxShake * nerves * nerves);
        }

        //--corridors feel calmer and wider; stepping into a room closes in with a small hit
        private Vector3 Corridor()
        {
            if (!corridorEffect || cam == null || !cam.orthographic || Time.timeScale == 0f) return Vector3.zero;
            bool inRoom = RoomSanity.Active != null;
            if (inRoom && !wasInRoom) { Kick(0.12f); zoom = Mathf.Max(zoom, zoomOutInCorridor) + 0.03f; }
            wasInRoom = inRoom;
            float targetZoom = inRoom ? 1f : zoomOutInCorridor;
            zoom = Mathf.Lerp(zoom, targetZoom, Time.deltaTime * (inRoom ? 3f : 0.8f));
            cam.orthographicSize = baseSize * zoom;
            if (inRoom) return Vector3.zero;
            //--slow breathing drift
            float t = Time.time * 0.35f;
            return new Vector3(Mathf.Sin(t) * 0.05f, Mathf.Sin(t * 1.3f + 1f) * 0.04f, 0f);
        }

        private Vector3 Target()
        {
            float x = goal.position.x + offset.x;
            float y = goal.position.y + offset.y;
            if (useLimits)
            {
                x = Mathf.Clamp(x, minLimit.x, maxLimit.x);
                y = Mathf.Clamp(y, minLimit.y, maxLimit.y);
            }
            return new Vector3(x, y, transform.position.z);
        }
    }
}
