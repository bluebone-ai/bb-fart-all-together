using UnityEngine;

namespace FartTogether.UI
{
    public sealed class CloudDrift : MonoBehaviour
    {
        public float speed, bobAmplitude, bobSpeed;
        private RectTransform rect;
        private Vector2 rest;

        private void Start()
        {
            rect = (RectTransform)transform;
            rest = rect.anchoredPosition;
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            rect.anchoredPosition = rest + new Vector2(
                Mathf.Sin(time * speed * .02f) * 35f, Mathf.Sin(time * bobSpeed) * bobAmplitude);
        }
    }
}
