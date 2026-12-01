using System.Collections;
using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Comportamento comum a todo inimigo: machuca o jogador ao encostar e
    /// morre quando o jogador pula em cima (se "canBeStomped" estiver ligado).
    /// O movimento fica em scripts separados (EnemyPatrol, EnemyFlyer).
    ///
    /// Parâmetros esperados no Animator do inimigo: Speed (float), Die (trigger)
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        [SerializeField] private bool canBeStomped = true;
        [SerializeField] private int scoreOnDefeat = 100;
        [SerializeField] private float stompBounceForce = 12f;
        [Tooltip("Tempo para a animação de morte tocar antes de sumir.")]
        [SerializeField] private float destroyDelay = 0.6f;
        [SerializeField] private GameObject defeatEffect;

        private Collider2D col;
        private Animator anim;
        private Rigidbody2D rb;

        private static readonly int DieHash = Animator.StringToHash("Die");

        public bool IsDead { get; private set; }

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            anim = GetComponentInChildren<Animator>();
            rb = GetComponent<Rigidbody2D>();
        }

        private void OnCollisionEnter2D(Collision2D collision) => HandleContact(collision.collider);
        private void OnCollisionStay2D(Collision2D collision) => HandleContact(collision.collider);
        private void OnTriggerEnter2D(Collider2D other) => HandleContact(other);
        private void OnTriggerStay2D(Collider2D other) => HandleContact(other);

        private void HandleContact(Collider2D other)
        {
            if (IsDead) return;

            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsDead) return;

            // Pisão: os pés do jogador estão acima do meio do inimigo.
            bool playerAbove = other.bounds.min.y > col.bounds.center.y;

            if (canBeStomped && playerAbove)
            {
                var controller = health.GetComponent<PlayerController>();
                if (controller != null) controller.Bounce(stompBounceForce);
                Defeat();
            }
            else
            {
                health.TakeDamage(transform.position);
            }
        }

        public void Defeat()
        {
            if (IsDead) return;
            IsDead = true;

            AudioManager.Play(Sfx.Stomp);
            if (GameManager.Instance != null) GameManager.Instance.AddScore(scoreOnDefeat);
            if (anim != null) anim.SetTrigger(DieHash);
            if (defeatEffect != null) Instantiate(defeatEffect, transform.position, Quaternion.identity);

            col.enabled = false;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }

            StartCoroutine(DestroyAfterDelay());
        }

        private IEnumerator DestroyAfterDelay()
        {
            yield return new WaitForSeconds(destroyDelay);
            Destroy(gameObject);
        }
    }
}
