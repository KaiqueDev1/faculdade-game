using UnityEngine;

namespace Faisca
{
    /// <summary>Espinhos, lava, serras: machuca o jogador ao encostar.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hazard : MonoBehaviour
    {
        private void OnTriggerStay2D(Collider2D other) => Hurt(other);
        private void OnCollisionStay2D(Collision2D collision) => Hurt(collision.collider);

        private void Hurt(Collider2D other)
        {
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health != null) health.TakeDamage(transform.position);
        }
    }
}
