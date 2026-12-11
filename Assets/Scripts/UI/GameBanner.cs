using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    // Message ribbon ("1ST PLACE!", "WATCH OUT!"): pops in with a back-out overshoot, holds,
    // then fades out while drifting up, as in the original.
    public sealed class GameBanner : MonoBehaviour
    {
        public TMP_Text label;
        public Image ribbon;
        public float holdSeconds;

        private RectTransform rect;
        private Vector2 basePos;
        private bool saved;

        public void Show(string text, Color color)
        {
            if (!saved)
            {
                rect = (RectTransform)transform;
                basePos = rect.anchoredPosition;
                saved = true;
            }
            gameObject.SetActive(true);
            StopAllCoroutines();
            label.text = text;
            if (ribbon)
                ribbon.color = color;
            StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            CanvasGroup group = GetComponent<CanvasGroup>();
            if (!group)
                group = gameObject.AddComponent<CanvasGroup>();
            rect.anchoredPosition = basePos;
            group.alpha = 1f;
            for (float t = 0f; t < .25f; t += Time.unscaledDeltaTime)
            {
                rect.localScale = Vector3.one * Mathf.LerpUnclamped(.6f, 1f, Ease.BackOut(t / .25f));
                yield return null;
            }
            rect.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(Mathf.Max(.9f, holdSeconds));
            for (float t = 0f; t < .3f; t += Time.unscaledDeltaTime)
            {
                float k = t / .3f;
                group.alpha = 1f - k;
                rect.anchoredPosition = basePos + Vector2.up * (40f * k);
                yield return null;
            }
            rect.anchoredPosition = basePos;
            gameObject.SetActive(false);
        }
    }
}
