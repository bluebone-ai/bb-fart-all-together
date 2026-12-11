using UnityEngine;

namespace FartTogether.Game
{
    public sealed class Hurdle : MonoBehaviour
    {
        public enum Motion { Static, Slide, Spin, Wheel }
        public Motion motion;
        public bool isWall, aiIgnore;
        public float halfWidth, slideDistance, slideSpeed, spinSpeed, trackDistance;
        private Vector3 origin;

        private void Start() => origin = transform.localPosition;

        private void Update()
        {
            if (motion == Motion.Spin || motion == Motion.Wheel)
                transform.Rotate(motion == Motion.Spin ? Vector3.up : Vector3.forward, spinSpeed * Time.deltaTime);
            if (motion == Motion.Slide)
                transform.localPosition = origin + transform.right * Mathf.Sin(Time.time * slideSpeed) * slideDistance;
        }
    }
}
