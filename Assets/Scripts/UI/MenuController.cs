using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FartTogether.UI
{
    public sealed class MenuController : MonoBehaviour
    {
        public UIPanel modePanel, playersPanel, levelPanel, settingsPanel, quitPanel;
        public TMP_Text playerNameText, avatarInitial, levelBadgeText;
        public Image avatarImage;

        private readonly Stack<UIPanel> panels = new Stack<UIPanel>();

        private void Start()
        {
            Time.timeScale = 1f;
            foreach (UIPanel panel in FindObjectsOfType<UIPanel>(true))
                panel.Show(false);

            DesktopUI.Configure();
            foreach (Canvas canvas in FindObjectsOfType<Canvas>())
            {
                if (!canvas.isRootCanvas || canvas.name != "Canvas")
                    continue;
                RestoreBackgroundEffects(canvas.transform);
                LoadingScreen.Prepare(canvas);
                HomeExtras.Attach(this, canvas.transform);
#if UNITY_WEBGL
                // Inside the Wira app the player's nickname comes from the page (Wira login).
                string wiraName = Web.WebPage.PlayerName;
                if (!string.IsNullOrWhiteSpace(wiraName))
                    LocalGame.PlayerName = wiraName;
                // Browsers cannot open the LAN sockets the online mode uses; the web build is single-device.
                Transform online = canvas.transform.Find("SafeArea/Panels/ModePanel/Card/Body/OnlineCard");
                if (online)
                    online.gameObject.SetActive(false);
                CenterModeCard("AdventureCard", -255f);
                CenterModeCard("RaceCard", 255f);
#else
                OnlineLobby.Attach(this, canvas.transform);
#endif
            }


            if (levelBadgeText)
                levelBadgeText.text = "LEVEL " + LocalGame.Unlocked;
            LocalAudio.Music(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (panels.Count > 0)
                    Back();
                else
                    Open(quitPanel);
            }

            if (Input.GetKeyDown(KeyCode.Return))
            {
                if (panels.Count == 0)
                    OnPlay();
                else if (panels.Peek() == modePanel)
                    SelectMode(0);
                else if (panels.Peek() == levelPanel)
                    StartLevel(LocalGame.Unlocked);
            }
            if (panels.Count > 0 && panels.Peek() == modePanel && Input.GetKeyDown(KeyCode.Alpha2))
                SelectMode(1);
        }

        // The original menu animated its background: sun rays turn slowly, the two wave strips scroll
        // in opposite directions and the bubbles rise (values from the original scene).
        private static void RestoreBackgroundEffects(Transform canvas)
        {
            Transform background = canvas.Find("Background");
            if (!background)
                return;
            Transform rays = background.Find("Sun/Rays");
            if (rays && !rays.GetComponent<Spin>())
                rays.gameObject.AddComponent<Spin>().degreesPerSecond = -8f;
            AddScroll(background.Find("WaveBack"), new Vector2(.025f, 0f));
            AddScroll(background.Find("WaveFront"), new Vector2(-.04f, 0f));
            foreach (Image image in background.GetComponentsInChildren<Image>(true))
                if (image.name.StartsWith("Bubble") && !image.GetComponent<BubbleRise>())
                    image.gameObject.AddComponent<BubbleRise>();
        }

        private static void AddScroll(Transform wave, Vector2 speed)
        {
            if (wave && wave.GetComponent<RawImage>() && !wave.GetComponent<UVScroll>())
                wave.gameObject.AddComponent<UVScroll>().speed = speed;
        }

        private void CenterModeCard(string name, float x)
        {
            foreach (RectTransform child in modePanel.GetComponentsInChildren<RectTransform>(true))
                if (child.name == name)
                    child.anchoredPosition = new Vector2(x, child.anchoredPosition.y);
        }

        public void Open(UIPanel panel)
        {
            if (!panel)
                return;
            if (panels.Count > 0)
                panels.Peek().Show(false);
            panels.Push(panel);
            panel.Show(true);
            LocalAudio.Play("click");
        }

        public void Back()
        {
            if (panels.Count == 0)
                return;
            panels.Pop().Show(false);
            if (panels.Count > 0)
                panels.Peek().Show(true);
            LocalAudio.Play("click");
        }

        public void OnPlay() => Open(modePanel);
        public void OpenSettings() => Open(settingsPanel);

        // As in the original, both offline modes go straight to level select with a single rider;
        // the crew-size panel belongs to online play.
        public void SelectMode(int mode)
        {
            LocalGame.Robots = mode != 0;
            LocalGame.Crew = 1;
            Open(levelPanel);
        }

        public void SelectPlayers(int count)
        {
            LocalGame.Crew = Mathf.Clamp(count, 1, 4);
            Open(levelPanel);
        }

        public void StartLevel(int level)
        {
            if (level > LocalGame.Unlocked)
                return;
            LocalGame.Level = Mathf.Clamp(level, 1, LocalGame.LevelCount);
            LoadingScreen.Load("Gameplay");
        }

        public void QuitGame() => Application.Quit();
    }
}
