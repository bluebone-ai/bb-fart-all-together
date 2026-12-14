using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FartTogether.Web
{
    // Bridge to the hosting web page (Wira web app). Outside WebGL everything is a no-op.
    public static class WebPage
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int FartRotated();
        [DllImport("__Internal")] private static extern string FartPlayerName();
        public static bool Rotated => FartRotated() == 1;
        public static string PlayerName => FartPlayerName();
#else
        public static bool Rotated => false;
        public static string PlayerName => "";
#endif
    }

    // Upright phone, landscape game: the page rotates the canvas 90 degrees clockwise and reports the
    // unrotated landscape size to Unity, but touches still arrive in portrait coordinates. Map them back:
    // portrait (x, y) -> landscape (Screen.height - y, x). Same approach as Mimic Party's RotatedInput.
    public sealed class RotatedInput : BaseInput
    {
        public override Vector2 mousePosition => WebPage.Rotated ? Rotate(base.mousePosition) : base.mousePosition;

        public override Touch GetTouch(int index)
        {
            Touch touch = base.GetTouch(index);
            if (!WebPage.Rotated)
                return touch;
            touch.position = Rotate(touch.position);
            touch.rawPosition = Rotate(touch.rawPosition);
            touch.deltaPosition = new Vector2(-touch.deltaPosition.y, touch.deltaPosition.x);
            return touch;
        }

        private static Vector2 Rotate(Vector2 p) => new Vector2(Screen.height - p.y, p.x);
    }
}
