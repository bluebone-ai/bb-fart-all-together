using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FartTogether.UI
{
    // The original LoadingScreen prefab could not be ported from Unity 6, so this rebuilds it from the
    // main menu's own background and logo: logo on the right, a green progress bar with "LOADING..." and a
    // percentage, and one of the original tips underneath. Shown for at least 1.5 s, as in the original.
    public sealed class LoadingScreen : MonoBehaviour
    {
        private const float MinDuration = 1.5f;

        private static readonly string[] Tips =
        {
            "Tip: Short toots save gas!",
            "Tip: Toot from the back to go forward.",
            "Tip: Too much gas makes your bum overheat.",
            "Tip: Work together. Blame each other later.",
        };

        private static LoadingScreen instance;
        private CanvasGroup group;
        private RectTransform fill;
        private TMP_Text percent, tip;

        public static bool Busy { get; private set; }

        // Called from the main menu; builds the overlay once and keeps it across scenes.
        public static void Prepare(Canvas menuCanvas)
        {
            if (instance || !menuCanvas)
                return;

            var root = new GameObject("LoadingScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasGroup));
            DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            CopyScaler(menuCanvas.GetComponent<CanvasScaler>(), root.GetComponent<CanvasScaler>());

            instance = root.AddComponent<LoadingScreen>();
            instance.group = root.GetComponent<CanvasGroup>();
            instance.Build(menuCanvas);
            root.SetActive(false);
        }

        public static void Load(string scene)
        {
            Time.timeScale = 1f;
            if (!instance)
            {
                SceneManager.LoadScene(scene);
                return;
            }
            if (Busy)
                return;
            instance.gameObject.SetActive(true);
            instance.StartCoroutine(instance.Run(scene));
        }

        private void Build(Canvas menu)
        {
            Transform background = Find(menu.transform, "Background");
            if (background)
                Stretch((RectTransform)Instantiate(background, transform, false).transform);

            Transform logo = Find(menu.transform, "Logo");
            if (logo)
            {
                var copy = (RectTransform)Instantiate(logo, transform, false).transform;
                Place(copy, new Vector2(.725f, .7f), copy.sizeDelta);
                copy.localScale = Vector3.one * 1.15f;
            }

            Sprite rounded = FindSprite(menu, "ui_rounded");
            TMP_Text style = FindText(menu, "PLAY");

            var track = NewImage("Track", transform, rounded, new Color32(38, 26, 58, 255));
            track.rectTransform.anchorMin = new Vector2(.51f, .25f);
            track.rectTransform.anchorMax = new Vector2(.945f, .25f);
            track.rectTransform.sizeDelta = new Vector2(0f, 62f);

            var fillImage = NewImage("Fill", track.transform, rounded, new Color32(110, 214, 46, 255));
            fill = fillImage.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = new Vector2(9f, 9f);
            fill.offsetMax = new Vector2(-9f, -9f);

            NewLabel(style, track.transform, "LOADING...", Color.white, TextAlignmentOptions.BottomLeft,
                new Vector2(0f, 1f), new Vector2(6f, 44f));
            percent = NewLabel(style, track.transform, "0%", new Color32(255, 204, 51, 255), TextAlignmentOptions.BottomRight,
                new Vector2(1f, 1f), new Vector2(-6f, 44f));
            tip = NewLabel(style, track.transform, "", Color.white, TextAlignmentOptions.Top,
                new Vector2(.5f, 0f), new Vector2(0f, -30f));
        }

        private IEnumerator Run(string scene)
        {
            Busy = true;
            tip.text = Tips[Random.Range(0, Tips.Length)];
            SetFill(0f);
            for (float t = 0f; t < .2f; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / .2f;
                yield return null;
            }
            group.alpha = 1f;

            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = false;
            float elapsed = 0f;
            while (elapsed < MinDuration || op.progress < .9f)
            {
                elapsed += Time.unscaledDeltaTime;
                SetFill(Mathf.Min(elapsed / MinDuration, op.progress / .9f));
                yield return null;
            }
            SetFill(1f);
            op.allowSceneActivation = true;
            while (!op.isDone)
                yield return null;

            for (float t = 0f; t < .25f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / .25f;
                yield return null;
            }
            group.alpha = 0f;
            Busy = false;
            gameObject.SetActive(false);
        }

        private void SetFill(float p)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);
            percent.text = Mathf.RoundToInt(p * 100f) + "%";
        }

        private static void CopyScaler(CanvasScaler from, CanvasScaler to)
        {
            if (!from)
                return;
            to.uiScaleMode = from.uiScaleMode;
            to.referenceResolution = from.referenceResolution;
            to.screenMatchMode = from.screenMatchMode;
            to.matchWidthOrHeight = from.matchWidthOrHeight;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
        }

        private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = sprite ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text NewLabel(TMP_Text style, Transform parent, string text, Color color,
            TextAlignmentOptions alignment, Vector2 anchor, Vector2 offset)
        {
            TMP_Text label = style
                ? Instantiate(style, parent, false)
                : new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            label.transform.SetParent(parent, false);
            label.name = "Label";
            label.text = text;
            label.color = color;
            label.alignment = alignment;
            label.enableAutoSizing = false;
            label.fontSize = 46f;
            label.raycastTarget = false;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(anchor.x, anchor.y > .5f ? 0f : 1f);
            rect.sizeDelta = new Vector2(900f, 64f);
            rect.anchoredPosition = new Vector2(offset.x, offset.y > 0f ? 8f : offset.y);
            return label;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name)
                    return child;
            return null;
        }

        private static Sprite FindSprite(Canvas root, string name)
        {
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
                if (image.sprite && image.sprite.name == name)
                    return image.sprite;
            return null;
        }

        private static TMP_Text FindText(Canvas root, string text)
        {
            foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
                if (label.text == text)
                    return label;
            return null;
        }
    }
}
