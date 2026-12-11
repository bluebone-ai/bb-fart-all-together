using System.Collections;
using UnityEngine;

namespace FartTogether.UI
{
    // Popup panel. Showing fades the panel in while the card pops from 75% with a back-out
    // overshoot, as in the original; hiding is immediate.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UIPanel : MonoBehaviour
    {
        private const float Duration = .28f;

        public RectTransform card;
        public bool fitToScreen;
        public Vector2 fitMargin;

        private Vector3 cardScale;
        private bool scaleSaved;

        public void Show(bool visible)
        {
            CanvasGroup group = GetComponent<CanvasGroup>();
            if (card && !scaleSaved)
            {
                cardScale = card.localScale;
                scaleSaved = true;
            }
            StopAllCoroutines();
            group.blocksRaycasts = visible;
            group.interactable = visible;
            gameObject.SetActive(visible);
            if (card)
                card.localScale = cardScale;
            if (!visible || !gameObject.activeInHierarchy)
            {
                group.alpha = visible ? 1f : 0f;
                return;
            }
            StartCoroutine(Animate(group));
        }

        private IEnumerator Animate(CanvasGroup group)
        {
            for (float t = 0f; t < Duration; t += Time.unscaledDeltaTime)
            {
                float k = t / Duration;
                group.alpha = Mathf.Clamp01(k / .6f);
                if (card)
                    card.localScale = cardScale * Mathf.LerpUnclamped(.75f, 1f, Ease.BackOut(k));
                yield return null;
            }
            group.alpha = 1f;
            if (card)
                card.localScale = cardScale;
        }
    }

    public static class Ease
    {
        public static float BackOut(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            t = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * t * t * t + c1 * t * t;
        }
    }
}
