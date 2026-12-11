using TMPro;
using UnityEngine;

namespace FartTogether.UI
{
    public sealed class ProgressTrack : MonoBehaviour
    {
        public RectTransform fill;
        public RectTransform[] markers;

        public void Setup(int count)
        {
            for (int i = 0; i < markers.Length; i++)
            {
                markers[i].gameObject.SetActive(i < count);
                foreach (TMP_Text label in markers[i].GetComponentsInChildren<TMP_Text>(true))
                    if (label.text == "YOU")
                        label.gameObject.SetActive(false);
            }
        }

        public void Set(int index, float value)
        {
            if (index >= markers.Length)
                return;

            RectTransform marker = markers[index];
            marker.anchorMin = new Vector2(value, marker.anchorMin.y);
            marker.anchorMax = new Vector2(value, marker.anchorMax.y);
            marker.anchoredPosition = new Vector2(0f, marker.anchoredPosition.y);
            if (index == 0 && fill)
                fill.anchorMax = new Vector2(value, fill.anchorMax.y);
        }
    }
}
