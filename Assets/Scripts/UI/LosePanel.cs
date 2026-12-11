using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    public sealed class LosePanel : MonoBehaviour
    {
        public GameplayUI ui;
        public TMP_Text titleText, reasonText, continueSeconds;
        public Button continueButton;
        public Image continueRing;

        public void SetResult(string title, string reason)
        {
            titleText.text = title;
            reasonText.text = reason;
            if (continueRing)
                continueRing.gameObject.SetActive(false);
            if (continueSeconds)
                continueSeconds.gameObject.SetActive(false);
        }

        public void Continue() => ui.ContinueRun();
    }
}
