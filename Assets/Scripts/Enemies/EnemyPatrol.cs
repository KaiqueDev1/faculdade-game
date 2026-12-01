using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Inimigo de chão que anda de um lado para o outro e vira quando
    /// encontra uma parede ou a beira de uma plataforma.
    /// </summary>
    [RequireComponent(typeof(Enemy), typeof(Rigidbody2D))]
    public class EnemyPatrol : MonoBehaviour
    {
        [SerializeField] private float speed = 2f;
        [SerializeField] private bool startFacingRight = false;
        [Tooltip("Distância máxima (para cada lado) que ele anda a partir do ponto inicial. 0 = sem limite.")]
        [SerializeField] private float patrolRange = 0f;

        [Header("Sensores")]
        [Tooltip("Filho posicionado à DIREITA e embaixo do inimigo (o script espelha quando ele vira).")]
        [SerializeField] private Transform edgeCheck;
        [SerializeField] private float edgeCheckDistance = 0.5f;
        [SerializeField] private float wallCheckDistance = 0.3f;
        [SerializeField] private LayerMask groundLayer;

        private Enemy enemy;
        private Rigidbody2D rb;
        private Animator anim;
        private Collider2D col;
        private float direction;
        private float startX;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponentInChildren<Animator>();
            col = GetComponent<Collider2D>();
            rb.freezeRotation = true;
            direction = startFacingRight ? 1f : -1f;
            startX = transform.position.x;
            ApplyFacing();
        }

        private void FixedUpdate()
        {
            if (enemy.IsDead) return;

            if (HitWall() || ReachedEdge() || OutOfRange()) Flip();

            rb.linearVelocity = new Vector2(direction * speed, rb.linearVelocity.y);

            if (anim != null) anim.SetFloat(SpeedHash, Mathf.Abs(rb.linearVelocity.x));
        }

        private bool OutOfRange()
        {
            if (patrolRange <= 0f) return false;
            float offset = transform.position.x - startX;
            return (direction > 0f && offset > patrolRange) || (direction < 0f && offset < -patrolRange);
        }

        private bool ReachedEdge()
        {
            if (edgeCheck == null) return false;
            return !Physics2D.Raycast(edgeCheck.position, Vector2.down, edgeCheckDistance, groundLayer);
        }

        private bool HitWall()
        {
            Vector2 origin = col != null ? (Vector2)col.bounds.center : (Vector2)transform.position;
            float halfWidth = col != null ? col.bounds.extents.x : 0.5f;
            return Physics2D.Raycast(origin, new Vector2(direction, 0f), halfWidth + wallCheckDistance, groundLayer);
        }

        private void Flip()
        {
            direction = -direction;
            ApplyFacing();
        }

        // Espelha o objeto inteiro para o edgeCheck também ir para o outro lado.
        // Suposição: o sprite original do inimigo olha para a DIREITA.
        private void ApplyFacing()
        {
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * (direction > 0f ? 1f : -1f);
            transform.localScale = s;
        }

        private void OnDrawGizmosSelected()
        {
            if (edgeCheck == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawLine(edgeCheck.position, edgeCheck.position + Vector3.down * edgeCheckDistance);
        }
    }
}
