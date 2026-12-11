using System;
using System.Collections.Generic;
using UnityEngine;

namespace FartTogether.Game
{
    [Serializable]
    public struct HurdleKind
    {
        public string name;
        public GameObject prefab;
        public int minLevel;
        public float lateralRange, weight;
    }

    public sealed class HurdleSpawner : MonoBehaviour
    {
        public TrackPath track;
        public HurdleKind[] kinds;
        public GameObject spikeSegment, coinPrefab, gasPrefab;
        public bool randomEveryPlay, generateOnStart;
        public float startClear, endClear;
        public Vector2 gapLevel1, gapLevel10;

        public List<Hurdle> Placed { get; } = new List<Hurdle>();

        public void Generate(int level)
        {
            var random = randomEveryPlay ? new System.Random() : new System.Random(level * 103);
            var available = new List<HurdleKind>(Array.FindAll(kinds, kind => kind.minLevel <= level));
            Vector2 gap = Vector2.Lerp(gapLevel1, gapLevel10, (level - 1) / 9f);
            float distance = startClear;
            int row = 0;

            while (distance < track.Length - endClear)
            {
                if (available.Count > 0)
                {
                    int index = random.Next(available.Count);
                    HurdleKind kind = available[index];
                    GameObject hurdle = Place(kind.prefab, distance, (float)(random.NextDouble() * 2 - 1) * kind.lateralRange);
                    Hurdle component = hurdle.GetComponentInChildren<Hurdle>();
                    if (component && !component.aiIgnore)
                    {
                        component.trackDistance = distance;
                        Placed.Add(component);
                    }
                }

                float lane = row % 2 == 0 ? 3.2f : -3.2f;
                for (int i = 0; i < 4; i++)
                    Place(coinPrefab, distance + 12f + i * 2.8f, lane);
                Place(gasPrefab, distance + 26f, -lane);
                distance += Mathf.Lerp(gap.x, gap.y, (float)random.NextDouble());
                row++;
            }
        }

        private GameObject Place(GameObject prefab, float distance, float lane)
        {
            Vector3 position = track.PointAt(distance) + track.RightAt(distance) * lane;
            return Instantiate(prefab, position, Quaternion.LookRotation(track.DirectionAt(distance)), transform);
        }
    }
}
