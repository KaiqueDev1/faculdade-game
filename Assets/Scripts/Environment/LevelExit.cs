using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Portal / Fornalha no fim da fase. Pode exigir um número mínimo de Fragmentos.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelExit : MonoBehaviour
    {
        [Tooltip("Fragmentos necessários para abrir a saída (0 = sempre aberta).")]
        [SerializeField] private int requiredRelics = 0;
        [Tooltip("Objeto opcional mostrado quando faltam fragmentos (ex.: placa '3 fragmentos').")]
        [SerializeField] private GameObject lockedHint;

        private bool used;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (used) return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            var gm = GameManager.Instance;
            if (gm != null && gm.RelicsThisLevel < requiredRelics)
            {
                if (lockedHint != null) lockedHint.SetActive(true);
                return;
            }

            used = true;
            player.SetControlsEnabled(false);
            if (LevelManager.Instance != null) LevelManager.Instance.CompleteLevel();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (lockedHint != null && other.GetComponentInParent<PlayerController>() != null)
                lockedHint.SetActive(false);
        }
    }
}
