using UnityEngine;

namespace FartTogether.Game
{
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public TrackPath track;
        public float distance, height, lookAhead, positionSmooth, yawSmooth;

        private Vector3 cameraVelocity;

        private void LateUpdate()
        {
            if (!target)
                return;
            Vector3 tangent = track.DirectionAt(track.Project(target.position));
            Vector3 wanted = target.position - tangent * distance + Vector3.up * height;
            transform.position = Vector3.SmoothDamp(transform.position, wanted, ref cameraVelocity, positionSmooth);
            Vector3 focus = target.position + tangent * lookAhead + Vector3.up;
            Quaternion rotation = Quaternion.LookRotation(focus - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation,
                1f - Mathf.Exp(-yawSmooth * Time.deltaTime));
        }
    }
}
