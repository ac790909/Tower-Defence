using UnityEngine;

namespace TowerDefense.Audio
{
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;
        public static AudioManager Instance => instance;

        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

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
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
            }
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }
        }

        public void SetBGMVolume(float volume)
        {
            if (bgmSource != null) bgmSource.volume = volume;
        }

        public void SetSFXVolume(float volume)
        {
            if (sfxSource != null) sfxSource.volume = volume;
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
            if (sfxSource != null && clip != null)
                sfxSource.PlayOneShot(clip);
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
