using UnityEngine;

namespace FartTogether.Game
{
    public sealed class Bobber : MonoBehaviour
    {
        public float height, speed, sway;
        private Vector3 rest;
        private Quaternion rotation;

        private void Awake()
        {
            rest = transform.localPosition;
            rotation = transform.localRotation;
        }

        private void Update()
        {
            float wave = Mathf.Sin(Time.time * speed + rest.x);
            transform.localPosition = rest + Vector3.up * (height * wave);
            transform.localRotation = rotation * Quaternion.Euler(0f, 0f, sway * wave);
        }
    }
}
