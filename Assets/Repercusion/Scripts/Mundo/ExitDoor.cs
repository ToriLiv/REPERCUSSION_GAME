using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;

namespace Repercusion
{
    //--center door
    public class ExitDoor : MonoBehaviour
    {
        [FormerlySerializedAs("bloqueo")] public Collider2D block;
        public SpriteRenderer visual;
        [FormerlySerializedAs("spriteAbierta")] public Sprite openSprite;
        [FormerlySerializedAs("colorAbierta")] public Color openColor = new Color(1f, 1f, 1f, 0.35f);

        [FormerlySerializedAs("mensajeFaltan")] public string missingMessage = "La puerta está sellada. Te faltan {0} llaves";
        [FormerlySerializedAs("mensajeFaltaUna")] public string oneMissingMessage = "La puerta está sellada. Te falta 1 llave";
        [FormerlySerializedAs("mensajeFinal")] public string finalMessage = "Escapaste. Fin de la demo";

        [Tooltip("Optional: scene loaded on exit. Empty = nothing")]
        [FormerlySerializedAs("escenaAlTerminar")] public string sceneOnFinish = "";
        [FormerlySerializedAs("esperaAntesDeCargar")] public float delayBeforeLoad = 3f;

        private bool open;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (open || other.GetComponentInParent<EcoLight>() == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            if (gm.HasAllKeys)
            {
                open = true;
                if (block != null) block.enabled = false;
                if (visual != null)
                {
                    if (openSprite != null) visual.sprite = openSprite;
                    visual.color = openColor;
                }
                GameManager.Message(finalMessage, delayBeforeLoad + 1f);
                GameSounds.Play(GameSounds.Kind.Gate);
                if (!string.IsNullOrEmpty(sceneOnFinish)) Invoke(nameof(Load), delayBeforeLoad);
            }
            else
            {
                int missing = gm.keysNeeded - gm.Keys;
                GameManager.Message(missing == 1 ? oneMissingMessage : string.Format(missingMessage, missing));
            }
        }

        private void Load()
        {
            SceneManager.LoadScene(sceneOnFinish);
        }
    }
}
