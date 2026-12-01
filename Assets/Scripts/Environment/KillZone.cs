using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Área invisível embaixo da fase (buracos). Tira 1 vida e volta ao checkpoint.
    /// Collider2D com "Is Trigger" ligado.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class KillZone : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health != null) health.FallIntoPit();
        }
    }
}
