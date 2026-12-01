using UnityEngine;

namespace Faisca
{
    /// <summary>
    /// Marca uma área escalável (cipó, escada, parede de musgo).
    /// Precisa de um Collider2D com "Is Trigger" ligado cobrindo a área.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Climbable : MonoBehaviour
    {
        private void Reset() => GetComponent<Collider2D>().isTrigger = true;
    }
}
