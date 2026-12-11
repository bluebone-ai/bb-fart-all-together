using UnityEngine;

namespace FartTogether.UI
{
    public sealed class FloatBob : MonoBehaviour
    {
        public Vector2 amplitude;
        public float speed, rotateAmplitude, phase;
        private RectTransform rect;
        private Vector2 rest;
        private Quaternion rotation;

        private void Start()
        {
            rect = (RectTransform)transform;
            rest = rect.anchoredPosition;
            rotation = rect.localRotation;
        }

        private void Update()
        {
            float wave = Mathf.Sin(Time.unscaledTime * speed + phase);
            rect.anchoredPosition = rest + amplitude * wave;
            rect.localRotation = rotation * Quaternion.Euler(0f, 0f, rotateAmplitude * wave);
        }
    }
}
