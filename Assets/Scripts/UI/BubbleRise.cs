using UnityEngine;
using UnityEngine.UI;

namespace FartTogether.UI
{
    // Background bubble that rises with a wobble, fades near the top and respawns at the bottom
    // with a new size and speed (original values: speed 60-140, size 22-70, wobble 18).
    [RequireComponent(typeof(Image))]
    public sealed class BubbleRise : MonoBehaviour
    {
        public Vector2 speedRange = new Vector2(60f, 140f);
        public Vector2 sizeRange = new Vector2(22f, 70f);
        public float wobble = 18f;
        public float fadeStart = .7f;
        public float maxAlpha = .75f;

        private RectTransform rect, parent;
        private Image image;
        private float speed, baseX, phase, wobbleSpeed;

        private void OnEnable()
        {
            rect = (RectTransform)transform;
            parent = (RectTransform)rect.parent;
            image = GetComponent<Image>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            Respawn(Random.Range(parent.rect.yMin, parent.rect.yMax));
        }

        private void Respawn(float y)
        {
            Rect area = parent.rect;
            float size = Random.Range(sizeRange.x, sizeRange.y);
            rect.sizeDelta = new Vector2(size, size);
            speed = Random.Range(speedRange.x, speedRange.y);
            baseX = Random.Range(area.xMin + size, area.xMax - size);
            phase = Random.value * 10f;
            wobbleSpeed = Random.Range(1.5f, 3f);
            rect.anchoredPosition = new Vector2(baseX, y);
        }

        private void Update()
        {
            Rect area = parent.rect;
            Vector2 p = rect.anchoredPosition;
            p.y += speed * Time.unscaledDeltaTime;
            p.x = baseX + Mathf.Sin(Time.unscaledTime * wobbleSpeed + phase) * wobble;
            rect.anchoredPosition = p;

            float t = Mathf.InverseLerp(area.yMin, area.yMax, p.y);
            Color c = image.color;
            c.a = maxAlpha * (t < fadeStart ? 1f : 1f - (t - fadeStart) / (1f - fadeStart));
            image.color = c;

            if (p.y > area.yMax + rect.sizeDelta.y)
                Respawn(area.yMin - rect.sizeDelta.y);
        }
    }
}
