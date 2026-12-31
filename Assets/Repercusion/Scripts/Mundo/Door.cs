using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Events;

namespace Repercusion
{
    //--door that opens when ALL its plates are pressed
    public class Door : MonoBehaviour
    {
        [Tooltip("All these plates must be pressed to open")]
        [FormerlySerializedAs("placas")] public PressurePlate[] plates;

        [Tooltip("On: plates must be pressed in list order")]
        [FormerlySerializedAs("enOrden")] public bool inOrder = false;

        [Tooltip("If any of these is pressed the door does NOT open (trap plates)")]
        [FormerlySerializedAs("placasProhibidas")] public PressurePlate[] forbiddenPlates;

        [Tooltip("On: once open it stays open")]
        [FormerlySerializedAs("quedarseAbierta")] public bool stayOpen = false;
        [Tooltip("Opened/closed by a script (no plates)")]
        public bool manual = false;

        [Header("Parts")]
        [FormerlySerializedAs("bloqueo")] public Collider2D block;
        public SpriteRenderer visual;
        [FormerlySerializedAs("spriteCerrada")] public Sprite closedSprite;
        [FormerlySerializedAs("spriteAbierta")] public Sprite openSprite;
        [FormerlySerializedAs("colorAbierta")] public Color openColor = new Color(1f, 1f, 1f, 0.35f);

        [Header("Events (optional)")]
        [FormerlySerializedAs("alAbrir")] public UnityEvent onOpen;
        [FormerlySerializedAs("alCerrar")] public UnityEvent onClose;

        public bool IsOpen { get; private set; }

        //--all plates pressed but not in order
        public bool WrongOrder { get; private set; }

        private float[] pressedTime;
        private bool[] wasPressed;

        private Color closedColor = Color.white;

        private void Awake()
        {
            if (block == null)
            {
                foreach (Collider2D c in GetComponents<Collider2D>())
                {
                    if (!c.isTrigger) { block = c; break; }
                }
            }
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            if (visual != null) closedColor = visual.color;
            //--the bars sort by height: when Eco walks behind the gate, the bars cover her (she never goes over them)
            if (visual != null && visual.GetComponent<HeightSorting>() == null)
                HeightSorting.Add(visual.gameObject, -visual.bounds.extents.y);
            Apply(false);
        }

        private void Update()
        {
            if (manual) return;
            if (IsOpen && stayOpen) return;

            bool all = plates != null && plates.Length > 0;
            if (all)
            {
                foreach (PressurePlate p in plates)
                {
                    if (p == null || !p.Pressed) { all = false; break; }
                }
            }

            //--order: each plate has to be pressed after
            if (inOrder && plates != null)
            {
                if (pressedTime == null || pressedTime.Length != plates.Length)
                {
                    pressedTime = new float[plates.Length];
                    wasPressed = new bool[plates.Length];
                }
                for (int i = 0; i < plates.Length; i++)
                {
                    bool now = plates[i] != null && plates[i].Pressed;
                    if (now && !wasPressed[i]) pressedTime[i] = Time.time;
                    wasPressed[i] = now;
                }
                WrongOrder = false;
                if (all)
                {
                    for (int i = 1; i < plates.Length; i++)
                    {
                        if (pressedTime[i] < pressedTime[i - 1]) { all = false; WrongOrder = true; break; }
                    }
                }
            }

            if (all && forbiddenPlates != null)
            {
                foreach (PressurePlate p in forbiddenPlates)
                {
                    if (p != null && p.Pressed) { all = false; break; }
                }
            }

            if (all != IsOpen) SetOpen(all);
        }

        public void SetOpen(bool open)
        {
            if (!open && DebugTools.DoorsOpen) open = true;
            IsOpen = open;
            Apply(open);
            if (Time.timeSinceLevelLoad > 0.5f) GameSounds.Play(GameSounds.Kind.Gate, open ? 1f : 0.6f);
            if (open) onOpen?.Invoke();
            else onClose?.Invoke();
        }

        private void Apply(bool open)
        {
            if (block != null) block.enabled = !open;
            if (visual != null)
            {
                Sprite s = open ? openSprite : closedSprite;
                if (s != null) visual.sprite = s;
                visual.color = open ? openColor : closedColor;
            }
        }
    }
}
