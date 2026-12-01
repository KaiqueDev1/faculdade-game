using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Câmera que segue o jogador suavemente, olha um pouco para frente,
    /// respeita os limites da fase e treme ao levar dano.
    /// (Alternativa: usar o pacote Cinemachine da Unity.)
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        [SerializeField] private Transform target;
        [SerializeField] private Vector2 offset = new Vector2(0f, 1f);
        [SerializeField] private float smoothTime = 0.15f;
        [Tooltip("Quanto a câmera adianta na direção em que o jogador olha.")]
        [SerializeField] private float lookAhead = 1.5f;

        [Header("Limites da fase (opcional)")]
        [SerializeField] private bool useBounds = false;
        [SerializeField] private Vector2 minBounds;
        [SerializeField] private Vector2 maxBounds;

        private Vector3 velocity;
        private float currentLookAhead;
        private float shakeTimer;
        private float shakeStrength;
        private PlayerController player;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (target == null)
            {
                var found = FindAnyObjectByType<PlayerController>();
                if (found != null) target = found.transform;
            }
            if (target != null) player = target.GetComponent<PlayerController>();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float desiredLook = player != null ? (player.FacingRight ? lookAhead : -lookAhead) : 0f;
            currentLookAhead = Mathf.Lerp(currentLookAhead, desiredLook, Time.deltaTime * 3f);

            Vector3 desired = new Vector3(
                target.position.x + offset.x + currentLookAhead,
                target.position.y + offset.y,
                transform.position.z);

            if (useBounds)
            {
                desired.x = Mathf.Clamp(desired.x, minBounds.x, maxBounds.x);
                desired.y = Mathf.Clamp(desired.y, minBounds.y, maxBounds.y);
            }

            Vector3 pos = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                pos += (Vector3)(Random.insideUnitCircle * shakeStrength);
            }

            transform.position = pos;
        }

        public void Shake(float duration, float strength)
        {
            shakeTimer = duration;
            shakeStrength = strength;
        }
    }
}
