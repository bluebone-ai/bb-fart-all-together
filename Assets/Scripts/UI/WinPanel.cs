using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    // Level-complete card. As in the original: empty stars are shown, then each earned star pops in
    // with a little twist and a chime, the coin reward counts up with the coin icon bouncing, and the
    // NEXT button appears last.
    public sealed class WinPanel : MonoBehaviour
    {
        public RectTransform[] stars;
        public TMP_Text subtitle, coinsText;
        public Button nextButton;

        private RectTransform coinIcon;

        public void SetResult(int count, int coins, int place)
        {
            subtitle.text = place > 0 ? GameplayUI.Ordinal(place) + " PLACE!" : "LEVEL COMPLETE!";
            coinsText.text = "+0";
            if (!coinIcon && coinsText.transform.parent)
                coinIcon = coinsText.transform.parent.Find("Coin") as RectTransform;
            foreach (RectTransform star in stars)
            {
                star.gameObject.SetActive(true);
                Transform gold = star.Find("Gold");
                if (gold)
                    gold.localScale = Vector3.zero;
            }
            bool hasNext = LocalGame.Level < LocalGame.LevelCount;
            if (nextButton)
            {
                nextButton.gameObject.SetActive(hasNext);
                nextButton.transform.localScale = Vector3.zero;
                nextButton.interactable = false;
            }
            StopAllCoroutines();
            StartCoroutine(Sequence(count, coins, hasNext));
        }

        private IEnumerator Sequence(int count, int coins, bool hasNext)
        {
            yield return new WaitForSecondsRealtime(.35f);
            for (int i = 0; i < stars.Length && i < count; i++)
            {
                Transform gold = stars[i].Find("Gold");
                if (gold)
                    yield return Pop(gold, i % 2 == 0 ? -10f : 10f);
                LocalAudio.Play("star");
                yield return new WaitForSecondsRealtime(.18f);
            }
            yield return CountTo(0, coins, .7f);
            if (nextButton && hasNext)
            {
                yield return Pop(nextButton.transform, 0f);
                nextButton.interactable = true;
            }
        }

        private static IEnumerator Pop(Transform target, float twist)
        {
            const float duration = .32f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                target.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, Ease.BackOut(k));
                target.localRotation = Quaternion.Euler(0f, 0f, twist * (1f - k));
                yield return null;
            }
            target.localScale = Vector3.one;
            target.localRotation = Quaternion.identity;
        }

        private IEnumerator CountTo(int from, int to, float duration)
        {
            float tick = 0f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                coinsText.text = "+" + Mathf.RoundToInt(Mathf.Lerp(from, to, 1f - (1f - k) * (1f - k)));
                if (coinIcon)
                    coinIcon.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(t * 20f)) * .18f);
                tick -= Time.unscaledDeltaTime;
                if (tick <= 0f && to > from)
                {
                    LocalAudio.Play("coin");
                    tick = .08f;
                }
                yield return null;
            }
            coinsText.text = "+" + to;
            if (coinIcon)
                coinIcon.localScale = Vector3.one;
        }
    }
}
