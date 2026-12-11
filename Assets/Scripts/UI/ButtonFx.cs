using UnityEngine;
using UnityEngine.EventSystems;

namespace FartTogether.UI
{
    public sealed class ButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float pressedScale = .94f;
        private Vector3 rest;

        private void Awake() => rest = transform.localScale;
        private void OnDisable() => transform.localScale = rest;
        public void OnPointerDown(PointerEventData e) => transform.localScale = rest * pressedScale;
        public void OnPointerUp(PointerEventData e) => transform.localScale = rest;
        public void OnPointerExit(PointerEventData e) => transform.localScale = rest;
    }
}
