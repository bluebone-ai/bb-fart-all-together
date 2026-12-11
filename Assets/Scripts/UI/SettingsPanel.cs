using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        public Slider musicSlider, sfxSlider;
        public UISwitch vibrationSwitch, hardModeSwitch;
        public TMP_Text versionText;

        private void Awake()
        {
            musicSlider.onValueChanged.AddListener(value => LocalAudio.MusicVolume = value);
            sfxSlider.onValueChanged.AddListener(value => LocalAudio.SoundVolume = value);
            if (vibrationSwitch)
                BuildLanguageRow(vibrationSwitch.transform.parent);
            if (hardModeSwitch)
                hardModeSwitch.transform.parent.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            musicSlider.SetValueWithoutNotify(LocalAudio.MusicVolume);
            sfxSlider.SetValueWithoutNotify(LocalAudio.SoundVolume);
            if (versionText)
                versionText.text = "v1.0";
            foreach (Button button in GetComponentsInChildren<Button>(true))
                if (button.name == "PrivacyButton" || button.name == "ResetButton")
                    button.gameObject.SetActive(false);
        }

        private void OnDisable() => PlayerPrefs.Save();

        // The vibration row (no vibration on Mac) becomes the language row: its switch is replaced by a
        // button that flips between English and Simplified Chinese.
        private TMP_Text languageLabel;

        private void BuildLanguageRow(Transform row)
        {
            row.name = "Row_LANGUAGE";
            Transform label = row.Find("Label");
            if (label && label.GetComponent<TMP_Text>())
                label.GetComponent<TMP_Text>().text = "LANGUAGE";

            Transform icon = row.Find("IconBg/Icon");
            if (icon)
            {
                icon.gameObject.SetActive(false);
                if (label && label.GetComponent<TMP_Text>())
                {
                    TMP_Text glyph = Instantiate(label.GetComponent<TMP_Text>(), icon.parent, false);
                    glyph.name = "Glyph";
                    glyph.text = "A文";
                    glyph.alignment = TextAlignmentOptions.Center;
                    glyph.enableAutoSizing = false;
                    glyph.fontSize = 34f;
                    var rect = glyph.rectTransform;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = rect.offsetMax = Vector2.zero;
                }
            }

            RectTransform switchRect = vibrationSwitch.GetComponent<RectTransform>();
            Button done = null;
            foreach (Button b in GetComponentsInChildren<Button>(true))
                if (b.name == "DoneButton")
                    done = b;
            if (!done || !switchRect)
                return;

            Button toggle = Instantiate(done, row, false);
            toggle.name = "LanguageButton";
            toggle.onClick = new Button.ButtonClickedEvent();
            toggle.onClick.AddListener(() =>
            {
                Loc.Language = Loc.IsChinese ? Loc.English : Loc.Chinese;
                LocalAudio.Play("click");
                RefreshLanguage();
            });
            var t = (RectTransform)toggle.transform;
            t.anchorMin = switchRect.anchorMin;
            t.anchorMax = switchRect.anchorMax;
            t.pivot = switchRect.pivot;
            t.anchoredPosition = switchRect.anchoredPosition;
            t.sizeDelta = new Vector2(Mathf.Max(260f, switchRect.sizeDelta.x * 2.4f), t.sizeDelta.y * .82f);
            Transform doneIcon = toggle.transform.Find("Icon");
            if (doneIcon)
                doneIcon.gameObject.SetActive(false);
            languageLabel = toggle.GetComponentInChildren<TMP_Text>(true);
            if (languageLabel)
            {
                languageLabel.rectTransform.anchorMin = Vector2.zero;
                languageLabel.rectTransform.anchorMax = Vector2.one;
                languageLabel.rectTransform.offsetMin = languageLabel.rectTransform.offsetMax = Vector2.zero;
                languageLabel.alignment = TextAlignmentOptions.Center;
            }
            vibrationSwitch.gameObject.SetActive(false);
            RefreshLanguage();
            Loc.Attach(languageLabel);
        }

        private void RefreshLanguage()
        {
            if (languageLabel)
                languageLabel.text = Loc.IsChinese ? "简体中文" : "ENGLISH";
        }
    }
}
