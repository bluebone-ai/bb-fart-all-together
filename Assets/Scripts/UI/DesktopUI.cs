using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FartTogether.UI
{
    internal static class DesktopUI
    {
        public static void Configure()
        {
            EventSystem events = Object.FindObjectOfType<EventSystem>();
            if (!events)
                events = new GameObject("EventSystem").AddComponent<EventSystem>();

            StandaloneInputModule module = events.GetComponent<StandaloneInputModule>();
            if (!module)
                module = events.gameObject.AddComponent<StandaloneInputModule>();
            module.forceModuleActive = true;
#if UNITY_WEBGL
            // Upright phones get a rotated canvas from the web page; map touches back to landscape.
            var rotated = events.GetComponent<Web.RotatedInput>();
            if (!rotated)
                rotated = events.gameObject.AddComponent<Web.RotatedInput>();
            module.inputOverride = rotated;
#endif

            foreach (Canvas canvas in Object.FindObjectsOfType<Canvas>())
            {
                GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>();
                if (!raycaster)
                    raycaster = canvas.gameObject.AddComponent<GraphicRaycaster>();
                raycaster.ignoreReversedGraphics = false;

                foreach (Graphic graphic in canvas.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;

                foreach (Selectable control in canvas.GetComponentsInChildren<Selectable>(true))
                {
                    if (control.name == "Dim")
                        continue;
                    EnableHitArea(control.gameObject);
                }

                foreach (HoldButton hold in canvas.GetComponentsInChildren<HoldButton>(true))
                    EnableHitArea(hold.gameObject);
            }
        }
        private static void EnableHitArea(GameObject control)
        {
            Graphic graphic = control.GetComponent<Graphic>();
            if (!graphic)
            {
                Image hitArea = control.AddComponent<Image>();
                hitArea.color = Color.clear;
                hitArea.canvasRenderer.cullTransparentMesh = false;
                graphic = hitArea;
            }
            graphic.raycastTarget = true;
        }
    }
}
