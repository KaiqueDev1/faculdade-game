using System;
using System.Collections.Generic;
using UnityEngine;

namespace Faisca
{
    /// <summary>Lista de efeitos sonoros do jogo.</summary>
    public enum Sfx
    {
        Jump,
        Land,
        Gem,
        Relic,
        ExtraLife,
        Hurt,
        Stomp,
        Checkpoint,
        LevelComplete,
        GameOver,
        UiClick
    }

    /// <summary>
    /// Toca a trilha sonora e os efeitos. Uso em qualquer script: AudioManager.Play(Sfx.Jump);
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Serializable]
        private class SfxEntry
        {
            public Sfx id;
            [Tooltip("Se tiver mais de um, sorteia um a cada vez (fica menos repetitivo).")]
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume = 1f;
        }

        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private SfxEntry[] effects;

        [Header("Variação")]
        [Tooltip("Variação aleatória de tom para os efeitos não soarem sempre iguais.")]
        [SerializeField, Range(0f, 0.3f)] private float pitchVariation = 0.08f;

        private readonly Dictionary<Sfx, SfxEntry> lookup = new Dictionary<Sfx, SfxEntry>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }

            foreach (var e in effects) lookup[e.id] = e;
        }

        /// <summary>Atalho estático: não quebra se não houver AudioManager na cena.</summary>
        public static void Play(Sfx id)
        {
            if (Instance != null) Instance.PlaySfx(id);
        }

        public void PlaySfx(Sfx id)
        {
            if (!lookup.TryGetValue(id, out var entry) || entry.clips == null || entry.clips.Length == 0) return;

            var clip = entry.clips[UnityEngine.Random.Range(0, entry.clips.Length)];
            sfxSource.pitch = 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
            sfxSource.PlayOneShot(clip, entry.volume);
        }

        public void PlayMusic(AudioClip clip, float volume = 0.6f)
        {
            if (clip == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return; // já está tocando

            musicSource.clip = clip;
            musicSource.volume = volume;
            musicSource.Play();
        }

        public void StopMusic() => musicSource.Stop();
    }
}
