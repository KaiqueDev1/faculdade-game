using UnityEngine;

namespace Faisca
{
    /// <summary>Coloque um em cada cena para escolher a música dela.</summary>
    public class LevelMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip music;
        [SerializeField, Range(0f, 1f)] private float volume = 0.6f;

        private void Start()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(music, volume);
        }
    }
}
