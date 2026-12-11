using System.Collections;
using UnityEngine;

namespace FartTogether.Game
{
    public sealed class TrackPickup : MonoBehaviour
    {
        public enum Kind { Coin, Gas }
        public Kind kind;
        public int coins;
        public float respawnSeconds, spinSpeed;
        public Transform visual;

        private void Update()
        {
            if (visual)
                visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            RaftController raft = other.GetComponentInParent<RaftController>();
            if (raft && raft.IsPlayer && raft.ControlsEnabled)
            {
                RaceManager.Instance.Collect(this);
                gameObject.SetActive(false);
            }
        }
    }
}
