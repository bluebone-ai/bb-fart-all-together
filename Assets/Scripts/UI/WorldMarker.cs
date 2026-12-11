using UnityEngine;

namespace FartTogether.UI
{
    // Floating "YOU" label above the player's raft (the original PlayerMarker: height 2.1, bob 10 px).
    public sealed class WorldMarker : MonoBehaviour
    {
        public Transform target;
        public float height = 2.1f;
        public float bob = 10f;

        private RectTransform rect, area;
        private Canvas canvas;

        public static void Attach(Transform target)
        {
            foreach (CanvasGroup group in FindObjectsOfType<CanvasGroup>(true))
            {
                // The HUD marker (with a CanvasGroup) is the floating one; the progress-bar marker has none.
                if (group.name != "PlayerMarker")
                    continue;
                WorldMarker marker = group.GetComponent<WorldMarker>();
                if (!marker)
                    marker = group.gameObject.AddComponent<WorldMarker>();
                marker.target = target;
                group.alpha = 1f;
                group.gameObject.SetActive(true);
                return;
            }
        }

        private void Awake()
        {
            rect = (RectTransform)transform;
            area = (RectTransform)rect.parent;
            canvas = GetComponentInParent<Canvas>().rootCanvas;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (!target || !cam)
                return;
            Vector3 screen = cam.WorldToScreenPoint(target.position + Vector3.up * height);
            bool visible = screen.z > 0f;
            rect.localScale = visible ? Vector3.one : Vector3.zero;
            if (!visible)
                return;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, uiCamera, out Vector2 local);
            // Lift so the arrow tip (bottom edge) points at the raft, plus a gentle bob.
            local.y += rect.sizeDelta.y * rect.pivot.y + Mathf.Sin(Time.time * 4f) * bob;
            rect.anchoredPosition = local - area.rect.center;
        }
    }
}
