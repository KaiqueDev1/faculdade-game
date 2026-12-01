using UnityEngine;

namespace Faisca
{
    /// <summary>Esc, P ou Start (controle) pausa o jogo e mostra o painel de pausa.</summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;

        public bool IsPaused { get; private set; }

        private void Start()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
        }

        private void Update()
        {
            if (GameInput.PausePressed)
            {
                if (IsPaused) Resume();
                else Pause();
            }
        }

        public void Pause()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
            IsPaused = true;
            Time.timeScale = 0f;
            if (pausePanel != null) pausePanel.SetActive(true);
        }

        // Os métodos abaixo são ligados nos botões (OnClick) do painel.
        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (pausePanel != null) pausePanel.SetActive(false);
            AudioManager.Play(Sfx.UiClick);
        }

        public void RestartLevel()
        {
            AudioManager.Play(Sfx.UiClick);
            if (LevelManager.Instance != null) LevelManager.Instance.RestartLevel();
        }

        public void GoToMainMenu()
        {
            AudioManager.Play(Sfx.UiClick);
            if (LevelManager.Instance != null) LevelManager.Instance.LoadMainMenu();
        }
    }
}
