using UnityEngine;

namespace MarianaTrench.Enemies
{
    [DisallowMultipleComponent]
    public sealed class EnemyVisionSensor : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Vision Origin")]
        [SerializeField] private Transform eyePoint;

        [Header("Vision")]
        [SerializeField, Min(0f)] private float detectionRange = 12f;
        [SerializeField, Range(0f, 360f)] private float fieldOfView = 100f;
        [SerializeField] private float targetHeightOffset = 1f;

        [Header("Occlusion")]
        [SerializeField] private LayerMask obstacleMask;

        private PlayerVisibility targetVisibility;

        public Transform Target => target;
        public PlayerVisibility TargetVisibility => targetVisibility;
        public bool IsTargetHidden => targetVisibility != null && targetVisibility.IsHidden;

        private void Awake()
        {
            ResolveTargetVisibility();
        }

        private void OnValidate()
        {
            if (target != null)
                ResolveTargetVisibility();
        }

        private void ResolveTargetVisibility()
        {
            targetVisibility = target != null
                ? target.GetComponentInParent<PlayerVisibility>()
                : null;
        }

        public bool TryGetRawVisibleTarget(out Vector3 targetPosition)
        {
            targetPosition = Vector3.zero;
            if (target == null)
                return false;

            if (targetVisibility == null)
                ResolveTargetVisibility();

            Vector3 origin = eyePoint != null
                ? eyePoint.position
                : transform.position + Vector3.up;

            Vector3 targetPoint = target.position + Vector3.up * targetHeightOffset;
            Vector3 direction = targetPoint - origin;
            float distance = direction.magnitude;

            if (distance > detectionRange)
                return false;

            if (distance <= 0.001f)
            {
                targetPosition = target.position;
                return true;
            }

            Vector3 forward = eyePoint != null ? eyePoint.forward : transform.forward;
            float angle = Vector3.Angle(forward, direction.normalized);

            if (angle > fieldOfView * 0.5f)
                return false;

            if (Physics.Linecast(origin, targetPoint, obstacleMask, QueryTriggerInteraction.Ignore))
                return false;

            targetPosition = target.position;
            return true;
        }

        public bool TryGetVisibleTarget(out Vector3 targetPosition)
        {
            return TryGetRawVisibleTarget(out targetPosition);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = eyePoint != null ? eyePoint.position : transform.position + Vector3.up;
            Vector3 forward = eyePoint != null ? eyePoint.forward : transform.forward;

            Gizmos.DrawWireSphere(origin, detectionRange);

            Vector3 leftDirection = Quaternion.Euler(0f, -fieldOfView * 0.5f, 0f) * forward;
            Vector3 rightDirection = Quaternion.Euler(0f, fieldOfView * 0.5f, 0f) * forward;

            Gizmos.DrawRay(origin, leftDirection * detectionRange);
            Gizmos.DrawRay(origin, rightDirection * detectionRange);
        }
    }
}
