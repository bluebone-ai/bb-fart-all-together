using FartTogether.Game;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FartTogether.UI
{
    public sealed class GameplayUI : MonoBehaviour
    {
        public CanvasGroup hud;
        public TMP_Text levelText, modeText, coinText, positionText;
        public ProgressTrack track;
        public MeterBar gasMeter, heatMeter;
        public GameObject positionBadge, tutorialHint;
        public Image[] lifeIcons;
        public Color lifeOn, lifeOff;
        public RankingBoard ranking;
        public HoldButton tootButton, boostButton, leftButton, rightButton;
        public Image boostCooldownFill;
        public float boostCooldown;
        public CountdownOverlay countdown;
        public GameBanner banner;
        public UIPanel pausePanel, winPanel, losePanel;
        public WinPanel win;
        public LosePanel lose;

        public bool IsRacing { get; private set; }
        public bool HoldCountdown { get; set; }      // online: the host starts the countdown for everyone
        private static bool OnlineGame => Net.LanSession.Active && Net.LanSession.Instance.InGame;
        private static bool OnlineClient => OnlineGame && !Net.LanSession.Instance.IsHost;
        public bool Toot => tootButton.IsHeld;
        public float Steer => (rightButton.IsHeld ? 1f : 0f) - (leftButton.IsHeld ? 1f : 0f);
        private float cooldown;
        private ConfettiFx confetti;
        private bool previousBoost, paused;

        public void Initialize(string[] names, Color[] colors, int lives)
        {
            RestoreEffects();
            DesktopUI.Configure();
            tootButton.primary = KeyCode.Space;
            tootButton.secondary = KeyCode.W;
            leftButton.primary = KeyCode.A;
            leftButton.secondary = KeyCode.LeftArrow;
            rightButton.primary = KeyCode.D;
            rightButton.secondary = KeyCode.RightArrow;
            boostButton.primary = KeyCode.LeftShift;
            boostButton.secondary = KeyCode.RightShift;

            pausePanel.Show(false);
            winPanel.Show(false);
            losePanel.Show(false);
            banner.gameObject.SetActive(false);
            levelText.text = "LEVEL " + LocalGame.Level;
            modeText.text = OnlineGame ? "ONLINE" : LocalGame.Robots ? "VS ROBOTS" : "SOLO";
            track.Setup(LocalGame.Robots ? 4 : 1);
            for (int i = 0; i < (LocalGame.Robots ? 4 : 1); i++)
                SetProgress(i, 0f);
            if (tutorialHint)
                tutorialHint.SetActive(false);
            positionBadge.SetActive(LocalGame.Robots);
            ranking.gameObject.SetActive(LocalGame.Robots);
            if (LocalGame.Robots)
                ranking.Setup(names, colors);
            SetLives(lives);
            SetMeters(1f, 0f);
            SetCoins(0);
            if (!HoldCountdown)
                countdown.Begin(Go);
        }

        private void Go()
        {
            IsRacing = true;
            RaceManager.Instance.SetControls(true);
            if (tutorialHint)
                tutorialHint.SetActive(!LocalGame.Robots && LocalGame.Level == 1);
        }

        private void Update()
        {
            cooldown = Mathf.Max(0f, cooldown - Time.deltaTime);
            if (boostCooldownFill)
                boostCooldownFill.fillAmount = cooldown / Mathf.Max(.01f, boostCooldown);
            if (IsRacing && Toot && tutorialHint && tutorialHint.activeSelf)
                tutorialHint.SetActive(false);
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (paused)
                    Resume();
                else
                    Pause();
            }
        }

        public bool TakeBoost()
        {
            bool current = boostButton.IsHeld;
            bool request = current && !previousBoost && cooldown <= 0f;
            previousBoost = current;
            if (request)
            {
                cooldown = boostCooldown;
                LocalAudio.Play("boost");
            }
            return request;
        }

        public void SetProgress(int index, float value) => track.Set(index, value);
        public void SetMeters(float gas, float heat)
        {
            gasMeter.Set(gas);
            heatMeter.Set(heat);
        }

        public void SetRanking(int[] order)
        {
            ranking.SetOrder(order);
            positionText.text = Ordinal(System.Array.IndexOf(order, 0) + 1);
        }

        public void SetLives(int lives)
        {
            for (int i = 0; i < lifeIcons.Length; i++)
                lifeIcons[i].color = i < lives ? lifeOn : lifeOff;
        }

        public void SetCoins(int coins) => coinText.text = coins.ToString();
        public void Message(string text, Color color) => banner.Show(text, color);
        public void BeginCountdown() => countdown.Begin(Go);

        public void HideLose()
        {
            losePanel.Show(false);
            IsRacing = true;
        }

        // Online games keep running while the pause card is open (the raft is shared).
        public void Pause()
        {
            if (!IsRacing)
                return;
            if (OnlineGame)
            {
                pausePanel.Show(true);
                LocalAudio.Play("click");
                return;
            }
            paused = true;
            IsRacing = false;
            Time.timeScale = 0f;
            LocalAudio.Toot(false);
            pausePanel.Show(true);
            LocalAudio.Play("click");
        }

        public void Resume()
        {
            pausePanel.Show(false);
            if (OnlineGame)
                return;
            paused = false;
            IsRacing = true;
            Time.timeScale = 1f;
        }

        public void Restart() => StartLevel(LocalGame.Level);
        public void NextLevel() => StartLevel(Mathf.Min(LocalGame.Level + 1, LocalGame.LevelCount));

        // Online, only the host picks the next race; it tells everyone to load it.
        private static void StartLevel(int level)
        {
            if (OnlineClient)
                return;
            LocalGame.Level = level;
            if (OnlineGame)
                Net.LanSession.Instance.Broadcast("LOAD", level.ToString());
            Load("Gameplay");
        }

        public void Home()
        {
            if (Net.LanSession.Active)
                Net.LanSession.Instance.Leave();
            Load("MainMenu");
        }

        // Clients only get HOME on the result cards; the host drives retry / next / continue.
        private void HideHostButtons(UIPanel panel)
        {
            if (!OnlineClient)
                return;
            foreach (Button button in panel.GetComponentsInChildren<Button>(true))
                if (button.name.Contains("Next") || button.name.Contains("Restart") || button.name.Contains("Retry")
                    || button.name.Contains("Continue"))
                    button.gameObject.SetActive(false);
        }

        private static void Load(string scene)
        {
            Time.timeScale = 1f;
            LocalAudio.Toot(false);
            LoadingScreen.Load(scene);
        }

        // As in the original: banner first, the raft keeps drifting, and the win card arrives 2 s later
        // together with the confetti cannons.
        public void Win(int stars, int bonus, int place)
        {
            IsRacing = false;
            LocalAudio.Toot(false);
            LocalAudio.Play("win");
            DimControls();
            Message(place > 0 ? Ordinal(place) + " PLACE!" : "LEVEL COMPLETE!", new Color32(110, 214, 46, 255));
            StartCoroutine(ShowWin(stars, bonus, place));
        }

        private System.Collections.IEnumerator ShowWin(int stars, int bonus, int place)
        {
            yield return new WaitForSecondsRealtime(2f);
            winPanel.Show(true);
            win.SetResult(stars, bonus, place);
            HideHostButtons(winPanel);
            if (confetti)
                confetti.Burst();
            LocalAudio.Play("reward");
        }

        private void DimControls()
        {
            foreach (HoldButton button in new[] { tootButton, boostButton, leftButton, rightButton })
            {
                if (!button)
                    continue;
                CanvasGroup group = button.GetComponent<CanvasGroup>();
                if (!group)
                    group = button.gameObject.AddComponent<CanvasGroup>();
                group.alpha = .45f;
            }
        }

        // Restores the animation components the Unity 6 scene had (rays spin, confetti layer).
        private void RestoreEffects()
        {
            Transform rays = winPanel.transform.Find("Card/Rays");
            if (rays && !rays.GetComponent<Spin>())
                rays.gameObject.AddComponent<Spin>().degreesPerSecond = 14f;
            Transform layer = transform.Find("SafeArea/Confetti");
            if (layer)
                confetti = layer.GetComponent<ConfettiFx>() ? layer.GetComponent<ConfettiFx>() : layer.gameObject.AddComponent<ConfettiFx>();
        }

        public void Lose(string title, string reason)
        {
            IsRacing = false;
            lose.SetResult(title, reason);
            losePanel.Show(true);
            HideHostButtons(losePanel);
            LocalAudio.Play("lose");
        }

        public void ContinueRun()
        {
            if (OnlineClient)
                return;
            losePanel.Show(false);
            RaceManager.Instance.Continue();
            Go();
        }

        public static string Ordinal(int place) => place switch
        {
            1 => "1st", 2 => "2nd", 3 => "3rd", _ => place + "th"
        };
    }
}
