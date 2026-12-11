using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    // Shop, lucky spin, customize and profile on the home screen. The original controllers (ShopPanel,
    // SpinWheelPanel, CustomizePanel, ProfilePanel) were IL2CPP-only, so this drives the original UI by
    // name. Shop packs are free in this local build and the wheel has one free spin a day (no ads).
    public sealed class HomeExtras : MonoBehaviour
    {
        private MenuController menu;
        private Transform canvas;
        private UIPanel shopPanel, spinPanel, customizePanel, profilePanel;
        private TMP_Text toastLabel;
        private CanvasGroup toast;

        // Customize
        private int tab;
        private Transform customizeBody;
        private Graphic[] crewBody, raftRings, puffs;
        private Color frameOn, frameOff;
        private bool framesRead;
        private TMP_Text previewName;

        // Spin
        private RectTransform wheel;
        private int[] prizes;
        private float[] prizeAngles;
        private Button spinButton;
        private TMP_Text spinTimer, resultAmount;
        private GameObject result, freeBadge;
        private bool spinning;

        // Profile
        private TMP_InputField nameInput;
        private Image[] avatarFaces;
        private int avatarChoice;

        public static void Attach(MenuController menu, Transform canvas)
        {
            var extras = menu.gameObject.AddComponent<HomeExtras>();
            extras.menu = menu;
            extras.canvas = canvas;
            extras.Setup();
        }

        private void Setup()
        {
            foreach (UIPanel panel in canvas.GetComponentsInChildren<UIPanel>(true))
            {
                switch (panel.name)
                {
                    case "ShopPanel": shopPanel = panel; break;
                    case "SpinPanel": spinPanel = panel; break;
                    case "CustomizePanel": customizePanel = panel; break;
                    case "ProfilePanel": profilePanel = panel; break;
                }
            }

            Transform toastRoot = Find(canvas, "Toast");
            if (toastRoot)
            {
                toast = toastRoot.GetComponent<CanvasGroup>();
                toastLabel = toastRoot.GetComponentInChildren<TMP_Text>(true);
            }

            Hook("ShopButton", () => Open(shopPanel));
            Hook("Plus", () => Open(shopPanel));
            Hook("SpinButton", () => Open(spinPanel));
            Hook("CustomizeButton", () => Open(customizePanel));
            Hook("ProfileChip", () => Open(profilePanel));

            Transform spinIcon = Find(canvas, "SpinButton/Icon");
            if (spinIcon)
                spinIcon.gameObject.AddComponent<Spin>().degreesPerSecond = -60f;

            SetupShop();
            SetupSpin();
            SetupCustomize();
            SetupProfile();
            RefreshHome();
            LocalGame.CoinsChanged += RefreshCoins;
        }

        private void OnDestroy() => LocalGame.CoinsChanged -= RefreshCoins;

        private void Open(UIPanel panel)
        {
            if (!panel)
                return;
            if (panel == customizePanel)
                ShowTab(tab);
            if (panel == profilePanel)
                LoadProfile();
            if (panel == spinPanel && result)
                result.SetActive(false);
            menu.Open(panel);
        }

        // ---------------- Shop ----------------

        private void SetupShop()
        {
            if (!shopPanel)
                return;
            for (int i = 0; i < 4; i++)
            {
                Transform pack = Find(shopPanel.transform, $"Pack{i}");
                if (!pack)
                    continue;
                TMP_Text amountText = Find(pack, "Face/Amount")?.GetComponent<TMP_Text>();
                int amount = amountText ? ParseInt(amountText.text) : 0;
                Button buy = Find(pack, "Face/Buy")?.GetComponent<Button>();
                if (!buy)
                    continue;
                TMP_Text label = Find(buy.transform, "Label")?.GetComponent<TMP_Text>();
                if (label)
                    label.text = "FREE";
                Reset(buy).onClick.AddListener(() => ClaimPack(amount));
            }
        }

        private void ClaimPack(int amount)
        {
            LocalGame.AddCoins(amount);
            LocalAudio.Play("coinBurst");
            Toast($"+{amount:N0} COINS");
        }

        // ---------------- Lucky spin ----------------

        private const string NextSpinKey = "NextFreeSpin";

        private void SetupSpin()
        {
            freeBadge = Find(canvas, "SpinButton/FreeBadge")?.gameObject;
            if (!spinPanel)
                return;
            wheel = Find(spinPanel.transform, "WheelHolder/Wheel") as RectTransform;
            result = Find(spinPanel.transform, "Result")?.gameObject;
            resultAmount = result ? Find(result.transform, "Amount")?.GetComponent<TMP_Text>() : null;
            spinTimer = Find(spinPanel.transform, "Timer")?.GetComponent<TMP_Text>();
            spinButton = Find(spinPanel.transform, "SpinNow")?.GetComponent<Button>();
            if (spinButton)
                Reset(spinButton).onClick.AddListener(SpinWheel);
            if (result)
                result.SetActive(false);
            TMP_Text sub = Find(spinPanel.transform, "Card/Body/Sub")?.GetComponent<TMP_Text>();
            if (sub)
                sub.text = "One FREE spin every day.";

            if (!wheel)
                return;
            prizes = new int[8];
            prizeAngles = new float[8];
            for (int i = 0; i < 8; i++)
            {
                Transform prize = Find(wheel, $"Prize{i}");
                if (!prize)
                    continue;
                prizes[i] = ParseInt(Find(prize, "Amount")?.GetComponent<TMP_Text>()?.text);
                Vector2 p = ((RectTransform)prize).anchoredPosition;
                prizeAngles[i] = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
            }
        }

        private static DateTime NextFreeSpin =>
            DateTime.TryParse(PlayerPrefs.GetString(NextSpinKey, ""), null, DateTimeStyles.RoundtripKind, out DateTime t)
                ? t : DateTime.MinValue;

        private static bool SpinReady => DateTime.UtcNow >= NextFreeSpin;

        private void SpinWheel()
        {
            if (spinning || !SpinReady || !wheel)
                return;
            StartCoroutine(SpinRoutine(UnityEngine.Random.Range(0, prizes.Length)));
        }

        private IEnumerator SpinRoutine(int index)
        {
            spinning = true;
            if (result)
                result.SetActive(false);
            PlayerPrefs.SetString(NextSpinKey, DateTime.UtcNow.AddDays(1).ToString("o"));
            PlayerPrefs.Save();
            LocalAudio.Play("whoosh");

            // Land the chosen prize under the pointer at the top (90 degrees), after five full turns.
            float start = wheel.localEulerAngles.z;
            float target = 90f - prizeAngles[index] + UnityEngine.Random.Range(-12f, 12f);
            float end = start + 360f * 5f + Mathf.Repeat(target - start, 360f);
            const float duration = 4f;
            float lastTick = start;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / duration, 3f);
                float angle = Mathf.Lerp(start, end, k);
                wheel.localEulerAngles = new Vector3(0f, 0f, angle);
                if (angle - lastTick >= 45f)
                {
                    LocalAudio.Play("click");
                    lastTick = angle;
                }
                yield return null;
            }
            wheel.localEulerAngles = new Vector3(0f, 0f, end);

            int won = prizes[index];
            LocalGame.AddCoins(won);
            LocalAudio.Play("reward");
            if (result)
            {
                result.SetActive(true);
                if (resultAmount)
                    resultAmount.text = won.ToString("N0");
                result.transform.localScale = Vector3.zero;
                for (float t = 0f; t < .3f; t += Time.unscaledDeltaTime)
                {
                    result.transform.localScale = Vector3.one * Ease.BackOut(t / .3f);
                    yield return null;
                }
                result.transform.localScale = Vector3.one;
            }
            spinning = false;
        }

        // ---------------- Customize ----------------

        private void SetupCustomize()
        {
            if (!customizePanel)
                return;
            customizeBody = Find(customizePanel.transform, "Card/Body");
            Transform stage = Find(customizeBody, "Preview/Stage");
            previewName = Find(customizeBody, "Preview/Name")?.GetComponent<TMP_Text>();
            Transform hint = Find(customizeBody, "Preview/Hint");
            if (hint)
                hint.gameObject.SetActive(false);
            if (stage)
            {
                Transform crewB = Find(stage, "CrewB");
                if (crewB)
                    crewB.gameObject.SetActive(false);
                crewBody = Graphics(Find(stage, "CrewA"), "Body", "Skin");
                raftRings = Graphics(stage, "Ring");
                puffs = Graphics(Find(stage, "Toot"), "Puff0", "Puff1", "Puff2", "Puff3", "Puff4", "Puff5");
            }

            for (int t = 0; t < 3; t++)
            {
                int captured = t;
                Button tabButton = Find(customizeBody, $"Tab{t}")?.GetComponent<Button>();
                if (tabButton)
                    Reset(tabButton).onClick.AddListener(() => ShowTab(captured));
            }
            for (int i = 0; i < 8; i++)
            {
                int captured = i;
                Button item = Find(customizeBody, $"Item{i}")?.GetComponent<Button>();
                if (item)
                    Reset(item).onClick.AddListener(() => OnItem(captured));
            }
        }

        private void ShowTab(int t)
        {
            tab = t;
            if (!customizeBody)
                return;
            for (int i = 0; i < 3; i++)
            {
                Transform tabRoot = Find(customizeBody, $"Tab{i}");
                if (tabRoot)
                    tabRoot.localScale = Vector3.one * (i == t ? 1.06f : .94f);
                CanvasGroup group = tabRoot ? tabRoot.GetComponent<CanvasGroup>() : null;
                if (tabRoot && !group)
                    group = tabRoot.gameObject.AddComponent<CanvasGroup>();
                if (group)
                    group.alpha = i == t ? 1f : .6f;
            }
            RefreshItems();
        }

        private void RefreshItems()
        {
            Cosmetics.Item[] items = Cosmetics.Tabs[tab];
            int equipped = Cosmetics.Equipped(tab);
            if (!framesRead)
            {
                // The scene highlights Item0 (equipped by default); reuse its frame colour for the equipped card.
                Graphic on = Find(customizeBody, "Item0/Frame")?.GetComponent<Graphic>();
                Graphic off = Find(customizeBody, "Item1/Frame")?.GetComponent<Graphic>();
                frameOn = on ? on.color : Color.green;
                frameOff = off ? off.color : Color.white;
                framesRead = true;
            }
            for (int i = 0; i < 8; i++)
            {
                Transform card = Find(customizeBody, $"Item{i}");
                if (!card)
                    continue;
                Cosmetics.Item item = items[i];
                bool owned = Cosmetics.Owned(tab, i);
                SetGraphic(Find(card, "Swatch"), item.Rainbow ? Color.white : item.color);
                SetText(Find(card, "Name"), item.name);
                Transform price = Find(card, "Price");
                if (price)
                {
                    price.gameObject.SetActive(!owned);
                    SetText(Find(price, "Amount"), item.price.ToString("N0"));
                }
                Graphic frame = Find(card, "Frame")?.GetComponent<Graphic>();
                if (frame)
                    frame.color = i == equipped ? frameOn : frameOff;
                Transform check = Find(card, "Equipped");
                if (check)
                    check.gameObject.SetActive(i == equipped);
            }
            RefreshPreview();
        }

        private void OnItem(int index)
        {
            Cosmetics.Item item = Cosmetics.Tabs[tab][index];
            if (Cosmetics.Owned(tab, index))
            {
                Cosmetics.Equip(tab, index);
                LocalAudio.Play("pop");
            }
            else if (LocalGame.TrySpend(item.price))
            {
                Cosmetics.Buy(tab, index);
                LocalAudio.Play("coinBurst");
                Toast($"{item.name.ToUpperInvariant()} UNLOCKED!");
            }
            else
            {
                LocalAudio.Play("error");
                Toast("NOT ENOUGH COINS");
                return;
            }
            RefreshItems();
        }

        private void RefreshPreview()
        {
            if (previewName)
                previewName.text = Cosmetics.Current(tab).name.ToUpperInvariant();
        }

        private void Update()
        {
            // Preview colours (rainbow toot animates), spin timer and the home FREE badge.
            if (customizePanel && customizePanel.gameObject.activeInHierarchy)
            {
                Tint(crewBody, Cosmetics.Display(Cosmetics.Current(Cosmetics.Character)));
                Tint(raftRings, Cosmetics.Display(Cosmetics.Current(Cosmetics.Raft)));
                Tint(puffs, Cosmetics.Display(Cosmetics.Current(Cosmetics.Toot)));
            }
            bool ready = SpinReady;
            if (freeBadge)
                freeBadge.SetActive(ready);
            if (spinButton)
            {
                spinButton.interactable = ready && !spinning;
                CanvasGroup g = spinButton.GetComponent<CanvasGroup>();
                if (!g)
                    g = spinButton.gameObject.AddComponent<CanvasGroup>();
                g.alpha = spinButton.interactable ? 1f : .5f;
            }
            if (spinTimer)
            {
                TimeSpan left = NextFreeSpin - DateTime.UtcNow;
                spinTimer.text = ready ? "Your free spin is ready!" : $"Next free spin in {left:hh\\:mm\\:ss}";
            }
        }

        // ---------------- Profile ----------------

        private void SetupProfile()
        {
            if (!profilePanel)
                return;
            Transform body = Find(profilePanel.transform, "Card/Body");
            nameInput = Find(body, "NameInput")?.GetComponent<TMP_InputField>();
            if (nameInput)
                nameInput.characterLimit = 12;
            avatarFaces = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                Transform avatar = Find(body, $"Avatar{i}");
                if (!avatar)
                    continue;
                avatarFaces[i] = Find(avatar, "Face")?.GetComponent<Image>();
                int captured = i;
                Button button = avatar.GetComponent<Button>();
                if (button)
                    Reset(button).onClick.AddListener(() => ChooseAvatar(captured));
            }
            Button save = Find(body, "SaveButton")?.GetComponent<Button>();
            if (save)
                Reset(save).onClick.AddListener(SaveProfile);
        }

        public Color AvatarColor(int index) =>
            avatarFaces != null && index >= 0 && index < avatarFaces.Length && avatarFaces[index]
                ? avatarFaces[index].color : new Color32(98, 201, 66, 255);

        private void LoadProfile()
        {
            if (nameInput)
                nameInput.text = LocalGame.PlayerName;
            ChooseAvatar(LocalGame.AvatarIndex);
        }

        private void ChooseAvatar(int index)
        {
            avatarChoice = index;
            if (!profilePanel)
                return;
            Transform body = Find(profilePanel.transform, "Card/Body");
            for (int i = 0; i < 8; i++)
            {
                Transform selected = Find(body, $"Avatar{i}/Selected");
                if (selected)
                    selected.gameObject.SetActive(i == index);
            }
            SetGraphic(Find(body, "Avatar/Fill"), AvatarColor(index));
            SetText(Find(body, "Avatar/Initial"), Initial(nameInput ? nameInput.text : LocalGame.PlayerName));
        }

        private void SaveProfile()
        {
            if (nameInput)
                LocalGame.PlayerName = nameInput.text;
            LocalGame.AvatarIndex = avatarChoice;
            LocalAudio.Play("pop");
            RefreshHome();
            menu.Back();
        }

        private void RefreshHome()
        {
            Transform chip = Find(canvas, "ProfileChip");
            if (chip)
            {
                SetText(Find(chip, "Name"), LocalGame.PlayerName);
                SetText(Find(chip, "Level"), "LEVEL " + LocalGame.Unlocked);
                SetText(Find(chip, "Avatar/Initial"), Initial(LocalGame.PlayerName));
                SetGraphic(Find(chip, "Avatar/Fill"), AvatarColor(LocalGame.AvatarIndex));
            }
            RefreshCoins();
        }

        private void RefreshCoins()
        {
            foreach (CoinBar bar in canvas.GetComponentsInChildren<CoinBar>(true))
                if (bar.amount)
                    bar.amount.text = LocalGame.Coins.ToString("N0");
        }

        // ---------------- Helpers ----------------

        private Coroutine toastRoutine;

        private void Toast(string message)
        {
            if (!toast || !toastLabel)
                return;
            toastLabel.text = message;
            if (toastRoutine != null)
                StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine());
        }

        private IEnumerator ToastRoutine()
        {
            toast.gameObject.SetActive(true);
            toast.transform.SetAsLastSibling();
            toast.blocksRaycasts = false;
            for (float t = 0f; t < .2f; t += Time.unscaledDeltaTime)
            {
                toast.alpha = t / .2f;
                yield return null;
            }
            toast.alpha = 1f;
            yield return new WaitForSecondsRealtime(1.8f);
            for (float t = 0f; t < .3f; t += Time.unscaledDeltaTime)
            {
                toast.alpha = 1f - t / .3f;
                yield return null;
            }
            toast.alpha = 0f;
        }

        private void Hook(string name, Action action)
        {
            Transform t = Find(canvas, name);
            Button button = t ? t.GetComponent<Button>() : null;
            if (button)
                Reset(button).onClick.AddListener(() =>
                {
                    LocalAudio.Play("click");
                    action();
                });
        }

        // Drops the scene's dead persistent calls (their targets were IL2CPP-only scripts).
        private static Button Reset(Button button)
        {
            button.onClick = new Button.ButtonClickedEvent();
            return button;
        }

        private static string Initial(string name) =>
            string.IsNullOrEmpty(name) ? "P" : name.Trim().Substring(0, 1).ToUpperInvariant();

        private static int ParseInt(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0;
            string digits = new string(Array.FindAll(text.ToCharArray(), char.IsDigit));
            return int.TryParse(digits, out int value) ? value : 0;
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

        private static Graphic[] Graphics(Transform root, params string[] names)
        {
            if (!root)
                return Array.Empty<Graphic>();
            var list = new System.Collections.Generic.List<Graphic>();
            foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true))
                if (Array.IndexOf(names, g.name) >= 0)
                    list.Add(g);
            return list.ToArray();
        }

        private static void Tint(Graphic[] graphics, Color color)
        {
            if (graphics == null)
                return;
            foreach (Graphic g in graphics)
                if (g)
                    g.color = new Color(color.r, color.g, color.b, g.color.a);
        }

        private static void SetGraphic(Transform t, Color color)
        {
            Graphic g = t ? t.GetComponent<Graphic>() : null;
            if (g)
                g.color = new Color(color.r, color.g, color.b, g.color.a);
        }

        private static void SetText(Transform t, string text)
        {
            TMP_Text label = t ? t.GetComponent<TMP_Text>() : null;
            if (label)
                label.text = text;
        }
    }
}
