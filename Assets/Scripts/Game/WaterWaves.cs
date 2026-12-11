using UnityEngine;

namespace FartTogether.Game
{
    public sealed class WaterWaves : MonoBehaviour
    {
        public float swellHeight, swellLength, swellSpeed, chopHeight, chopLength, chopSpeed;
        public static WaterWaves Instance { get; private set; }

        private void Awake() => Instance = this;

        public float HeightAt(Vector3 world)
        {
            float time = Time.time;
            return swellHeight * Mathf.Sin(world.z / Mathf.Max(1f, swellLength) - time * swellSpeed)
                + chopHeight * Mathf.Sin((world.x + world.z) / Mathf.Max(1f, chopLength) + time * chopSpeed);
        }
    }
}
