using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FartTogether.UI
{
    public sealed class LevelButton : MonoBehaviour
    {
        public Button button;
        public Image face;
        public TMP_Text number;
        public GameObject lockIcon;
        public Image[] stars;
        public Color unlockedColor, lockedColor, starOn, starOff;

        public void Bind(int level, UnityAction start)
        {
            bool unlocked = level <= LocalGame.Unlocked;
            button.interactable = unlocked;
            if (lockIcon)
                lockIcon.SetActive(!unlocked);
            if (face)
                face.color = unlocked ? unlockedColor : lockedColor;
            if (number)
                number.text = level.ToString();
            for (int i = 0; i < stars.Length; i++)
                stars[i].color = i < LocalGame.Stars(level) ? starOn : starOff;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(start);
        }
    }
}
