using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Repercusion
{
    //--esc or P toggles pause
    public class PauseMenu : MonoBehaviour
    {
        [FormerlySerializedAs("panelPausa")] public GameObject pausePanel;
        [FormerlySerializedAs("primerBoton")] public GameObject firstButton;

        [Tooltip("Main menu scene name")]
        [FormerlySerializedAs("escenaMenu")] public string menuScene = "MenuPrincipal";

        public bool IsPaused { get; private set; }

        private void Start()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
        }

        public void OpenOptions()
        {
            OptionsPanel.Show();
        }

        private void Update()
        {
            if (OptionsPanel.Open) return;
            //--no pause menu over the game over or the ending screen
            if (GameOverScreen.Visible || EndScreen.Visible) return;
            if (InstructionCard.IsOpen || InstructionCard.ClosedFrame == Time.frameCount) return;   //--the key that closed the card doesn't also pause
            //--if reading a tablet, Esc closes it
            if (ReadingPanel.IsOpen || Time.frameCount == ReadingPanel.LastClose) return;
            if (InputReader.KeyDown(KeyCode.Escape) || InputReader.KeyDown(KeyCode.P))
            {
                if (IsPaused) Resume();
                else Pause();
            }
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            if (pausePanel != null) pausePanel.SetActive(true);
            if (EventSystem.current != null && firstButton != null)
                EventSystem.current.SetSelectedGameObject(firstButton);
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (pausePanel != null) pausePanel.SetActive(false);
        }

        public void RestartRoom()
        {
            //--reloads the scene; the checkpoint puts her back at the start of this room
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void GoToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuScene);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}
