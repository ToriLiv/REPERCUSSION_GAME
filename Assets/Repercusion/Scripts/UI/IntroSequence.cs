using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;

namespace Repercusion
{
    //--slides style intro
    public class IntroSequence : MonoBehaviour
    {
        [Serializable]
        public class Slide
        {
            [TextArea(2, 4)] [FormerlySerializedAs("texto")] public string text;
            [Tooltip("Optional: drawing for this slide")]
            [FormerlySerializedAs("imagen")] public Sprite image;
            [Tooltip("Seconds it stays after typing ends")]
            [FormerlySerializedAs("espera")] public float wait = 2.5f;
            [Tooltip("Glitch hit when it shows")]
            public bool glitch;
        }

        [FormerlySerializedAs("diapositivas")] public Slide[] slides =
        {
            new Slide { text = "Eco era una científica brillante,\ningeniosa y creativa." },
            new Slide { text = "Quería crear lo que nadie había logrado:\nuna máquina para atravesar el tiempo." },
            new Slide { text = "Estuvo a punto de conseguirlo." },
            new Slide { text = "Y entonces, falló.", glitch = true, wait = 1.5f },
            new Slide { text = "Despertó en un calabozo\nque no existe en ningún tiempo." },
            new Slide { text = "La única salida está sellada con tres llaves." },
            new Slide { text = "Aquí la fuerza no sirve.\nSolo su ingenio…" },
            new Slide { text = "…y los ecos de lo que pudo haber sido.", wait = 3f },
        };

        [Header("Parts (set by the Repercusion menu)")]
        [FormerlySerializedAs("grupo")] public CanvasGroup group;
        [FormerlySerializedAs("texto")] public TMP_Text text;
        [FormerlySerializedAs("imagen")] public UnityEngine.UI.Image image;
        public CanvasGroup flash;
        public GameObject glitch;

        [Header("Pacing")]
        [FormerlySerializedAs("letrasPorSegundo")] public float lettersPerSecond = 38f;
        [FormerlySerializedAs("fundido")] public float fade = 0.6f;
        [Range(0f, 1f)] public float glitchVolume = 0.6f;
        [Range(0f, 1f)] public float typingVolume = 0.35f;
        private AudioClip glitchSound;
        private AudioClip[] keys;
        private AudioSource sfx;

        [Tooltip("Next scene. Empty = next one in the build list")]
        [FormerlySerializedAs("escenaSiguiente")] public string nextScene = "";

        private bool advance;
        private bool finishing;

        private void Start()
        {
            if (flash != null) flash.alpha = 0f;
            if (glitch != null) glitch.SetActive(false);
            StartCoroutine(PlaySlides());
        }

        private void Update()
        {
            if (InputReader.KeyDown(KeyCode.Escape)) { Finish(); return; }
            if (InputReader.Click() || InputReader.KeyDown(KeyCode.Space) || InputReader.KeyDown(KeyCode.Return))
                advance = true;
        }

        private IEnumerator PlaySlides()
        {
            //--content notice first (once per run is fine: the intro plays once)
            Prepare(new Slide { text = "<size=60%>Este juego contiene destellos suaves, sonidos intensos\ny temas sensibles.</size>", wait = 3f });
            text.maxVisibleCharacters = 99999;
            yield return Fade(0f, 1f);
            advance = false;
            for (float w = 0f; w < 3f && !advance; w += Time.deltaTime) yield return null;
            yield return Fade(1f, 0f);

            foreach (Slide d in slides)
            {
                Prepare(d);
                yield return Fade(0f, 1f);
                if (d.glitch) StartCoroutine(Glitch());

                //--type letter by letter
                advance = false;
                text.ForceMeshUpdate();
                int total = text.textInfo.characterCount;
                float t = 0f;
                int lastKey = 0;
                while (text.maxVisibleCharacters < total && !advance)
                {
                    t += Time.deltaTime * lettersPerSecond;
                    text.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(t));
                    //--typewriter: one key every two letters (every letter sounds too busy)
                    if (text.maxVisibleCharacters - lastKey >= 2)
                    {
                        lastKey = text.maxVisibleCharacters;
                        char c = text.textInfo.characterInfo[Mathf.Max(0, lastKey - 1)].character;
                        if (!char.IsWhiteSpace(c)) TypeKey();
                    }
                    yield return null;
                }
                text.maxVisibleCharacters = total;

                //--wait (another click skips)
                advance = false;
                float wait = 0f;
                while (wait < d.wait && !advance)
                {
                    wait += Time.deltaTime;
                    yield return null;
                }

                yield return Fade(1f, 0f);
            }
            Finish();
        }

        private void Prepare(Slide d)
        {
            text.text = d.text;
            text.maxVisibleCharacters = 0;

            bool withImage = image != null && d.image != null;
            if (image != null)
            {
                image.gameObject.SetActive(withImage);
                if (withImage) image.sprite = d.image;
            }
            //--with an image the text goes down
            text.rectTransform.anchoredPosition = new Vector2(0f, withImage ? -330f : 0f);
        }

        private IEnumerator Fade(float since, float until)
        {
            if (group == null) yield break;
            float t = 0f;
            while (t < fade)
            {
                t += Time.deltaTime;
                group.alpha = Mathf.Lerp(since, until, t / fade);
                yield return null;
            }
            group.alpha = until;
        }

        private void TypeKey()
        {
            if (keys == null)
            {
                keys = new AudioClip[4];
                for (int i = 0; i < keys.Length; i++) keys[i] = Resources.Load<AudioClip>("Sonidos/tecla_" + (i + 1));
            }
            AudioClip k = keys[UnityEngine.Random.Range(0, keys.Length)];
            if (k == null) return;
            if (sfx == null) { sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = 0f; }
            sfx.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            sfx.PlayOneShot(k, typingVolume);
        }

        //--soft glitch: one gentle pulse and a small shake, no strobe (safe for photosensitive players)
        private IEnumerator Glitch()
        {
            //--static burst with each glitch (file in Resources/Sonidos/glitch)
            if (glitchSound == null) glitchSound = Resources.Load<AudioClip>("Sonidos/glitch");
            if (glitchSound != null)
            {
                if (sfx == null) { sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = 0f; }
                sfx.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
                sfx.PlayOneShot(glitchSound, glitchVolume);
            }
            if (glitch != null) glitch.SetActive(true);
            Vector2 base_ = text.rectTransform.anchoredPosition;
            float nextJump = 0f;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                if (flash != null) flash.alpha = 0.12f * Mathf.Sin(t / 0.8f * Mathf.PI);
                if (t > nextJump)
                {
                    nextJump = t + 0.12f;
                    text.rectTransform.anchoredPosition = base_ + new Vector2(UnityEngine.Random.Range(-5f, 5f), UnityEngine.Random.Range(-1.5f, 1.5f));
                }
                yield return null;
            }
            if (flash != null) flash.alpha = 0f;
            text.rectTransform.anchoredPosition = base_;
            if (glitch != null) glitch.SetActive(false);
        }

        private void Finish()
        {
            if (finishing) return;
            finishing = true;
            StopAllCoroutines();

            if (!string.IsNullOrEmpty(nextScene))
                SceneManager.LoadScene(nextScene);
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        }
    }
}
