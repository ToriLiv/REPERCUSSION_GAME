     using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Repercusion
{
    public class MainMenu : MonoBehaviour
    {
        [Tooltip("Game scene name. Empty = second scene in the build list")]
        [FormerlySerializedAs("escenaJuego")] public string gameScene = "";

        [FormerlySerializedAs("panelBotones")] public GameObject buttonsPanel;
        [FormerlySerializedAs("panelComoJugar")] public GameObject howToPlayPanel;
        [FormerlySerializedAs("primerBoton")] public GameObject firstButton;
        [FormerlySerializedAs("botonCerrarComoJugar")] public GameObject closeHowToPlayButton;

        private void Start()
        {
            Time.timeScale = 1f;
#if UNITY_WEBGL && !UNITY_EDITOR
            //--in the browser a game can't close itself (Application.Quit does nothing and the game looks frozen):
            //--the "Salir" option is hidden in the web version; in Windows it stays
            GameObject quit = GameObject.Find("Option_Quit");
            if (quit != null) quit.SetActive(false);
#endif
            UpdateInstructions();
            ShowButtons();
        }

        private void Update()
        {
            if (OptionsPanel.Open) return;
            if (howToPlayPanel != null && howToPlayPanel.activeSelf && InputReader.KeyDown(KeyCode.Escape))
                ShowButtons();
        }

        public void Play()
        {
            InstructionCard.NewGame();   //--a new game from the menu shows the instruction cards again (retries don't)
            if (!string.IsNullOrEmpty(gameScene))
                SceneManager.LoadScene(gameScene);
            else if (SceneManager.sceneCountInBuildSettings > 1)
                SceneManager.LoadScene(1);
            else
                Debug.LogWarning("Agrega tu escena del juego a File > Build Profiles (Scene List) o escribe su nombre en 'Escena Juego'.");
        }

        public void HowToPlay()
        {
            if (buttonsPanel != null) buttonsPanel.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
            ShowMenuBackground(false);
            Select(closeHowToPlayButton);
        }

        public void OpenOptions()
        {
            OptionsPanel.Show();
        }

        public void ShowButtons()
        {
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
            if (buttonsPanel != null) buttonsPanel.SetActive(true);
            ShowMenuBackground(true);
            Select(firstButton);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        //--menu title, motto and footer hide while showing
        private void ShowMenuBackground(bool see)
        {
            if (howToPlayPanel == null) return;
            Transform root = howToPlayPanel.transform.parent;
            foreach (Transform t in root)
            {
                if (t.gameObject == howToPlayPanel || t.gameObject == buttonsPanel) continue;
                if (t.name == "Firma" || t.name == "Lema" || t.name == "Credit" || t.name == "Tagline" || t.name == "Logo") t.gameObject.SetActive(see);
                //--the text title stays off when the drawn logo replaces it
                else if (t.name == "Titulo" || t.name == "Title") t.gameObject.SetActive(see && root.Find("Logo") == null);
            }
        }

        private float goalBaseSize = -1f;   //--font size of the "Cómo jugar" text as it is in the scene

        private void UpdateInstructions()
        {
            if (howToPlayPanel == null) return;
            foreach (TMPro.TMP_Text t in howToPlayPanel.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (t.name == "Controles" || t.name == "Controls")
                    t.text = "<color=#F5F5F5>W  A  S  D</color><pos=300>Moverte (también con las flechas)\n" +
                             "<color=#F5F5F5>ESC</color><pos=300>Pausa";
                else if (t.name == "Objetivo" || t.name == "Goal")
                {
                    t.text = "Estás atrapada dentro de tu propia mente. Cada sala tiene una salida: al entrar, te dirá cómo abrirla.\n\n" +
                             "Tu <color=#F5F5F5>cordura</color> se gasta con el tiempo y cada vez que un eco te alcanza. Si llega a cero, pierdes.\n\n" +
                             "Los ecos le temen al fuego: escóndete junto a una <color=#F5F5F5>llama encendida</color> y se desvanecerán. El fuego te protege… pero no te cura.\n\n" +
                             "Y si algo te persigue… <color=#F5F5F5>no mires atrás</color>.";   //--the music credit is on the end screen
                    //--more text than before: taller box, tighter lines
                    t.lineSpacing = 0f;
                    t.enableAutoSizing = true;
                    //--wider box (same height, so it never reaches "Volver"): fewer lines, so the letters can be bigger.
                    //--it grows to the RIGHT only, the left edge stays lined up with the controls. Done once
                    if (goalBaseSize < 0f)
                    {
                        goalBaseSize = t.fontSize;
                        RectTransform r = t.rectTransform;
                        const float WIDER = 420f;
                        //--taller too, but only UPWARD (into the empty space under the controls): the bottom edge
                        //--stays where it was, so the text never reaches "Volver"
                        const float TALLER = 80f;
                        r.sizeDelta = new Vector2(r.sizeDelta.x + WIDER, 230f + TALLER);
                        r.anchoredPosition += new Vector2(WIDER * r.pivot.x, TALLER * r.pivot.y);   //--keeps the left and bottom edges in place
                    }
                    //--a real size, not a percentage (the scene size was very small): it shrinks only if the text doesn't fit
                    t.fontSizeMin = 20f;
                    t.fontSizeMax = Mathf.Max(goalBaseSize, 30f);
                }
            }
        }

        private static void Select(GameObject button)
        {
            if (EventSystem.current != null && button != null)
                EventSystem.current.SetSelectedGameObject(button);
        }
    }
}
