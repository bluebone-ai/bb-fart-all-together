using UnityEngine;

namespace FartTogether.Game
{
    public sealed class Rotator : MonoBehaviour
    {
        public Vector3 axis = Vector3.forward;
        public float degreesPerSecond = 40f;
        private void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime);
    }
}
