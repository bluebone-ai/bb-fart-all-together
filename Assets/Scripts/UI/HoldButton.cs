using UnityEngine;
using UnityEngine.EventSystems;

namespace FartTogether.UI
{
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform visual;
        public float pressedScale = .92f;
        public KeyCode primary, secondary;

        private int? pointer;
        private Vector3 baseScale;
        public bool IsHeld => isActiveAndEnabled && (pointer.HasValue
            || (primary != KeyCode.None && Input.GetKey(primary))
            || (secondary != KeyCode.None && Input.GetKey(secondary)));

        private void Awake()
        {
            if (!visual)
                visual = (RectTransform)transform;
            baseScale = visual.localScale;
        }

        private void Update() => visual.localScale = baseScale * (IsHeld ? pressedScale : 1f);
        private void OnDisable() => pointer = null;
        public void OnPointerDown(PointerEventData e) => pointer = e.pointerId;
        public void OnPointerUp(PointerEventData e)
        {
            if (pointer == e.pointerId)
                pointer = null;
        }
        public void OnPointerExit(PointerEventData e) => OnPointerUp(e);
    }
}
