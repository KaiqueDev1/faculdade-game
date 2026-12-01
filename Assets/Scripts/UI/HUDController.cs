using System.Collections;
using TMPro;
using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// HUD da fase: vidas, pontos, brasas e fragmentos. Atualiza sozinha ouvindo o GameManager
    /// e dá um "pulinho" no texto que mudou (feedback visual).
    /// Usa TextMeshPro (Window > TextMeshPro > Import TMP Essential Resources).
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private TMP_Text livesText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text gemsText;
        [SerializeField] private TMP_Text relicsText;

        [Header("Nome da fase (some depois de alguns segundos)")]
        [SerializeField] private TMP_Text levelNameText;
        [SerializeField] private string levelName = "Fase 1 - Floresta Cinzenta";
        [SerializeField] private float levelNameDuration = 2.5f;

        [Header("Pulinho ao mudar")]
        [SerializeField] private float punchScale = 1.3f;
        [SerializeField] private float punchDuration = 0.15f;

        private GameManager gm;

        private void OnEnable()
        {
            gm = GameManager.Instance;
            if (gm == null) return;

            gm.LivesChanged += UpdateLives;
            gm.ScoreChanged += UpdateScore;
            gm.GemsChanged += UpdateGems;
            gm.RelicsChanged += UpdateRelics;

            // Valores atuais logo ao abrir.
            SetText(livesText, $"x {gm.Lives}", false);
            SetText(scoreText, gm.Score.ToString("D6"), false);
            SetText(gemsText, $"x {gm.Gems}", false);
            SetText(relicsText, $"{gm.RelicsThisLevel}/{gm.RelicsInLevel}", false);
        }

        private void OnDisable()
        {
            if (gm == null) return;
            gm.LivesChanged -= UpdateLives;
            gm.ScoreChanged -= UpdateScore;
            gm.GemsChanged -= UpdateGems;
            gm.RelicsChanged -= UpdateRelics;
        }

        private void Start()
        {
            if (levelNameText != null) StartCoroutine(ShowLevelName());
        }

        private void UpdateLives(int lives) => SetText(livesText, $"x {lives}", true);
        private void UpdateScore(int score) => SetText(scoreText, score.ToString("D6"), true);
        private void UpdateGems(int gems) => SetText(gemsText, $"x {gems}", true);
        private void UpdateRelics(int got, int total) => SetText(relicsText, $"{got}/{total}", true);

        private void SetText(TMP_Text label, string value, bool punch)
        {
            if (label == null || label.text == value) return;
            label.text = value;
            if (punch && isActiveAndEnabled) StartCoroutine(Punch(label.transform));
        }

        private IEnumerator Punch(Transform t)
        {
            float time = 0f;
            while (time < punchDuration)
            {
                time += Time.unscaledDeltaTime;
                float k = Mathf.Sin(time / punchDuration * Mathf.PI); // 0 -> 1 -> 0
                t.localScale = Vector3.one * Mathf.Lerp(1f, punchScale, k);
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        private IEnumerator ShowLevelName()
        {
            levelNameText.text = levelName;
            levelNameText.alpha = 1f;
            yield return new WaitForSeconds(levelNameDuration);

            for (float a = 1f; a > 0f; a -= Time.deltaTime * 2f)
            {
                levelNameText.alpha = a;
                yield return null;
            }
            levelNameText.alpha = 0f;
        }
    }
}
