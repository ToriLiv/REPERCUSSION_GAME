using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Events;

namespace Repercusion
{
    //--plate that activates when Eco or an echo has its feet
    [RequireComponent(typeof(Collider2D))]
    public class PressurePlate : MonoBehaviour
    {
        [Header("Visual")]
        public SpriteRenderer visual;
        [FormerlySerializedAs("spriteSuelta")] public Sprite releasedSprite;
        [FormerlySerializedAs("spritePresionada")] public Sprite pressedSprite;
        [FormerlySerializedAs("colorSuelta")] public Color releasedColor = Color.white;
        [FormerlySerializedAs("colorPresionada")] public Color pressedColor = Color.white;

        [Tooltip("Optional: object turned on when pressed (a Light 2D for example)")]
        [FormerlySerializedAs("encenderAlPresionar")] public GameObject lightOnPress;

        [Header("Events (optional)")]
        [FormerlySerializedAs("alPresionar")] public UnityEvent onPress;
        [FormerlySerializedAs("alSoltar")] public UnityEvent onRelease;

        public bool Pressed { get; private set; }

        private Collider2D zone;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
            visual = GetComponent<SpriteRenderer>();
        }

        private void Awake()
        {
            zone = GetComponent<Collider2D>();
            zone.isTrigger = true;
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            Apply(false);
        }

        private void FixedUpdate()
        {
            bool someoneOnTop = false;
            for (int i = 0; i < FootMarker.All.Count; i++)
            {
                FootMarker p = FootMarker.All[i];
                if (p != null && zone.OverlapPoint(p.FeetPoint))
                {
                    someoneOnTop = true;
                    break;
                }
            }

            if (someoneOnTop == Pressed) return;

            Pressed = someoneOnTop;
            Apply(Pressed);
            if (Pressed)
            {
                GameSounds.Play(GameSounds.Kind.Tile, 0.8f);
                onPress?.Invoke();
            }
            else onRelease?.Invoke();
        }

        private void Apply(bool pressed)
        {
            if (visual != null)
            {
                Sprite s = pressed ? pressedSprite : releasedSprite;
                if (s != null) visual.sprite = s;
                visual.color = pressed ? pressedColor : releasedColor;
            }
            if (lightOnPress != null) lightOnPress.SetActive(pressed);
        }
    }
}
