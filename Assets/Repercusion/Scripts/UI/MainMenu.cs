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

        private void UpdateInstructions()
        {
            if (howToPlayPanel == null) return;
            foreach (TMPro.TMP_Text t in howToPlayPanel.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (t.name == "Controles" || t.name == "Controls")
                    t.text = "<color=#F5F5F5>W  A  S  D</color><pos=300>Moverte (también con las flechas)\n" +
                             "<color=#F5F5F5>E</color><pos=300>Mirar lo que tienes enfrente\n" +
                             "<color=#F5F5F5>ESC</color><pos=300>Pausa";
                else if (t.name == "Objetivo" || t.name == "Goal")
                {
                    t.text = "Estás atrapada en tus propios recuerdos. Cada sala tiene una salida: descubre cómo abrirla.\n\n" +
                             "Tu <color=#F5F5F5>cordura</color> se gasta con el tiempo y cada vez que un eco te alcanza. Si llega a cero, pierdes.\n\n" +
                             "Los ecos le temen al fuego: escóndete junto a una <color=#F5F5F5>llama encendida</color> y se desvanecerán.\n\n" +
                             "Y si algo te persigue… <color=#F5F5F5>no mires atrás</color>.\n\n<size=70%>Música: Kevin MacLeod (incompetech.com) · CC BY 4.0</size>";
                    //--more text than before: taller box, tighter lines
                    t.lineSpacing = 0f;
                    t.rectTransform.sizeDelta = new Vector2(t.rectTransform.sizeDelta.x, 230f);
                    t.enableAutoSizing = true;
                    t.fontSizeMin = 16f;
                    t.fontSizeMax = t.fontSize;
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
