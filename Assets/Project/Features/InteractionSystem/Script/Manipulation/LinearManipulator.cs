using UnityEngine;
using UnityEngine.Serialization;

namespace Project.Features.InteractionSystem
{
    public class LinearManipulator : Manipulator
    {
        public enum MovementDefinition
        {
            AxisDistance,
            PointToPoint
        }

        public enum PositionSpace
        {
            Local,
            World
        }

        public enum InteractionMode
        {
            OneWay,
            Toggle
        }

        [Header("Movement")]
        [SerializeField] private Transform target;
        [SerializeField] private MovementDefinition movementDefinition =
            MovementDefinition.AxisDistance;
        [SerializeField] private PositionSpace positionSpace =
            PositionSpace.Local;
        [SerializeField] private InteractionMode interactionMode =
            InteractionMode.OneWay;

        [Header("Axis + Distance")]
        [FormerlySerializedAs("localAxis")]
        [SerializeField] private Vector3 movementAxis = Vector3.forward;
        [SerializeField] private float minDistance = 0f;
        [SerializeField] private float maxDistance = 0.5f;

        [Header("Point To Point")]
        [Tooltip("Start/closed position in the selected Position Space.")]
        [SerializeField] private Vector3 startPoint = Vector3.zero;
        [Tooltip("End/open position in the selected Position Space.")]
        [SerializeField] private Vector3 endPoint =
            new Vector3(0f, 0f, 0.5f);

        [Header("Mouse Control")]
        [SerializeField] private float sensitivity = 0.01f;
        [SerializeField] private bool invertDirection;
        [SerializeField] private bool useVerticalMouseInput;

        [Header("Scene Gizmos")]
        [SerializeField] private bool drawGizmos = true;
        [SerializeField, Min(0.001f)] private float gizmoPointSize = 0.04f;
        [SerializeField, Min(0.001f)] private float gizmoArrowSize = 0.12f;

        [Header("Smooth Return On Exit")]
        [Tooltip("When Release/Cancel resets the manipulation, return to the value captured at Begin instead of snapping immediately.")]
        [SerializeField] private bool smoothReturnOnExit = true;
        [Tooltip("Lower values return faster. This is SmoothDamp time, not a fixed duration.")]
        [SerializeField, Min(0.01f)] private float returnSmoothTime = 0.18f;
        [Tooltip("When the remaining distance is smaller than this value, snap exactly to the start value and stop returning.")]
        [SerializeField, Min(0.00001f)] private float returnSnapThreshold = 0.0005f;

        private Vector3 initialLocalPosition;
        private Vector3 initialWorldPosition;
        private float currentDistance;

        // Stable state for Toggle mode. False = Start/Closed, True = End/Open.
        private bool isAtEnd;
        private bool movingTowardEnd;
        private bool initialPoseCaptured;

        // Captured at Begin(). Release/Cancel returns to this exact value.
        private float interactionStartDistance;
        private bool interactionStartCaptured;

        // The smooth return is driven by this MonoBehaviour's Update(), so it
        // can continue after ManipulatingState has already returned to Idle.
        private bool isReturning;
        private float returnTargetDistance;
        private float returnVelocity;

        private const float Epsilon = 0.0001f;

        private void Awake()
        {
            EnsureTargetAndAxis();
            CaptureInitialPose();
        }

        private void OnValidate()
        {
            if (movementAxis.sqrMagnitude < Epsilon)
                movementAxis = Vector3.forward;

            sensitivity = Mathf.Max(Epsilon, sensitivity);
            gizmoPointSize = Mathf.Max(0.001f, gizmoPointSize);
            gizmoArrowSize = Mathf.Max(0.001f, gizmoArrowSize);
            returnSmoothTime = Mathf.Max(0.01f, returnSmoothTime);
            returnSnapThreshold = Mathf.Max(0.00001f, returnSnapThreshold);
        }

        public override void Begin()
        {
            base.Begin();

            EnsureTargetAndAxis();
            EnsureInitialPose();
            StopSmoothReturn();

            if (interactionMode == InteractionMode.Toggle)
            {
                PrepareToggleInteraction();
            }
            else
            {
                ResetOneWay();
            }

            // Whatever value the interaction actually starts from becomes the
            // return destination if the player releases/cancels before completion.
            interactionStartDistance = currentDistance;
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

            if (movementDefinition == MovementDefinition.AxisDistance)
                ManipulateAxisDistance(delta);
            else
                ManipulatePointToPoint(delta);
        }

        public override void ResetManipulation()
        {
            EnsureTargetAndAxis();
            EnsureInitialPose();

            IsComplete = false;

            if (target == null)
                return;

            float destination = interactionStartCaptured
                ? interactionStartDistance
                : GetDefaultResetDistance();

            if (!smoothReturnOnExit ||
                Mathf.Abs(currentDistance - destination) <= returnSnapThreshold)
            {
                StopSmoothReturn();
                currentDistance = destination;
                ApplyCurrentDistance();
                return;
            }

            returnTargetDistance = destination;
            returnVelocity = 0f;
            isReturning = true;
        }

        private void ManipulateAxisDistance(float delta)
        {
            if (interactionMode == InteractionMode.Toggle)
                delta *= movingTowardEnd ? 1f : -1f;

            currentDistance += delta;
            currentDistance = Mathf.Clamp(
                currentDistance,
                minDistance,
                maxDistance
            );

            ApplyAxisDistance(currentDistance);

            if (interactionMode == InteractionMode.Toggle)
            {
                float targetDistance = movingTowardEnd
                    ? maxDistance
                    : minDistance;

                IsComplete = Mathf.Approximately(
                    currentDistance,
                    targetDistance
                );

                if (IsComplete)
                    isAtEnd = movingTowardEnd;

                return;
            }

            IsComplete = Mathf.Approximately(
                currentDistance,
                maxDistance
            );
        }

        private void ManipulatePointToPoint(float delta)
        {
            float pathLength = GetPointPathLength();

            if (pathLength <= Epsilon)
            {
                ApplyPointDistance(
                    interactionMode == InteractionMode.Toggle && isAtEnd
                        ? pathLength
                        : 0f
                );

                if (interactionMode == InteractionMode.Toggle)
                    isAtEnd = movingTowardEnd;

                IsComplete = true;
                return;
            }

            if (interactionMode == InteractionMode.Toggle)
                delta *= movingTowardEnd ? 1f : -1f;

            currentDistance += delta;
            currentDistance = Mathf.Clamp(
                currentDistance,
                0f,
                pathLength
            );

            ApplyPointDistance(currentDistance);

            if (interactionMode == InteractionMode.Toggle)
            {
                float targetDistance = movingTowardEnd
                    ? pathLength
                    : 0f;

                IsComplete = Mathf.Approximately(
                    currentDistance,
                    targetDistance
                );

                if (IsComplete)
                    isAtEnd = movingTowardEnd;

                return;
            }

            IsComplete = Mathf.Approximately(
                currentDistance,
                pathLength
            );
        }

        private void PrepareToggleInteraction()
        {
            movingTowardEnd = !isAtEnd;

            if (movementDefinition == MovementDefinition.AxisDistance)
            {
                currentDistance = isAtEnd
                    ? maxDistance
                    : minDistance;

                ApplyAxisDistance(currentDistance);
                return;
            }

            float pathLength = GetPointPathLength();
            currentDistance = isAtEnd ? pathLength : 0f;
            ApplyPointDistance(currentDistance);
        }

        private float GetDefaultResetDistance()
        {
            if (interactionMode != InteractionMode.Toggle)
                return 0f;

            if (movementDefinition == MovementDefinition.AxisDistance)
                return isAtEnd ? maxDistance : minDistance;

            float pathLength = GetPointPathLength();
            return isAtEnd ? pathLength : 0f;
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

            currentDistance = Mathf.SmoothDamp(
                currentDistance,
                returnTargetDistance,
                ref returnVelocity,
                returnSmoothTime
            );

            if (Mathf.Abs(currentDistance - returnTargetDistance) <=
                returnSnapThreshold)
            {
                currentDistance = returnTargetDistance;
                ApplyCurrentDistance();
                StopSmoothReturn();
                return;
            }

            ApplyCurrentDistance();
        }

        private void ApplyCurrentDistance()
        {
            if (movementDefinition == MovementDefinition.AxisDistance)
                ApplyAxisDistance(currentDistance);
            else
                ApplyPointDistance(currentDistance);
        }

        private void StopSmoothReturn()
        {
            isReturning = false;
            returnVelocity = 0f;
        }

        private void ResetOneWay()
        {
            currentDistance = 0f;
            IsComplete = false;

            if (target == null)
                return;

            if (movementDefinition == MovementDefinition.PointToPoint)
            {
                ApplyPointDistance(0f);
                return;
            }

            // Preserve the original LinearManipulator reset behaviour.
            if (positionSpace == PositionSpace.Local)
                target.localPosition = initialLocalPosition;
            else
                target.position = initialWorldPosition;
        }

        private void ApplyAxisDistance(float distance)
        {
            Vector3 axis = movementAxis.normalized;

            if (positionSpace == PositionSpace.Local)
            {
                target.localPosition =
                    initialLocalPosition + axis * distance;
            }
            else
            {
                target.position =
                    initialWorldPosition + axis * distance;
            }
        }

        private void ApplyPointDistance(float distance)
        {
            float pathLength = GetPointPathLength();
            float t = pathLength <= Epsilon
                ? 0f
                : Mathf.Clamp01(distance / pathLength);

            Vector3 position = Vector3.Lerp(
                startPoint,
                endPoint,
                t
            );

            if (positionSpace == PositionSpace.Local)
                target.localPosition = position;
            else
                target.position = position;
        }

        private float GetPointPathLength()
        {
            return Vector3.Distance(startPoint, endPoint);
        }

        private void EnsureTargetAndAxis()
        {
            if (target == null)
                target = transform;

            if (movementAxis.sqrMagnitude < Epsilon)
                movementAxis = Vector3.forward;
        }

        private void CaptureInitialPose()
        {
            if (target == null)
                return;

            initialLocalPosition = target.localPosition;
            initialWorldPosition = target.position;
            initialPoseCaptured = true;
        }

        private void EnsureInitialPose()
        {
            if (!initialPoseCaptured)
                CaptureInitialPose();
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

            Vector3 worldStart;
            Vector3 worldEnd;

            if (movementDefinition == MovementDefinition.PointToPoint)
            {
                worldStart = ToWorldPoint(gizmoTarget, startPoint);
                worldEnd = ToWorldPoint(gizmoTarget, endPoint);
            }
            else
            {
                GetAxisGizmoPoints(
                    gizmoTarget,
                    out worldStart,
                    out worldEnd
                );
            }

            Gizmos.color = Color.white;
            Gizmos.DrawLine(worldStart, worldEnd);

            Gizmos.color = Color.green;
            Gizmos.DrawSphere(worldStart, gizmoPointSize);

            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(worldEnd, gizmoPointSize);

            Gizmos.color = Color.yellow;
            DrawArrowHead(worldStart, worldEnd);

            if (interactionMode == InteractionMode.Toggle)
                DrawArrowHead(worldEnd, worldStart);
        }

        private Vector3 ToWorldPoint(
            Transform gizmoTarget,
            Vector3 configuredPoint)
        {
            if (positionSpace == PositionSpace.World)
                return configuredPoint;

            Transform parent = gizmoTarget.parent;
            return parent != null
                ? parent.TransformPoint(configuredPoint)
                : configuredPoint;
        }

        private void GetAxisGizmoPoints(
            Transform gizmoTarget,
            out Vector3 worldStart,
            out Vector3 worldEnd)
        {
            Vector3 axis = movementAxis.sqrMagnitude < Epsilon
                ? Vector3.forward
                : movementAxis.normalized;

            if (positionSpace == PositionSpace.World)
            {
                Vector3 baseWorld =
                    Application.isPlaying && initialPoseCaptured
                        ? initialWorldPosition
                        : gizmoTarget.position;

                worldStart = baseWorld + axis * minDistance;
                worldEnd = baseWorld + axis * maxDistance;
                return;
            }

            Vector3 baseLocal =
                Application.isPlaying && initialPoseCaptured
                    ? initialLocalPosition
                    : gizmoTarget.localPosition;

            Vector3 localStart = baseLocal + axis * minDistance;
            Vector3 localEnd = baseLocal + axis * maxDistance;

            Transform parent = gizmoTarget.parent;
            if (parent != null)
            {
                worldStart = parent.TransformPoint(localStart);
                worldEnd = parent.TransformPoint(localEnd);
            }
            else
            {
                worldStart = localStart;
                worldEnd = localEnd;
            }
        }

        private void DrawArrowHead(Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            if (direction.sqrMagnitude < Epsilon)
                return;

            direction.Normalize();

            Vector3 side = Vector3.Cross(direction, Vector3.up);
            if (side.sqrMagnitude < Epsilon)
                side = Vector3.Cross(direction, Vector3.right);

            side.Normalize();

            Vector3 back = -direction * gizmoArrowSize;
            Vector3 left = to + back + side * gizmoArrowSize * 0.5f;
            Vector3 right = to + back - side * gizmoArrowSize * 0.5f;

            Gizmos.DrawLine(to, left);
            Gizmos.DrawLine(to, right);
        }
    }
}
