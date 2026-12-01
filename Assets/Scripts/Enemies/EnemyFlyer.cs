using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Inimigo voador que percorre uma lista de pontos (vai e volta ou em loop),
    /// com uma leve flutuação senoidal. Use Rigidbody2D Kinematic.
    /// </summary>
    [RequireComponent(typeof(Enemy), typeof(Rigidbody2D))]
    public class EnemyFlyer : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float speed = 2.5f;
        [SerializeField] private bool loop = false;
        [SerializeField] private float waitAtPoint = 0.3f;

        [Header("Flutuação")]
        [SerializeField] private float bobAmplitude = 0.15f;
        [SerializeField] private float bobFrequency = 2f;

        private Enemy enemy;
        private Rigidbody2D rb;
        private SpriteRenderer sprite;
        private Vector2[] points;
        private int index;
        private int step = 1;
        private float waitTimer;
        private Vector2 basePosition;

        private void Awake()
        {
            enemy = GetComponent<Enemy>();
            rb = GetComponent<Rigidbody2D>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            // Copia as posições no início: assim os pontos podem ser filhos do inimigo sem andar junto.
            points = new Vector2[waypoints != null ? waypoints.Length : 0];
            for (int i = 0; i < points.Length; i++) points[i] = waypoints[i].position;
            basePosition = rb.position;
        }

        private void FixedUpdate()
        {
            if (enemy.IsDead || points.Length < 2) return;

            if (waitTimer > 0f)
            {
                waitTimer -= Time.fixedDeltaTime;
            }
            else
            {
                Vector2 target = points[index];
                basePosition = Vector2.MoveTowards(basePosition, target, speed * Time.fixedDeltaTime);

                if (sprite != null && Mathf.Abs(target.x - basePosition.x) > 0.01f)
                {
                    // Suposição: o sprite original olha para a DIREITA.
                    sprite.flipX = target.x < basePosition.x;
                }

                if (Vector2.Distance(basePosition, target) < 0.02f) NextPoint();
            }

            float bob = Mathf.Sin(Time.time * bobFrequency * Mathf.PI * 2f) * bobAmplitude;
            rb.MovePosition(basePosition + Vector2.up * bob);
        }

        private void NextPoint()
        {
            waitTimer = waitAtPoint;

            if (loop)
            {
                index = (index + 1) % points.Length;
                return;
            }

            if (index + step >= points.Length || index + step < 0) step = -step;
            index += step;
        }

        private void OnDrawGizmos()
        {
            if (waypoints == null) return;
            Gizmos.color = Color.magenta;
            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                if (waypoints[i] != null && waypoints[i + 1] != null)
                    Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
            }
        }
    }
}
