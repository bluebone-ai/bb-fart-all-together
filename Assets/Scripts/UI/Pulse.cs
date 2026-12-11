using UnityEngine;

namespace FartTogether.UI
{
    public sealed class Pulse : MonoBehaviour
    {
        public float amount, speed;
        private Vector3 rest;
        private void Awake() => rest = transform.localScale;
        private void Update() => transform.localScale = rest * (1f + Mathf.Sin(Time.unscaledTime * speed) * amount);
    }
}
