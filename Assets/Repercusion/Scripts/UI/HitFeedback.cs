using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Repercusion
{
    //--same reaction to every hit in every room: sound, camera hit and Eco blinking
    public class HitFeedback : MonoBehaviour
    {
        private static HitFeedback instance;
        public static bool Blinking { get; private set; }   //--other scripts leave Eco's color alone meanwhile
        private Image flash;

        //--Play mode can start without reloading scripts: never start "blinking"
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart() { Blinking = false; instance = null; }

        public static void Play(EcoLight echo)
        {
            GameSounds.Play(GameSounds.Kind.Trap, 1.25f);
            BackgroundMusic.Duck(0.5f);
            TopDownCamera.Kick(0.25f);
            if (instance == null) Create();
            Blinking = false;
            instance.StopAllCoroutines();   //--no red screen layer: blink, camera and sound are enough
            if (echo != null) instance.StartCoroutine(instance.Blink(echo));
        }

        //--only the red blink (room 2 keeps its own sound and camera)
        public static void BlinkOnly(EcoLight echo)
        {
            if (echo == null) return;
            if (instance == null) Create();
            instance.StartCoroutine(instance.Blink(echo));
        }

        private static void Create()
        {
            GameObject go = new GameObject("HitFeedback");
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 300;
            instance = go.AddComponent<HitFeedback>();
            GameObject img = new GameObject("Flash", typeof(RectTransform));
            img.transform.SetParent(go.transform, false);
            RectTransform r = img.GetComponent<RectTransform>();
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            instance.flash = img.AddComponent<Image>();
            instance.flash.raycastTarget = false;
            instance.flash.color = new Color(0.6f, 0f, 0f, 0f);
        }

        //--one soft red pulse, no strobe
        private IEnumerator Flash()
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                flash.color = new Color(0.6f, 0f, 0f, 0.28f * (1f - t));
                yield return null;
            }
            flash.color = new Color(0.6f, 0f, 0f, 0f);
        }

        //--Eco blinks while she can't be hit again
        private IEnumerator Blink(EcoLight echo)
        {
            SpriteRenderer sr = echo.GetComponentInChildren<SpriteRenderer>();
            if (sr == null) yield break;
            Blinking = true;
            Color c = Color.white;
            for (int i = 0; i < 5; i++)
            {
                sr.color = new Color(1f, 0.25f, 0.25f, c.a);
                yield return new WaitForSeconds(0.08f);
                sr.color = c;
                yield return new WaitForSeconds(0.08f);
            }
            Blinking = false;
        }
    }
}
