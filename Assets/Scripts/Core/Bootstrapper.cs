using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Cria automaticamente o prefab "GameSystems" (GameManager + LevelManager + AudioManager)
    /// antes de qualquer cena carregar. Assim dá para apertar Play direto em qualquer fase.
    /// O prefab precisa estar em Assets/Resources/GameSystems.prefab.
    /// </summary>
    public static class Bootstrapper
    {
        private const string PrefabName = "GameSystems";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateGameSystems()
        {
            if (GameManager.Instance != null) return;

            var prefab = Resources.Load<GameObject>(PrefabName);
            if (prefab == null)
            {
                Debug.LogWarning($"Prefab '{PrefabName}' não encontrado em Assets/Resources. Veja docs/MONTAGEM.md.");
                return;
            }

            var go = Object.Instantiate(prefab);
            go.name = PrefabName;
        }
    }
}
