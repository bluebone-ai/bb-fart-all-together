using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    public sealed class UISwitch : MonoBehaviour
    {
        public Image background;
        public RectTransform knob;
        public Color onColor, offColor;
        public float knobTravel;
        public bool IsOn { get; private set; }

        public void Toggle()
        {
            IsOn = !IsOn;
            background.color = IsOn ? onColor : offColor;
            knob.anchoredPosition = new Vector2(IsOn ? knobTravel : -knobTravel, knob.anchoredPosition.y);
        }
    }
}
