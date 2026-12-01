using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Faisca
{
    /// <summary>
    /// Controla a ordem das fases e a troca de cenas (menu, fases, game over, vitória).
    /// Os nomes das cenas precisam bater com os da Build Settings.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("Cenas (iguais aos nomes na Build Settings)")]
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string gameOverScene = "GameOver";
        [SerializeField] private string victoryScene = "Vitoria";
        [SerializeField] private string[] levelScenes = { "Fase1", "Fase2", "Fase3", "Fase4" };

        [Header("Transição")]
        [SerializeField] private float levelCompleteDelay = 2f;

        /// <summary>Índice da última fase jogada (usado no "Tentar de novo").</summary>
        public int CurrentLevelIndex { get; private set; }
        public int LevelCount => levelScenes.Length;

        private bool isLoading;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        // Mantém o índice certo mesmo quando você aperta Play direto numa fase no Editor.
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            int idx = System.Array.IndexOf(levelScenes, scene.name);
            if (idx >= 0) CurrentLevelIndex = idx;
        }

        public bool IsGameplayScene(string sceneName) => System.Array.IndexOf(levelScenes, sceneName) >= 0;

        public void StartNewGame()
        {
            if (GameManager.Instance != null) GameManager.Instance.ResetRun();
            LoadLevel(0);
        }

        public void LoadLevel(int index)
        {
            if (index < 0 || index >= levelScenes.Length)
            {
                Debug.LogWarning($"Fase {index} não existe na lista do LevelManager.");
                return;
            }

            CurrentLevelIndex = index;
            Load(levelScenes[index]);
        }

        /// <summary>Chamado pela saída da fase (LevelExit).</summary>
        public void CompleteLevel()
        {
            if (isLoading) return;
            AudioManager.Play(Sfx.LevelComplete);
            StartCoroutine(CompleteLevelRoutine());
        }

        private IEnumerator CompleteLevelRoutine()
        {
            isLoading = true;
            yield return new WaitForSeconds(levelCompleteDelay);
            isLoading = false;

            int next = CurrentLevelIndex + 1;
            if (next < levelScenes.Length) LoadLevel(next);
            else Load(victoryScene);
        }

        public void RestartLevel()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestoreLevelSnapshot();
            LoadLevel(CurrentLevelIndex);
        }

        public void RetryAfterGameOver()
        {
            if (GameManager.Instance != null) GameManager.Instance.ContinueAfterGameOver();
            LoadLevel(CurrentLevelIndex);
        }

        public void LoadMainMenu() => Load(mainMenuScene);
        public void LoadGameOver() => Load(gameOverScene);

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Load(string sceneName)
        {
            Time.timeScale = 1f; // garante que não fica pausado ao trocar de cena
            SceneManager.LoadScene(sceneName);
        }
    }
}
