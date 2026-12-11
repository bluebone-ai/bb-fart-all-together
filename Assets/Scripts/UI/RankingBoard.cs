using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    public sealed class RankingBoard : MonoBehaviour
    {
        public RectTransform[] rows;
        public TMP_Text[] rankTexts, nameTexts;
        public Image[] dots;
        public float rowStep;

        private Vector2 top;

        public void Setup(string[] names, Color[] colors)
        {
            top = rows[0].anchoredPosition;
            for (int i = 0; i < rows.Length; i++)
            {
                nameTexts[i].text = names[i];
                if (i > 0)
                    dots[i].color = colors[i - 1];
            }
        }

        public void SetOrder(int[] racersByRank)
        {
            for (int i = 0; i < racersByRank.Length && i < rows.Length; i++)
            {
                int racer = racersByRank[i];
                rankTexts[racer].text = (i + 1).ToString();
                rows[racer].anchoredPosition = top - Vector2.up * (i * rowStep);
            }
        }
    }
}
