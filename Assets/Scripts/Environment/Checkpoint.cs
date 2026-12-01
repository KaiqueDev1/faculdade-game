using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Fogueira de checkpoint: ao passar por ela, o jogador volta aqui se cair num buraco.
    /// Animator opcional com o parâmetro "Active" (bool) para acender a fogueira.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private Vector2 respawnOffset = new Vector2(0f, 0.5f);
        [SerializeField] private GameObject activateEffect;

        private static readonly int ActiveHash = Animator.StringToHash("Active");
        private bool activated;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (activated) return;

            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null) return;

            activated = true;
            health.SetRespawnPoint(transform.position + (Vector3)respawnOffset);

            AudioManager.Play(Sfx.Checkpoint);
            var anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool(ActiveHash, true);
            if (activateEffect != null) Instantiate(activateEffect, transform.position, Quaternion.identity);
        }
    }
}
