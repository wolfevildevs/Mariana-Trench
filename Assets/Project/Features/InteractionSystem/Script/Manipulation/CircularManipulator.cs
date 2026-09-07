using UnityEngine;

namespace Project.Features.InteractionSystem
{
    public class CircularManipulator : Manipulator
    {
        public enum InteractionMode
        {
            OneWay,
            Toggle
        }

        [Header("Rotation")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 localRotationAxis = Vector3.forward;
        [SerializeField] private float minAngle = 0f;
        [SerializeField] private float maxAngle = 360f;
        [SerializeField] private float sensitivity = 1f;
        [SerializeField] private bool invertDirection;
        [SerializeField] private bool useVerticalMouseInput;

        [Header("Interaction")]
        [SerializeField] private InteractionMode interactionMode =
            InteractionMode.OneWay;

        [Header("Scene Gizmos")]
        [SerializeField] private bool drawGizmos = true;
        [SerializeField, Min(0.01f)] private float gizmoRadius = 0.5f;
        [SerializeField, Range(4, 64)] private int gizmoArcSegments = 24;

        [Header("Smooth Return On Exit")]
        [Tooltip("When Release/Cancel resets the manipulation, return to the angle captured at Begin instead of snapping immediately.")]
        [SerializeField] private bool smoothReturnOnExit = true;
        [Tooltip("Lower values return faster. This is SmoothDamp time, not a fixed duration.")]
        [SerializeField, Min(0.01f)] private float returnSmoothTime = 0.18f;
        [Tooltip("When the remaining angle is smaller than this value, snap exactly to the start angle and stop returning.")]
        [SerializeField, Min(0.001f)] private float returnSnapThreshold = 0.05f;

        private Quaternion initialLocalRotation;
        private float currentAngle;

        // Stable Toggle state. False = min/closed, True = max/open.
        private bool isAtMax;
        private bool movingTowardMax;
        private bool initialRotationCaptured;

        // Captured at Begin(). Release/Cancel returns to this exact angle.
        private float interactionStartAngle;
        private bool interactionStartCaptured;

        // Kept running by this component even after the interaction state exits.
        private bool isReturning;
        private float returnTargetAngle;
        private float returnVelocity;

        private const float Epsilon = 0.0001f;

        private void Awake()
        {
            EnsureTargetAndAxis();
            CaptureInitialRotation();
        }

        private void OnValidate()
        {
            if (localRotationAxis.sqrMagnitude < Epsilon)
                localRotationAxis = Vector3.forward;

            gizmoRadius = Mathf.Max(0.01f, gizmoRadius);
            gizmoArcSegments = Mathf.Clamp(gizmoArcSegments, 4, 64);
            returnSmoothTime = Mathf.Max(0.01f, returnSmoothTime);
            returnSnapThreshold = Mathf.Max(0.001f, returnSnapThreshold);
        }

        public override void Begin()
        {
            base.Begin();

            EnsureTargetAndAxis();
            EnsureInitialRotation();
            StopSmoothReturn();

            if (interactionMode == InteractionMode.Toggle)
            {
                movingTowardMax = !isAtMax;
                currentAngle = isAtMax ? maxAngle : minAngle;
                ApplyAngle(currentAngle);
            }
            else
            {
                ResetOneWay();
            }

            // Return destination for Release/Cancel is the value this specific
            // interaction started from (closed, open, or the current configured start).
            interactionStartAngle = currentAngle;
            interactionStartCaptured = true;
        }

        private void Update()
        {
            UpdateSmoothReturn();
        }

        public override void Manipulate(
            Vector2 mousePosition,
            Vector2 mouseDelta)
        {
            if (target == null)
                return;

            float input = useVerticalMouseInput
                ? mouseDelta.y
                : mouseDelta.x;

            if (invertDirection)
                input = -input;

            float delta = input * sensitivity;

            if (interactionMode == InteractionMode.Toggle)
                delta *= movingTowardMax ? 1f : -1f;

            currentAngle += delta;
            currentAngle = Mathf.Clamp(
                currentAngle,
                minAngle,
                maxAngle
            );

            ApplyAngle(currentAngle);

            if (interactionMode == InteractionMode.Toggle)
            {
                float targetAngle = movingTowardMax
                    ? maxAngle
                    : minAngle;

                IsComplete = Mathf.Approximately(
                    currentAngle,
                    targetAngle
                );

                if (IsComplete)
                    isAtMax = movingTowardMax;

                return;
            }

            IsComplete = Mathf.Approximately(
                currentAngle,
                maxAngle
            );
        }

        public override void ResetManipulation()
        {
            EnsureTargetAndAxis();
            EnsureInitialRotation();

            IsComplete = false;

            if (target == null)
                return;

            float destination = interactionStartCaptured
                ? interactionStartAngle
                : GetDefaultResetAngle();

            if (!smoothReturnOnExit ||
                Mathf.Abs(currentAngle - destination) <= returnSnapThreshold)
            {
                StopSmoothReturn();
                currentAngle = destination;
                ApplyAngle(currentAngle);
                return;
            }

            returnTargetAngle = destination;
            returnVelocity = 0f;
            isReturning = true;
        }

        private float GetDefaultResetAngle()
        {
            if (interactionMode == InteractionMode.Toggle)
                return isAtMax ? maxAngle : minAngle;

            return 0f;
        }

        private void UpdateSmoothReturn()
        {
            if (!isReturning)
                return;

            if (target == null)
            {
                StopSmoothReturn();
                return;
            }

            currentAngle = Mathf.SmoothDamp(
                currentAngle,
                returnTargetAngle,
                ref returnVelocity,
                returnSmoothTime
            );

            if (Mathf.Abs(currentAngle - returnTargetAngle) <=
                returnSnapThreshold)
            {
                currentAngle = returnTargetAngle;
                ApplyAngle(currentAngle);
                StopSmoothReturn();
                return;
            }

            ApplyAngle(currentAngle);
        }

        private void StopSmoothReturn()
        {
            isReturning = false;
            returnVelocity = 0f;
        }

        private void ResetOneWay()
        {
            currentAngle = 0f;
            IsComplete = false;

            if (target != null)
                target.localRotation = initialLocalRotation;
        }

        private void ApplyAngle(float angle)
        {
            target.localRotation =
                initialLocalRotation *
                Quaternion.AngleAxis(
                    angle,
                    localRotationAxis.normalized
                );
        }

        private void EnsureTargetAndAxis()
        {
            if (target == null)
                target = transform;

            if (localRotationAxis.sqrMagnitude < Epsilon)
                localRotationAxis = Vector3.forward;
        }

        private void CaptureInitialRotation()
        {
            if (target == null)
                return;

            initialLocalRotation = target.localRotation;
            initialRotationCaptured = true;
        }

        private void EnsureInitialRotation()
        {
            if (!initialRotationCaptured)
                CaptureInitialRotation();
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos)
                return;

            Transform gizmoTarget = target != null
                ? target
                : transform;

            if (gizmoTarget == null)
                return;

            Vector3 axisLocal = localRotationAxis.sqrMagnitude < Epsilon
                ? Vector3.forward
                : localRotationAxis.normalized;

            Quaternion referenceLocalRotation =
                Application.isPlaying && initialRotationCaptured
                    ? initialLocalRotation
                    : gizmoTarget.localRotation;

            Quaternion parentRotation = gizmoTarget.parent != null
                ? gizmoTarget.parent.rotation
                : Quaternion.identity;

            Quaternion worldReferenceRotation =
                parentRotation * referenceLocalRotation;

            Vector3 worldAxis =
                (worldReferenceRotation * axisLocal).normalized;

            Vector3 referenceDirection = Vector3.ProjectOnPlane(
                worldReferenceRotation * Vector3.right,
                worldAxis
            );

            if (referenceDirection.sqrMagnitude < Epsilon)
            {
                referenceDirection = Vector3.ProjectOnPlane(
                    worldReferenceRotation * Vector3.up,
                    worldAxis
                );
            }

            if (referenceDirection.sqrMagnitude < Epsilon)
                return;

            referenceDirection.Normalize();

            Vector3 center = gizmoTarget.position;
            Vector3 startDirection =
                Quaternion.AngleAxis(minAngle, worldAxis) *
                referenceDirection;
            Vector3 endDirection =
                Quaternion.AngleAxis(maxAngle, worldAxis) *
                referenceDirection;

            Gizmos.color = Color.white;
            Gizmos.DrawLine(
                center - worldAxis * gizmoRadius * 0.35f,
                center + worldAxis * gizmoRadius * 0.35f
            );

            Gizmos.color = Color.green;
            Gizmos.DrawLine(
                center,
                center + startDirection * gizmoRadius
            );

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(
                center,
                center + endDirection * gizmoRadius
            );

            Gizmos.color = Color.yellow;
            DrawArc(
                center,
                worldAxis,
                referenceDirection,
                minAngle,
                maxAngle,
                gizmoRadius,
                gizmoArcSegments
            );
        }

        private static void DrawArc(
            Vector3 center,
            Vector3 axis,
            Vector3 referenceDirection,
            float startAngle,
            float endAngle,
            float radius,
            int segments)
        {
            Vector3 previous = center +
                Quaternion.AngleAxis(startAngle, axis) *
                referenceDirection * radius;

            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(startAngle, endAngle, t);

                Vector3 current = center +
                    Quaternion.AngleAxis(angle, axis) *
                    referenceDirection * radius;

                Gizmos.DrawLine(previous, current);
                previous = current;
            }
        }
    }
}
