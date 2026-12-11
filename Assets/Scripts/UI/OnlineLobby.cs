using System;
using System.Collections;
using System.Threading.Tasks;
using FartTogether.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    // Drives the original ONLINE panel and the crew lobby over LanSession (same Wi-Fi).
    // Quick Match joins a public room it hears on the network or opens one; robots take the empty seats
    // after 20 seconds. Create Room gives a 4-letter code for friends. Practice starts at once with robots.
    public sealed class OnlineLobby : MonoBehaviour
    {
        private const float AutoStartSeconds = 20f;

        private MenuController menu;
        private Transform canvas;
        private UIPanel onlinePanel, lobbyPanel;
        private TMP_InputField codeInput;
        private TMP_Text title, status, timer, code, onlineHint;
        private GameObject codeBox, codeActions, chatPhrases;
        private Button startButton;
        private Transform[] seats = new Transform[LanSession.MaxSeats];
        private readonly string[] phrases = new string[5];
        private int count;
        private bool quick, busy;
        private float autoStartAt;

        private LanSession Net => LanSession.Ensure();

        public static void Attach(MenuController menu, Transform canvas)
        {
            var lobby = menu.gameObject.AddComponent<OnlineLobby>();
            lobby.menu = menu;
            lobby.canvas = canvas;
            lobby.Setup();
        }

        private void Setup()
        {
            foreach (UIPanel panel in canvas.GetComponentsInChildren<UIPanel>(true))
            {
                if (panel.name == "OnlinePanel")
                    onlinePanel = panel;
                else if (panel.name == "OnlineSearchPanel")
                    lobbyPanel = panel;
            }
            if (!onlinePanel || !lobbyPanel)
                return;

            Hook(canvas, "OnlineCard", () => menu.Open(onlinePanel));
            Transform body = Find(onlinePanel.transform, "Card/Body");
            for (int n = 2; n <= 4; n++)
            {
                int captured = n;
                Hook(body, $"Count{n}", () => SetCount(captured));
            }
            Hook(body, "QuickMatch", QuickMatch);
            Hook(body, "CreateRoom", CreateRoom);
            Hook(body, "Join", JoinRoom);
            Hook(body, "Practice", Practice);
            codeInput = Find(body, "CodeInput")?.GetComponent<TMP_InputField>();
            if (codeInput)
            {
                codeInput.characterLimit = 15;
                codeInput.text = "";
            }
            onlineHint = Find(body, "Subtitle")?.GetComponent<TMP_Text>();
            SetCount(PlayerPrefs.GetInt("ft_online_players", 2));

            Transform lobby = Find(lobbyPanel.transform, "Card/Body");
            title = Find(lobbyPanel.transform, "Card/Header/Title")?.GetComponent<TMP_Text>();
            status = Find(lobby, "Status")?.GetComponent<TMP_Text>();
            timer = Find(lobby, "Timer")?.GetComponent<TMP_Text>();
            codeBox = Find(lobby, "CodeBox")?.gameObject;
            code = Find(lobby, "CodeBox/Code")?.GetComponent<TMP_Text>();
            codeActions = Find(lobby, "CodeActions")?.gameObject;
            chatPhrases = Find(lobby, "ChatPhrases")?.gameObject;
            startButton = Find(lobby, "Start")?.GetComponent<Button>();
            for (int i = 0; i < seats.Length; i++)
                seats[i] = Find(lobby, $"Seats/Seat{i}");
            Hook(lobby, "Start", StartGame);
            Hook(lobby, "Cancel", Cancel);
            Hook(lobbyPanel.transform, "Card/Close", Cancel);
            Hook(lobbyPanel.transform, "Dim", Cancel);
            Hook(lobby, "CodeActions/Copy", CopyCode);
            Transform share = Find(lobby, "CodeActions/Share");
            if (share)
                share.gameObject.SetActive(false);
            Hook(lobby, "ChatButton", () =>
            {
                if (chatPhrases)
                    chatPhrases.SetActive(!chatPhrases.activeSelf);
            });
            for (int i = 0; i < phrases.Length; i++)
            {
                int captured = i;
                phrases[i] = Find(lobby, $"ChatPhrases/Phrase{i}/Label")?.GetComponent<TMP_Text>()?.text ?? "";
                Hook(lobby, $"ChatPhrases/Phrase{i}", () =>
                {
                    Net.SendChat(captured);
                    if (chatPhrases)
                        chatPhrases.SetActive(false);
                });
            }

            LanSession net = Net;
            net.RosterChanged += Refresh;
            net.Closed += OnClosed;
            net.ChatReceived += ShowChat;
            net.ClientReceived += OnClientMessage;
        }

        private void OnDestroy()
        {
            if (!LanSession.Instance)
                return;
            LanSession.Instance.RosterChanged -= Refresh;
            LanSession.Instance.Closed -= OnClosed;
            LanSession.Instance.ChatReceived -= ShowChat;
            LanSession.Instance.ClientReceived -= OnClientMessage;
        }

        private void SetCount(int n)
        {
            count = Mathf.Clamp(n, 2, 4);
            PlayerPrefs.SetInt("ft_online_players", count);
            Transform body = Find(onlinePanel.transform, "Card/Body");
            for (int i = 2; i <= 4; i++)
            {
                Transform t = Find(body, $"Count{i}");
                if (!t)
                    continue;
                t.localScale = Vector3.one * (i == count ? 1.08f : .92f);
                CanvasGroup g = t.GetComponent<CanvasGroup>() ? t.GetComponent<CanvasGroup>() : t.gameObject.AddComponent<CanvasGroup>();
                g.alpha = i == count ? 1f : .55f;
            }
        }

        // ---------------- Actions ----------------

        private void QuickMatch()
        {
            if (busy)
                return;
            StartCoroutine(QuickRoutine());
        }

        private IEnumerator QuickRoutine()
        {
            busy = true;
            quick = true;
            OpenLobby("FINDING CREW", "Connecting...");
            Task<(System.Net.IPAddress address, string code)?> search = Task.Run(() => LanSession.FindPublicRoom(2.5f));
            while (!search.IsCompleted)
                yield return null;
            string error;
            if (search.Result.HasValue && Net.Join(search.Result.Value.address.ToString(), out error))
            {
                busy = false;
                yield break;
            }
            if (!Net.Host(count, true, out error))
                Fail(error);
            autoStartAt = Time.unscaledTime + AutoStartSeconds;
            busy = false;
            Refresh();
        }

        private void CreateRoom()
        {
            quick = false;
            if (Net.Host(count, false, out string error))
                OpenLobby("LAN ROOM", "");
            else
                Fail(error);
            Refresh();
        }

        private void JoinRoom()
        {
            string text = codeInput ? codeInput.text : "";
            if (string.IsNullOrWhiteSpace(text))
            {
                if (onlineHint)
                    onlineHint.text = "Enter the room code";
                return;
            }
            quick = false;
            OpenLobby("LAN ROOM", "Connecting...");
            if (!Net.Join(text, out string error))
                Fail(error);
        }

        private void Practice()
        {
            quick = false;
            if (!Net.Host(count, false, out string error))
            {
                Fail(error);
                return;
            }
            StartGame();
        }

        private void StartGame()
        {
            LanSession net = Net;
            if (!net.IsHost)
                return;
            net.FillWithRobots();
            int level = Mathf.Clamp(LocalGame.Unlocked, 1, LocalGame.LevelCount);
            net.InGame = true;
            net.Broadcast("LOAD", level.ToString());
            LoadGame(level);
        }

        private static void LoadGame(int level)
        {
            LocalGame.Level = level;
            LocalGame.Robots = false;
            LocalGame.Crew = 1;
            LoadingScreen.Load("Gameplay");
        }

        private void Cancel()
        {
            if (LanSession.Instance)
                LanSession.Instance.Leave();
            quick = false;
            menu.Back();
        }

        private void CopyCode()
        {
            if (LanSession.Active)
                GUIUtility.systemCopyBuffer = LanSession.Instance.RoomCode;
            LocalAudio.Play("pop");
        }

        // ---------------- Lobby view ----------------

        private void OpenLobby(string heading, string state)
        {
            if (!lobbyPanel.gameObject.activeSelf)
                menu.Open(lobbyPanel);
            if (title)
                title.text = heading;
            if (status)
                status.text = state;
            if (chatPhrases)
                chatPhrases.SetActive(false);
            foreach (Transform seat in seats)
            {
                Transform bubble = seat ? Find(seat, "ChatBubble") : null;
                if (bubble)
                    bubble.gameObject.SetActive(false);
            }
            Refresh();
        }

        private void Refresh()
        {
            if (!lobbyPanel)
                return;
            LanSession net = LanSession.Instance;
            bool active = LanSession.Active;
            for (int i = 0; i < seats.Length; i++)
            {
                Transform seat = seats[i];
                if (!seat)
                    continue;
                bool shown = active && i < net.SeatCount;
                seat.gameObject.SetActive(shown);
                if (!shown)
                    continue;
                LanSession.Seat s = net.Seats[i];
                SetText(Find(seat, "Name"), s.used ? s.name : "WAITING...");
                SetGraphic(Find(seat, "Avatar/Fill"), s.used ? s.color : new Color(.82f, .82f, .86f));
                SetText(Find(seat, "Avatar/Initial"), s.used && s.name.Length > 0 ? s.name.Substring(0, 1).ToUpperInvariant() : "?");
            }
            if (!active)
                return;
            int used = 0;
            for (int i = 0; i < net.SeatCount; i++)
                if (net.Seats[i].used)
                    used++;
            if (status && !busy)
                status.text = $"{used} / {net.SeatCount} PLAYERS";
            if (title && !busy)
                title.text = quick ? "FINDING CREW" : "ROOM " + net.RoomCode;
            if (codeBox)
                codeBox.SetActive(!quick);
            if (codeActions)
                codeActions.SetActive(!quick && net.IsHost);
            if (code)
                code.text = net.RoomCode;
            if (startButton)
                startButton.gameObject.SetActive(net.IsHost);
        }

        private void Update()
        {
            if (!lobbyPanel)
                return;
            LanSession net = LanSession.Instance;
            // Closing the lobby (Esc, back) leaves the room.
            if (net && LanSession.Active && !net.InGame && !lobbyPanel.gameObject.activeInHierarchy && !busy)
            {
                Debug.Log("[Online] lobby closed, leaving room");
                net.Leave();
            }
            if (!timer || !lobbyPanel.gameObject.activeInHierarchy)
                return;
            if (!LanSession.Active)
            {
                timer.text = busy ? "" : timer.text;
                return;
            }
            if (net.IsHost && quick)
            {
                float left = autoStartAt - Time.unscaledTime;
                timer.text = $"Robots fill empty seats in {Mathf.CeilToInt(Mathf.Max(0f, left))}s";
                if (left <= 0f || net.IsFull)
                    StartGame();
            }
            else
            {
                timer.text = net.IsHost ? "Same Wi-Fi only" : "Waiting for the host";
            }
        }

        private void OnClientMessage(string[] f)
        {
            if (f[0] != "LOAD" || !LanSession.Active)
                return;
            LanSession.Instance.InGame = true;
            LoadGame(int.Parse(f[1]));
        }

        private void OnClosed(string reason)
        {
            if (status)
                status.text = reason;
            StartCoroutine(BackAfter(1.6f));
        }

        private IEnumerator BackAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (lobbyPanel.gameObject.activeInHierarchy)
                menu.Back();
        }

        private void Fail(string reason)
        {
            Debug.Log($"[Online] failed: {reason}");
            busy = false;
            if (status)
                status.text = reason ?? "Room not found";
            StartCoroutine(BackAfter(1.8f));
        }

        private void ShowChat(int seat, int phrase)
        {
            if (seat < 0 || seat >= seats.Length || !seats[seat] || phrase < 0 || phrase >= phrases.Length)
                return;
            Transform bubble = Find(seats[seat], "ChatBubble");
            if (!bubble)
                return;
            TMP_Text label = bubble.GetComponentInChildren<TMP_Text>(true);
            if (label)
                label.text = phrases[phrase];
            StartCoroutine(Bubble(bubble.gameObject));
            LocalAudio.Play("pop");
        }

        private static IEnumerator Bubble(GameObject bubble)
        {
            bubble.SetActive(true);
            CanvasGroup g = bubble.GetComponent<CanvasGroup>();
            if (g)
                g.alpha = 1f;
            yield return new WaitForSecondsRealtime(2.5f);
            bubble.SetActive(false);
        }

        // ---------------- Helpers ----------------

        private static void Hook(Transform root, string path, Action action)
        {
            Button button = Find(root, path)?.GetComponent<Button>();
            if (!button)
                return;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() =>
            {
                Debug.Log($"[Online] button {path}");
                LocalAudio.Play("click");
                action();
            });
        }

        private static Transform Find(Transform root, string path)
        {
            if (!root)
                return null;
            Transform direct = root.Find(path);
            if (direct)
                return direct;
            string[] parts = path.Split('/');
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != parts[0])
                    continue;
                Transform found = parts.Length == 1 ? t : t.Find(string.Join("/", parts, 1, parts.Length - 1));
                if (found)
                    return found;
            }
            return null;
        }

        private static void SetText(Transform t, string text)
        {
            TMP_Text label = t ? t.GetComponent<TMP_Text>() : null;
            if (label)
                label.text = text;
        }

        private static void SetGraphic(Transform t, Color color)
        {
            Graphic g = t ? t.GetComponent<Graphic>() : null;
            if (g)
                g.color = new Color(color.r, color.g, color.b, g.color.a);
        }
    }
}
