using System.Collections;
using UnityEngine;

namespace Repercusion
{
    //--room 3: a prop you can't see until you walk into it
    public class HiddenProp : MonoBehaviour
    {
        private SpriteRenderer[] sprites;
        private float[] alphas;
        private bool shown;
        //--room 3 asks this to know if she already bumped into it
        public bool Shown => shown;

        public void Hide()
        {
            //--the sprite can live on the collider or on its parent
            Transform root = GetComponent<SpriteRenderer>() == null && transform.parent != null && transform.parent.GetComponent<SpriteRenderer>() != null ? transform.parent : transform;
            sprites = root.GetComponentsInChildren<SpriteRenderer>(true);
            alphas = new float[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                alphas[i] = sprites[i].color.a;
                SetAlpha(i, 0f);
            }
        }

        private Collider2D own;

        private void Start() { own = GetComponent<Collider2D>(); }

        //--touch check by distance: works even if Eco moves without physics events
        private void Update()
        {
            if (shown || own == null || EcoLight.Player == null) return;
            foreach (Collider2D c in EcoLight.Player.GetComponentsInChildren<Collider2D>())
            {
                if (c.isTrigger) continue;
                if (own.Distance(c).distance < 0.06f) { Show(); return; }
            }
        }

        private void Show()
        {
            shown = true;
            GameSounds.Play(GameSounds.Kind.Collapse, 0.45f);
            TopDownCamera.Kick(0.12f);
            StartCoroutine(Appear());
        }

        private IEnumerator Appear()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                for (int i = 0; i < sprites.Length; i++) SetAlpha(i, alphas[i] * t);
                yield return null;
            }
            for (int i = 0; i < sprites.Length; i++) SetAlpha(i, alphas[i]);
        }

        private void SetAlpha(int i, float a)
        {
            if (sprites[i] == null) return;
            Color c = sprites[i].color;
            sprites[i].color = new Color(c.r, c.g, c.b, a);
        }
    }
}
