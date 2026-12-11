using UnityEngine;

namespace FartTogether.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class FitDesign : MonoBehaviour
    {
        public Vector2 designSize;
        public float topReserve;

        private void OnEnable() => Apply();
        private void OnRectTransformDimensionsChange() => Apply();

        private void Apply()
        {
            var rect = (RectTransform)transform;
            if (!(rect.parent is RectTransform parent) || designSize.x <= 0 || designSize.y <= 0)
                return;
            Vector2 size = parent.rect.size;
            float factor = Mathf.Clamp01(Mathf.Min(size.x / designSize.x, (size.y - topReserve) / designSize.y));
            if (factor > .1f)
                rect.localScale = Vector3.one * factor;
        }
    }
}
