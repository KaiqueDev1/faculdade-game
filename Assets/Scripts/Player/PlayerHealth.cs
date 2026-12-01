using System.Collections;
using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Dano, invencibilidade temporária (piscando), empurrão, queda em buraco e respawn no checkpoint.
    /// Regra: cada dano tira 1 vida. Cair num buraco também tira 1 vida e volta ao último checkpoint.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Dano")]
        [SerializeField] private float invincibilityTime = 1.5f;
        [SerializeField] private float blinkInterval = 0.1f;
        [SerializeField] private Vector2 knockbackVelocity = new Vector2(6f, 8f);
        [SerializeField] private float knockbackDuration = 0.25f;

        [Header("Respawn")]
        [SerializeField] private float respawnDelay = 0.8f;

        [Header("Feedback")]
        [SerializeField] private float cameraShakeDuration = 0.2f;
        [SerializeField] private float cameraShakeStrength = 0.25f;

        private PlayerController controller;
        private SpriteRenderer sprite;
        private Animator anim;
        private Rigidbody2D body;
        private Vector3 respawnPoint;

        private static readonly int HurtHash = Animator.StringToHash("Hurt");
        private static readonly int DeadHash = Animator.StringToHash("IsDead");

        public bool IsInvincible { get; private set; }
        public bool IsDead { get; private set; }

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            anim = GetComponentInChildren<Animator>();
            body = GetComponent<Rigidbody2D>();
            respawnPoint = transform.position; // começo da fase
        }

        public void SetRespawnPoint(Vector3 point) => respawnPoint = point;

        /// <summary>Dano de inimigo ou espinho. sourcePosition define o lado do empurrão.</summary>
        public void TakeDamage(Vector2 sourcePosition)
        {
            if (IsInvincible || IsDead) return;

            PlayHurtFeedback();
            bool stillAlive = GameManager.Instance == null || GameManager.Instance.LoseLife();

            if (!stillAlive)
            {
                Die();
                return;
            }

            float dir = transform.position.x >= sourcePosition.x ? 1f : -1f;
            controller.ApplyKnockback(new Vector2(knockbackVelocity.x * dir, knockbackVelocity.y), knockbackDuration);
            StartCoroutine(InvincibilityRoutine());
        }

        /// <summary>Queda no buraco: ignora invencibilidade e volta ao checkpoint.</summary>
        public void FallIntoPit()
        {
            if (IsDead) return;

            StopAllCoroutines(); // cancela um piscar que estivesse rodando
            if (sprite != null) sprite.enabled = true;
            PlayHurtFeedback();
            bool stillAlive = GameManager.Instance == null || GameManager.Instance.LoseLife();

            if (!stillAlive)
            {
                Die();
                return;
            }

            StartCoroutine(RespawnRoutine());
        }

        private void PlayHurtFeedback()
        {
            AudioManager.Play(Sfx.Hurt);
            if (anim != null) anim.SetTrigger(HurtHash);
            if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(cameraShakeDuration, cameraShakeStrength);
        }

        private void Die()
        {
            IsDead = true;
            controller.SetControlsEnabled(false);
            if (anim != null) anim.SetBool(DeadHash, true);
            // O GameManager cuida de abrir a tela de Game Over.
        }

        private IEnumerator RespawnRoutine()
        {
            IsInvincible = true;
            controller.SetControlsEnabled(false);
            if (sprite != null) sprite.enabled = false;
            body.simulated = false; // para de cair enquanto espera

            yield return new WaitForSeconds(respawnDelay);

            controller.TeleportTo(respawnPoint);
            body.simulated = true;
            if (sprite != null) sprite.enabled = true;
            controller.SetControlsEnabled(true);
            StartCoroutine(InvincibilityRoutine());
        }

        private IEnumerator InvincibilityRoutine()
        {
            IsInvincible = true;
            float t = 0f;

            while (t < invincibilityTime)
            {
                if (sprite != null) sprite.enabled = !sprite.enabled;
                yield return new WaitForSeconds(blinkInterval);
                t += blinkInterval;
            }

            if (sprite != null) sprite.enabled = true;
            IsInvincible = false;
        }
    }
}
