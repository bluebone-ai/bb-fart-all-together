using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    public sealed class MeterBar : MonoBehaviour
    {
        public RectTransform fill;
        public Image fillImage;
        public bool vertical, warnWhenHigh;
        public Color lowColor, highColor;
        public float warnAt;
        public GameObject warnIcon;

        public void Set(float value)
        {
            value = Mathf.Clamp01(value);
            Vector2 anchor = fill.anchorMax;
            if (vertical)
                anchor.y = Mathf.Lerp(fill.anchorMin.y, 1f, value);
            else
                anchor.x = Mathf.Lerp(fill.anchorMin.x, 1f, value);
            fill.anchorMax = anchor;

            if (fillImage)
                fillImage.color = Color.Lerp(lowColor, highColor, value);
            if (warnIcon)
                warnIcon.SetActive(warnWhenHigh && value >= warnAt);
        }
    }
}
