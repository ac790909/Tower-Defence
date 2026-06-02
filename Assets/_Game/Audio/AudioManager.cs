using UnityEngine;
using System.Collections.Generic;

namespace TowerDefense.Audio
{
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;
        public static AudioManager Instance => instance;

        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        private Queue<AudioSource> sfxPool;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            SetupSources();
        }

        public void SetupSources()
        {
            // --- BGM Source ---
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
            }
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;

            // --- SFX Pool ---
            if (sfxPool == null)
                sfxPool = new Queue<AudioSource>();

            // Add pre-allocated sfxSource to the pool if present
            if (sfxSource != null)
            {
                sfxSource.playOnAwake = false;
                sfxSource.loop = false;
                sfxPool.Enqueue(sfxSource);
            }

            // Ensure at least 3 sources in the pool
            while (sfxPool.Count < 3)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                sfxPool.Enqueue(src);
            }
        }

        public void SetBGMVolume(float volume)
        {
            if (bgmSource != null) bgmSource.volume = volume;
        }

        public void SetSFXVolume(float volume)
        {
            foreach (var src in sfxPool)
            {
                if (src != null) src.volume = volume;
            }
        }

        public void PlayBGM(AudioClip clip)
        {
            if (bgmSource != null && clip != null)
            {
                bgmSource.clip = clip;
                bgmSource.Play();
            }
        }

        public void PlaySFX(AudioClip clip)
        {
            if (clip == null) return;

            AudioSource src;
            if (sfxPool.Count > 0)
            {
                src = sfxPool.Dequeue();
            }
            else
            {
                src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
            }

            src.PlayOneShot(clip);
            sfxPool.Enqueue(src);
        }

        public void StopBGM()
        {
            if (bgmSource != null) bgmSource.Stop();
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }
    }
}
