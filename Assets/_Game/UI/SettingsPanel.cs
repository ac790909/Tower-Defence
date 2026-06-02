using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Audio;

namespace TowerDefense.UI
{
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;

        [Header("Settings")]
        [SerializeField] private Slider bgmVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Toggle muteToggle;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private TMP_Dropdown qualityDropdown;
        [SerializeField] private Button closeButton;

        private void Start()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);

            LoadSettings();
            ApplyVolume();

            if (bgmVolumeSlider != null)
                bgmVolumeSlider.onValueChanged.AddListener(OnBGMVolumeChanged);
            if (sfxVolumeSlider != null)
                sfxVolumeSlider.onValueChanged.AddListener(OnSFXVolumeChanged);
            if (muteToggle != null)
                muteToggle.onValueChanged.AddListener(OnMuteChanged);
            if (fullscreenToggle != null)
                fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
            if (qualityDropdown != null)
                qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
        }

        public void Open()
        {
            if (panelRoot != null)
                panelRoot.SetActive(true);
            LoadSettings();
        }

        public void Close()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);
            SaveSettings();
        }

        private void LoadSettings()
        {
            if (bgmVolumeSlider != null)
                bgmVolumeSlider.value = PlayerPrefs.GetFloat("BGMVolume", 0.8f);
            if (sfxVolumeSlider != null)
                sfxVolumeSlider.value = PlayerPrefs.GetFloat("SFXVolume", 0.8f);
            if (muteToggle != null)
                muteToggle.isOn = PlayerPrefs.GetInt("Muted", 0) == 1;
            if (fullscreenToggle != null)
                fullscreenToggle.isOn = Screen.fullScreen;
            if (qualityDropdown != null)
            {
                int savedQuality = PlayerPrefs.GetInt("QualityLevel", QualitySettings.GetQualityLevel());
                qualityDropdown.value = savedQuality;
            }
        }

        private void SaveSettings()
        {
            PlayerPrefs.Save();
        }

        private void OnBGMVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat("BGMVolume", value);
            ApplyVolume();
        }

        private void OnSFXVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat("SFXVolume", value);
            ApplyVolume();
        }

        private void OnMuteChanged(bool isMuted)
        {
            PlayerPrefs.SetInt("Muted", isMuted ? 1 : 0);
            ApplyVolume();
        }

        private void ApplyVolume()
        {
            float bgm = muteToggle != null && muteToggle.isOn ? 0f : (bgmVolumeSlider?.value ?? 0.8f);
            float sfx = muteToggle != null && muteToggle.isOn ? 0f : (sfxVolumeSlider?.value ?? 0.8f);
            var audioMgr = AudioManager.Instance;
            if (audioMgr != null)
            {
                audioMgr.SetBGMVolume(bgm);
                audioMgr.SetSFXVolume(sfx);
                AudioListener.volume = 1f; // Don't double-attenuate
            }
            else
            {
                AudioListener.volume = bgm;
            }
        }

        private void OnFullscreenChanged(bool isFullscreen)
        {
            Screen.fullScreen = isFullscreen;
            PlayerPrefs.SetInt("Fullscreen", isFullscreen ? 1 : 0);
        }

        private void OnQualityChanged(int index)
        {
            QualitySettings.SetQualityLevel(index, true);
            PlayerPrefs.SetInt("QualityLevel", index);
        }
    }
}
