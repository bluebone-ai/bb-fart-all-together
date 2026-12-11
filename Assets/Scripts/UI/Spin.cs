using UnityEngine;

namespace FartTogether.UI
{
    // Constant rotation (sun rays, win-panel rays). Unscaled so it keeps turning while paused.
    public sealed class Spin : MonoBehaviour
    {
        public float degreesPerSecond = 14f;

        private void Update() => transform.Rotate(0f, 0f, degreesPerSecond * Time.unscaledDeltaTime);
    }
}
