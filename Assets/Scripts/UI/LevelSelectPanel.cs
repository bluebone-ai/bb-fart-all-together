using TMPro;
using UnityEngine;

namespace FartTogether.UI
{
    public sealed class LevelSelectPanel : MonoBehaviour
    {
        public MenuController menu;
        public LevelButton[] buttons;
        public TMP_Text subtitle;

        private void OnEnable()
        {
            if (subtitle)
                subtitle.text = LocalGame.Robots ? "VS ROBOTS" : "SOLO";
            for (int i = 0; i < buttons.Length; i++)
            {
                int level = i + 1;
                buttons[i].Bind(level, () => menu.StartLevel(level));
            }
        }
    }
}
