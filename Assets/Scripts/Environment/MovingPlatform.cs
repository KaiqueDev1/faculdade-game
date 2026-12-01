using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Plataforma que vai e volta entre dois pontos e carrega o jogador junto.
    /// Use Rigidbody2D Kinematic. Os pontos A e B podem ser objetos vazios na cena.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Transform pointA;
        [SerializeField] private Transform pointB;
        [SerializeField] private float speed = 2f;
        [SerializeField] private float waitAtEnds = 0.5f;

        private Rigidbody2D rb;
        private Vector2 a, b, target;
        private float waitTimer;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            a = pointA != null ? (Vector2)pointA.position : rb.position;
            b = pointB != null ? (Vector2)pointB.position : rb.position;
            target = b;
        }

        private void FixedUpdate()
        {
            if (waitTimer > 0f)
            {
                waitTimer -= Time.fixedDeltaTime;
                return;
            }

            Vector2 next = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);
            rb.MovePosition(next);

            if (Vector2.Distance(next, target) < 0.01f)
            {
                target = target == b ? a : b;
                waitTimer = waitAtEnds;
            }
        }

        // O jogador vira "filho" da plataforma enquanto está em cima dela, então anda junto.
        private void OnCollisionEnter2D(Collision2D collision)
        {
            var player = collision.collider.GetComponentInParent<PlayerController>();
            if (player == null) return;

            bool landedOnTop = collision.collider.bounds.min.y >= GetComponent<Collider2D>().bounds.max.y - 0.1f;
            if (landedOnTop) player.transform.SetParent(transform);
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            var player = collision.collider.GetComponentInParent<PlayerController>();
            if (player != null && player.transform.parent == transform && gameObject.activeInHierarchy)
                player.transform.SetParent(null);
        }

        private void OnDrawGizmos()
        {
            if (pointA == null || pointB == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(pointA.position, pointB.position);
        }
    }
}
