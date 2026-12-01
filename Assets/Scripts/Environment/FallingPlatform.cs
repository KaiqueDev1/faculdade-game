using System.Collections;
using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Plataforma que treme e cai pouco depois de o jogador pisar. Volta depois de um tempo.
    /// Use Rigidbody2D Kinematic.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class FallingPlatform : MonoBehaviour
    {
        [SerializeField] private float delayBeforeFall = 0.5f;
        [SerializeField] private float shakeStrength = 0.05f;
        [SerializeField] private float respawnTime = 3f;

        private Rigidbody2D rb;
        private Collider2D col;
        private SpriteRenderer sprite;
        private Vector3 startPosition;
        private bool triggered;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.freezeRotation = true;
            startPosition = transform.position;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (triggered || collision.collider.GetComponentInParent<PlayerController>() == null) return;

            bool fromAbove = collision.collider.bounds.min.y >= col.bounds.max.y - 0.1f;
            if (fromAbove) StartCoroutine(FallRoutine());
        }

        private IEnumerator FallRoutine()
        {
            triggered = true;

            // Treme para avisar o jogador.
            float t = 0f;
            while (t < delayBeforeFall)
            {
                t += Time.deltaTime;
                transform.position = startPosition + (Vector3)(Random.insideUnitCircle * shakeStrength);
                yield return null;
            }

            transform.position = startPosition;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 3f;

            yield return new WaitForSeconds(1f);
            col.enabled = false;
            if (sprite != null) sprite.enabled = false;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;

            yield return new WaitForSeconds(respawnTime);
            transform.position = startPosition;
            col.enabled = true;
            if (sprite != null) sprite.enabled = true;
            triggered = false;
        }
    }
}
