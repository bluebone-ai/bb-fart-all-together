using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace FartTogether.UI
{
    public sealed class CountdownOverlay : MonoBehaviour
    {
        public TMP_Text label;
        public RectTransform pop;
        public Color[] numberColors;
        public Color goColor;
        public float stepSeconds = 1f;

        public void Begin(Action go)
        {
            gameObject.SetActive(true);
            StartCoroutine(Count(go));
        }

        private IEnumerator Count(Action go)
        {
            CanvasGroup group = GetComponent<CanvasGroup>();
            if (group)
                group.alpha = 1f;
            for (int value = 3; value > 0; value--)
            {
                label.text = value.ToString();
                if (numberColors.Length >= 3)
                    label.color = numberColors[3 - value];
                LocalAudio.Play("countdown");
                yield return new WaitForSecondsRealtime(stepSeconds);
            }

            label.text = "GO!";
            label.color = goColor;
            LocalAudio.Play("go");
            go();
            yield return new WaitForSecondsRealtime(.5f);
            gameObject.SetActive(false);
        }
    }
}
