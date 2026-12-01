using TMPro;
using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Botões das telas de Menu Principal, Game Over e Vitória.
    /// Ligue os métodos públicos no OnClick de cada botão.
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        [Tooltip("Opcional: mostra a pontuação final (telas de Game Over e Vitória).")]
        [SerializeField] private TMP_Text finalScoreText;

        private void Start()
        {
            Time.timeScale = 1f;
            if (finalScoreText != null && GameManager.Instance != null)
            {
                var gm = GameManager.Instance;
                finalScoreText.text = $"Pontos: {gm.Score}\nBrasas: {gm.Gems}";
            }
        }

        public void Play()
        {
            AudioManager.Play(Sfx.UiClick);
            if (LevelManager.Instance != null) LevelManager.Instance.StartNewGame();
        }

        public void Retry()
        {
            AudioManager.Play(Sfx.UiClick);
            if (LevelManager.Instance != null) LevelManager.Instance.RetryAfterGameOver();
        }

        public void MainMenu()
        {
            AudioManager.Play(Sfx.UiClick);
            if (LevelManager.Instance != null) LevelManager.Instance.LoadMainMenu();
        }

        public void Quit()
        {
            if (LevelManager.Instance != null) LevelManager.Instance.QuitGame();
            else Application.Quit();
        }
    }
}
