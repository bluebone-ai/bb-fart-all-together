using UnityEngine;

namespace FartTogether.UI
{
    public sealed class PausePanel : MonoBehaviour
    {
        public GameObject musicOff, soundOff, vibrationOff;

        private void OnEnable() => UpdateIcons();

        private void UpdateIcons()
        {
            musicOff.SetActive(LocalAudio.MusicVolume <= 0f);
            soundOff.SetActive(LocalAudio.SoundVolume <= 0f);
            if (vibrationOff)
                vibrationOff.transform.parent.gameObject.SetActive(false);
        }

        public void ToggleMusic()
        {
            LocalAudio.MusicVolume = LocalAudio.MusicVolume > 0f ? 0f : .45f;
            UpdateIcons();
            PlayerPrefs.Save();
        }

        public void ToggleSound()
        {
            LocalAudio.SoundVolume = LocalAudio.SoundVolume > 0f ? 0f : .65f;
            UpdateIcons();
            PlayerPrefs.Save();
        }
    }
}
