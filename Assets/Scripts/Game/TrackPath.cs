using System;
using System.Collections.Generic;
using UnityEngine;

namespace FartTogether.Game
{
    public sealed class TrackPath : MonoBehaviour
    {
        public Vector3[] points;
        public float width = 22f;
        public float sampleSpacing = 1f;

        private readonly List<Vector3> samples = new List<Vector3>();
        private readonly List<float> distances = new List<float>();

        public float Length => distances[distances.Count - 1];

        private void Awake() => Rebuild();

        public void Rebuild()
        {
            samples.Clear();
            distances.Clear();
            samples.Add(points[0]);
            distances.Add(0f);

            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 a = points[Mathf.Max(0, i - 1)];
                Vector3 b = points[i];
                Vector3 c = points[i + 1];
                Vector3 d = points[Mathf.Min(points.Length - 1, i + 2)];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(b, c) / sampleSpacing));

                for (int j = 1; j <= steps; j++)
                {
                    float t = (float)j / steps;
                    Vector3 point = 0.5f * (2f * b + (c - a) * t
                        + (2f * a - 5f * b + 4f * c - d) * t * t
                        + (3f * b - a - 3f * c + d) * t * t * t);
                    distances.Add(Length + Vector3.Distance(samples[samples.Count - 1], point));
                    samples.Add(point);
                }
            }
        }

        public Vector3 PointAt(float distance)
        {
            distance = Mathf.Clamp(distance, 0f, Length);
            int index = distances.BinarySearch(distance);
            if (index >= 0)
                return samples[index];

            int next = ~index;
            float fraction = Mathf.InverseLerp(distances[next - 1], distances[next], distance);
            return Vector3.Lerp(samples[next - 1], samples[next], fraction);
        }

        public Vector3 DirectionAt(float distance) =>
            (PointAt(distance + 1f) - PointAt(distance - 1f)).normalized;

        public Vector3 RightAt(float distance) => Vector3.Cross(Vector3.up, DirectionAt(distance));

        public float Project(Vector3 position)
        {
            position.y = 0f;
            float bestError = float.PositiveInfinity;
            float result = 0f;

            for (int i = 1; i < samples.Count; i++)
            {
                Vector3 start = samples[i - 1];
                Vector3 segment = samples[i] - start;
                float t = Mathf.Clamp01(Vector3.Dot(position - start, segment) / segment.sqrMagnitude);
                float error = (position - start - segment * t).sqrMagnitude;
                if (error >= bestError)
                    continue;

                bestError = error;
                result = Mathf.Lerp(distances[i - 1], distances[i], t);
            }
            return result;
        }
    }
}
