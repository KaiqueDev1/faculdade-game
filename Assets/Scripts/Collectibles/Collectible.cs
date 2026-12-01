using System.Collections;
using UnityEngine;

namespace Faisca
{
    public enum CollectibleType
    {
        Gem,       // Brasa: vale pontos; a cada 50 dá uma vida extra
        Relic,     // Fragmento da Chama: 3 escondidos por fase
        ExtraLife  // Coração: +1 vida
    }

    /// <summary>
    /// Item coletável com feedback visual (pulinho + partícula) e sonoro.
    /// Precisa de um Collider2D marcado como "Is Trigger".
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Collectible : MonoBehaviour
    {
        [SerializeField] private CollectibleType type = CollectibleType.Gem;
        [SerializeField] private int scoreValue = 10;

        [Header("Feedback visual")]
        [SerializeField] private GameObject pickupEffect;
        [SerializeField] private float popDuration = 0.15f;
        [SerializeField] private float popScale = 1.5f;

        [Header("Flutuação parado")]
        [SerializeField] private bool idleBob = true;
        [SerializeField] private float bobAmplitude = 0.1f;
        [SerializeField] private float bobSpeed = 2f;

        public CollectibleType Type => type;

        private Vector3 startPos;
        private float bobOffset;
        private bool collected;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            startPos = transform.position;
            bobOffset = Random.value * Mathf.PI * 2f; // cada item flutua num tempo diferente
        }

        private void Update()
        {
            if (!idleBob || collected) return;
            float y = Mathf.Sin(Time.time * bobSpeed + bobOffset) * bobAmplitude;
            transform.position = startPos + Vector3.up * y;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || other.GetComponentInParent<PlayerController>() == null) return;
            collected = true;

            ApplyReward();

            if (pickupEffect != null) Instantiate(pickupEffect, transform.position, Quaternion.identity);
            GetComponent<Collider2D>().enabled = false;
            StartCoroutine(PopAndDestroy());
        }

        private void ApplyReward()
        {
            var gm = GameManager.Instance;

            switch (type)
            {
                case CollectibleType.Gem:
                    AudioManager.Play(Sfx.Gem);
                    if (gm != null) gm.AddGem(scoreValue);
                    break;
                case CollectibleType.Relic:
                    AudioManager.Play(Sfx.Relic);
                    if (gm != null) gm.AddRelic(scoreValue);
                    break;
                case CollectibleType.ExtraLife:
                    // O som de vida extra já toca dentro do GameManager.AddLife().
                    if (gm != null) gm.AddLife();
                    if (gm != null) gm.AddScore(scoreValue);
                    break;
            }
        }

        // Cresce rápido e some: o jogador "sente" que pegou.
        private IEnumerator PopAndDestroy()
        {
            Vector3 initial = transform.localScale;
            var sprite = GetComponentInChildren<SpriteRenderer>();
            float t = 0f;

            while (t < popDuration)
            {
                t += Time.deltaTime;
                float k = t / popDuration;
                transform.localScale = Vector3.Lerp(initial, initial * popScale, k);
                if (sprite != null)
                {
                    Color c = sprite.color;
                    c.a = 1f - k;
                    sprite.color = c;
                }
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
