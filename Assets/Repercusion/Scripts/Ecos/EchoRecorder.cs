using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;
using UnityEngine.Events;

namespace Repercusion
{
    //--MAIN MECHANIC
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FootMarker))]
    public class EchoRecorder : MonoBehaviour
    {
        [FormerlySerializedAs("teclaNuevoIntento")] public KeyCode newAttemptKey = KeyCode.R;
        [FormerlySerializedAs("teclaEco")] public KeyCode echoKey = KeyCode.E;

        [Tooltip("Max recorded seconds per attempt")]
        [FormerlySerializedAs("duracionMaxima")] public float maxDuration = 40f;

        [Header("Echo look")]
        [FormerlySerializedAs("colorEco")] public Color echoColor = new Color(0.15f, 0.85f, 0.75f, 0.6f);
        [Tooltip("Glitch flicker on echoes")]
        [FormerlySerializedAs("parpadeo")] public bool flicker = true;

        [Header("Events (optional)")]
        [Tooltip("e.g. drag GlitchPulse here")]
        [FormerlySerializedAs("alNuevoIntento")] public UnityEvent onNewAttempt;

        //--(current echoes, room max, if inside
        public static event Action<int, int, bool> OnEchoesChanged;
        //--an echo faded because its time ran out
        public static event Action OnEchoFaded;

        public PuzzleRoom CurrentRoom => room;

        private readonly List<Vector2> positions = new List<Vector2>();
        private readonly List<Vector2> directions = new List<Vector2>();
        private readonly List<bool> moving = new List<bool>();
        private readonly List<GhostEcho> echoes = new List<GhostEcho>();

        private PuzzleRoom room;
        private Rigidbody2D rb;
        private SpriteRenderer sr;
        private Animator anim;
        private FootMarker stepper;
        private Vector2 previousPos;
        private Vector2 lastDir = Vector2.down;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            sr = GetComponentInChildren<SpriteRenderer>();
            anim = GetComponent<Animator>();
            stepper = GetComponent<FootMarker>();

            //--feet = center of Eco's collider
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) stepper.feetOffset = Vector2.Scale(col.offset, transform.lossyScale);
        }

        private void Start()
        {
            Notify();
        }

        private void Update()
        {
            //--timed echoes
            if (room != null && room.echoLife > 0f)
            {
                bool change = false;
                for (int i = echoes.Count - 1; i >= 0; i--)
                {
                    GhostEcho e = echoes[i];
                    if (e != null && !e.Expired) continue;
                    if (e != null) Destroy(e.gameObject);
                    echoes.RemoveAt(i);
                    change = true;
                }
                if (change)
                {
                    GameSounds.Play(GameSounds.Kind.Echo, 0.4f);
                    OnEchoFaded?.Invoke();
                    Notify();
                }
            }

            //--next to a tablet E reads it
            if (HintTablet.Nearest != null || ReadingPanel.IsOpen) return;
            if (room != null && room.autoEchoes) return;   //--echoes spawn on their own in this room
            if (room != null && Time.timeScale > 0f &&
                (InputReader.KeyDown(echoKey) || InputReader.KeyDown(newAttemptKey)))
                NewAttempt();
        }

        private void FixedUpdate()
        {
            if (room == null) return;
            //--keeps only the last "duracionMaxima" seconds
            int max = Mathf.CeilToInt(maxDuration / Time.fixedDeltaTime);
            if (positions.Count >= max)
            {
                int extra = positions.Count - max + 1;
                positions.RemoveRange(0, extra);
                directions.RemoveRange(0, extra);
                moving.RemoveRange(0, extra);
            }

            Vector2 p = Position();
            Vector2 delta = p - previousPos;
            bool mov = delta.sqrMagnitude > 0.000001f;
            if (mov) lastDir = delta.normalized;

            positions.Add(p);
            directions.Add(lastDir);
            moving.Add(mov);
            previousPos = p;
        }

        private Vector2 Position()
        {
            return rb != null ? rb.position : (Vector2)transform.position;
        }

        public bool InRoom => room != null;

        public void EnterRoom(PuzzleRoom newOne)
        {
            if (newOne == null || room == newOne) return;
            ClearEchoes();
            room = newOne;
            StartRecording();

            string title = room.roomName;
            if (!string.IsNullOrEmpty(room.subtitle)) title += "  ·  " + room.subtitle;
            GameManager.Message(title);
            Notify();
        }

        //--pass null to leave any room
        public void LeaveRoom(PuzzleRoom outgoing)
        {
            if (outgoing != null && outgoing != room) return;
            ClearEchoes();
            room = null;
            ClearRecording();
            Notify();
        }

        public void NewAttempt()
        {
            if (room == null) return;
            if (room.stillEchoes) { DropEchoHere(); return; }

            //--only worth leaving an echo if the try lasted
            if (room.maxEchoes > 0 && positions.Count > 5)
            {
                if (echoes.Count >= room.maxEchoes)
                {
                    GhostEcho old = echoes[0];
                    echoes.RemoveAt(0);
                    if (old != null) Destroy(old.gameObject);
                }
                echoes.Add(CreateEcho());
            }

            GameManager.Teleport(gameObject, room.StartPoint);
            foreach (GhostEcho e in echoes)
            {
                if (e != null) e.Restart();
            }
            StartRecording();
            onNewAttempt?.Invoke();
            Notify();
        }

        //--leaves a still echo at a point
        public GhostEcho DropEchoAt(Vector2 point)
        {
            if (room == null || room.maxEchoes <= 0) return null;
            ClearRecording();
            positions.Add(point);
            directions.Add(Vector2.down);
            moving.Add(false);
            if (echoes.Count >= room.maxEchoes)
            {
                GhostEcho old = echoes[0];
                echoes.RemoveAt(0);
                if (old != null) Destroy(old.gameObject);
            }
            GhostEcho newOne = CreateEcho();
            echoes.Add(newOne);
            GameSounds.Play(GameSounds.Kind.Echo);
            StartRecording();
            Notify();
            return newOne;
        }

        //--deletes room echoes without moving Eco
        public void ClearRoomEchoes()
        {
            ClearEchoes();
            StartRecording();
            Notify();
        }

        //--leaves a still echo right where Eco is
        private void DropEchoHere()
        {
            if (room.maxEchoes <= 0) return;

            ClearRecording();
            positions.Add(Position());
            directions.Add(lastDir);
            moving.Add(false);

            if (echoes.Count >= room.maxEchoes)
            {
                GhostEcho old = echoes[0];
                echoes.RemoveAt(0);
                if (old != null) Destroy(old.gameObject);
            }
            echoes.Add(CreateEcho());
            GameSounds.Play(GameSounds.Kind.Echo);

            StartRecording();
            onNewAttempt?.Invoke();
            Notify();
        }

        //--deletes all echoes and goes back to room start
        public void RestartRoom()
        {
            if (room == null) return;
            ClearEchoes();
            GameManager.Teleport(gameObject, room.StartPoint);
            StartRecording();
            Notify();
        }

        private void StartRecording()
        {
            ClearRecording();
            previousPos = Position();
        }

        private void ClearRecording()
        {
            positions.Clear();
            directions.Clear();
            moving.Clear();
        }

        private void ClearEchoes()
        {
            foreach (GhostEcho e in echoes)
            {
                if (e != null) Destroy(e.gameObject);
            }
            echoes.Clear();
        }

        private GhostEcho CreateEcho()
        {
            GameObject root = new GameObject("Echo_" + (echoes.Count + 1));
            root.transform.localScale = transform.localScale;
            Vector2 p0 = positions[0];
            root.transform.position = new Vector3(p0.x, p0.y, transform.position.z);

            //--copies Eco's sprite
            SpriteRenderer copy = null;
            if (sr != null)
            {
                GameObject owner = root;
                if (sr.transform != transform)
                {
                    owner = new GameObject(sr.gameObject.name);
                    owner.transform.SetParent(root.transform, false);
                    owner.transform.localPosition = sr.transform.localPosition;
                    owner.transform.localRotation = sr.transform.localRotation;
                    owner.transform.localScale = sr.transform.localScale;
                }
                copy = owner.AddComponent<SpriteRenderer>();
                copy.sprite = sr.sprite;
                copy.sharedMaterial = sr.sharedMaterial;
                copy.sortingLayerID = sr.sortingLayerID;
                copy.sortingOrder = sr.sortingOrder - 1;
                copy.flipX = sr.flipX;
                copy.color = echoColor;

                //--if Eco uses DirectionSprites, the echo too
                DirectionSprites ds = sr.GetComponent<DirectionSprites>();
                if (ds != null)
                {
                    DirectionSprites echoDs = owner.AddComponent<DirectionSprites>();
                    echoDs.front = ds.front;
                    echoDs.back = ds.back;
                    echoDs.right = ds.right;
                    echoDs.left = ds.left;
                    echoDs.squarePerSecond = ds.squarePerSecond;
                }
            }

            //--same animations as Eco
            Animator echoAnim = null;
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                echoAnim = root.AddComponent<Animator>();
                echoAnim.runtimeAnimatorController = anim.runtimeAnimatorController;
            }

            //--echoes have a dim light
            Light2D ecoLight = root.AddComponent<Light2D>();
            ecoLight.lightType = Light2D.LightType.Point;
            ecoLight.color = new Color(0.45f, 1f, 0.9f);
            ecoLight.intensity = 0.7f;
            ecoLight.pointLightInnerRadius = 0.4f;
            ecoLight.pointLightOuterRadius = 2.6f;

            FootMarker feetPos = root.AddComponent<FootMarker>();
            feetPos.feetOffset = stepper.feetOffset;

            GhostEcho echo = root.AddComponent<GhostEcho>();
            echo.Setup(positions.ToArray(), directions.ToArray(), moving.ToArray(),
                           Time.fixedDeltaTime, echoAnim, anim != null ? anim.parameters : null,
                           copy, echoColor, flicker);
            if (room != null) echo.life = room.echoLife;
            return echo;
        }

        private void Notify()
        {
            OnEchoesChanged?.Invoke(echoes.Count, room != null ? room.maxEchoes : 0, room != null);
        }
    }
}
