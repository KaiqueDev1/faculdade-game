using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Faisca
{
    /// <summary>
    /// Guarda o estado da partida (vidas, pontos, brasas e fragmentos) e avisa
    /// a HUD sempre que algo muda. Fica vivo entre as cenas (DontDestroyOnLoad).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Vidas")]
        [SerializeField] private int startingLives = 3;
        [SerializeField] private int maxLives = 9;

        [Header("Recompensas")]
        [Tooltip("A cada X brasas coletadas o jogador ganha 1 vida extra (0 = desligado).")]
        [SerializeField] private int gemsPerExtraLife = 50;

        [Header("Game Over")]
        [SerializeField] private float gameOverDelay = 1.5f;

        public int Lives { get; private set; }
        public int Score { get; private set; }
        public int Gems { get; private set; }
        public int RelicsThisLevel { get; private set; }
        public int RelicsInLevel { get; private set; }
        public bool IsGameOver { get; private set; }

        // Eventos que a HUD (e quem mais quiser) escuta.
        public event Action<int> LivesChanged;
        public event Action<int> ScoreChanged;
        public event Action<int> GemsChanged;
        public event Action<int, int> RelicsChanged; // (coletados, total da fase)
        public event Action GameOver;

        // "Foto" do estado no começo da fase, usada ao reiniciar a fase.
        private int snapshotScore;
        private int snapshotGems;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            ResetRun();
        }

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        /// <summary>Começa uma partida nova do zero.</summary>
        public void ResetRun()
        {
            Lives = startingLives;
            Score = 0;
            Gems = 0;
            IsGameOver = false;
            snapshotScore = 0;
            snapshotGems = 0;
            RaiseAll();
        }

        /// <summary>Volta pontos e brasas para o valor do início da fase.</summary>
        public void RestoreLevelSnapshot()
        {
            Score = snapshotScore;
            Gems = snapshotGems;
            IsGameOver = false;
            RaiseAll();
        }

        /// <summary>Usado no "Tentar de novo" da tela de Game Over.</summary>
        public void ContinueAfterGameOver()
        {
            Lives = startingLives;
            RestoreLevelSnapshot();
        }

        public void AddScore(int amount)
        {
            Score += amount;
            ScoreChanged?.Invoke(Score);
        }

        public void AddGem(int scoreValue)
        {
            Gems++;
            GemsChanged?.Invoke(Gems);
            AddScore(scoreValue);

            if (gemsPerExtraLife > 0 && Gems % gemsPerExtraLife == 0)
            {
                AddLife();
            }
        }

        public void AddRelic(int scoreValue)
        {
            RelicsThisLevel++;
            RelicsChanged?.Invoke(RelicsThisLevel, RelicsInLevel);
            AddScore(scoreValue);
        }

        public void AddLife()
        {
            if (Lives >= maxLives) return;
            Lives++;
            LivesChanged?.Invoke(Lives);
            AudioManager.Play(Sfx.ExtraLife);
        }

        /// <summary>Tira uma vida. Retorna true se o jogador ainda tem vidas.</summary>
        public bool LoseLife()
        {
            if (IsGameOver) return false;

            Lives = Mathf.Max(0, Lives - 1);
            LivesChanged?.Invoke(Lives);

            if (Lives > 0) return true;

            IsGameOver = true;
            GameOver?.Invoke();
            AudioManager.Play(Sfx.GameOver);
            Invoke(nameof(LoadGameOverScreen), gameOverDelay);
            return false;
        }

        private void LoadGameOverScreen()
        {
            if (LevelManager.Instance != null) LevelManager.Instance.LoadGameOver();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Conta quantos fragmentos existem na fase para a HUD mostrar "x / total".
            RelicsThisLevel = 0;
            RelicsInLevel = 0;
            foreach (var c in FindObjectsByType<Collectible>())
            {
                if (c.Type == CollectibleType.Relic) RelicsInLevel++;
            }

            if (LevelManager.Instance != null && LevelManager.Instance.IsGameplayScene(scene.name))
            {
                snapshotScore = Score;
                snapshotGems = Gems;
            }

            RaiseAll();
        }

        private void RaiseAll()
        {
            LivesChanged?.Invoke(Lives);
            ScoreChanged?.Invoke(Score);
            GemsChanged?.Invoke(Gems);
            RelicsChanged?.Invoke(RelicsThisLevel, RelicsInLevel);
        }
    }
}
