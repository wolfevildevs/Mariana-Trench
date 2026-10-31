using UnityEngine;

namespace MarianaTrench.Enemies
{
    public enum EnemyDefaultMovementMode { Stationary, PatrolPoints }
    public enum PatrolRouteMode { Loop, PingPong }
    public enum PatrolWaitMode { Fixed, RandomRange }

    [RequireComponent(typeof(EnemyMotor))]
    [DisallowMultipleComponent]
    public sealed class EnemyPatrolController : MonoBehaviour
    {
        [Header("Default Behaviour")]
        [SerializeField] private EnemyDefaultMovementMode movementMode = EnemyDefaultMovementMode.Stationary;

        [Header("Patrol Points")]
        [SerializeField] private Transform[] patrolPoints;

        [Header("Patrol Order")]
        [SerializeField] private bool randomPatrolOrder = false;
        [SerializeField] private PatrolRouteMode routeMode = PatrolRouteMode.Loop;

        [Header("Patrol Movement")]
        [SerializeField] private EnemyMoveRequest patrolMovement = EnemyMoveRequest.Walk;

        [Header("Waiting")]
        [SerializeField] private PatrolWaitMode waitMode = PatrolWaitMode.Fixed;
        [SerializeField, Min(0f)] private float fixedWaitTime = 2f;
        [SerializeField, Min(0f)] private float minimumWaitTime = 1f;
        [SerializeField, Min(0f)] private float maximumWaitTime = 4f;

        private EnemyMotor motor;
        private int currentPoint;
        private int direction = 1;
        private bool waiting;
        private float waitTimer;
        private bool patrolEnabled = true;

        public bool HasPatrolRoute =>
            movementMode == EnemyDefaultMovementMode.PatrolPoints && HasValidPatrolPoints();

        private void Awake() => motor = GetComponent<EnemyMotor>();

        private void Start()
        {
            if (movementMode == EnemyDefaultMovementMode.Stationary)
            {
                motor.Stop();
                return;
            }

            if (!HasValidPatrolPoints())
                return;

            currentPoint = randomPatrolOrder && patrolPoints.Length > 1
                ? GetRandomValidPointIndex(-1)
                : GetFirstValidPointIndex();

            if (currentPoint >= 0)
                MoveToCurrentPoint();
        }

        private void Update()
        {
            if (!patrolEnabled || movementMode != EnemyDefaultMovementMode.PatrolPoints || !HasValidPatrolPoints())
                return;

            if (waiting)
            {
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f)
                {
                    waiting = false;
                    SelectNextPoint();
                    MoveToCurrentPoint();
                }
                return;
            }

            if (motor.HasReachedDestination())
            {
                motor.Stop();
                StartWaiting();
            }
        }

        private void StartWaiting()
        {
            waiting = true;
            waitTimer = waitMode == PatrolWaitMode.Fixed
                ? fixedWaitTime
                : Random.Range(minimumWaitTime, maximumWaitTime);
        }

        private void MoveToCurrentPoint()
        {
            if (!HasValidPatrolPoints() || currentPoint < 0 || currentPoint >= patrolPoints.Length)
                return;

            Transform point = patrolPoints[currentPoint];
            if (point == null)
            {
                SelectNextPoint();
                return;
            }

            motor.TryMoveTo(point.position, patrolMovement);
        }

        private void SelectNextPoint()
        {
            if (patrolPoints == null || patrolPoints.Length <= 1)
                return;

            if (randomPatrolOrder)
            {
                int next = GetRandomValidPointIndex(currentPoint);
                if (next >= 0)
                    currentPoint = next;
                return;
            }

            SelectOrderedPoint();
        }

        private void SelectOrderedPoint()
        {
            if (GetValidPointCount() <= 1)
                return;

            if (routeMode == PatrolRouteMode.Loop)
            {
                int next = currentPoint;
                for (int i = 0; i < patrolPoints.Length; i++)
                {
                    next = (next + 1) % patrolPoints.Length;
                    if (patrolPoints[next] != null)
                    {
                        currentPoint = next;
                        return;
                    }
                }
                return;
            }

            for (int i = 0; i < patrolPoints.Length * 2; i++)
            {
                currentPoint += direction;

                if (currentPoint >= patrolPoints.Length)
                {
                    currentPoint = patrolPoints.Length - 2;
                    direction = -1;
                }
                else if (currentPoint < 0)
                {
                    currentPoint = 1;
                    direction = 1;
                }

                if (currentPoint >= 0 && currentPoint < patrolPoints.Length && patrolPoints[currentPoint] != null)
                    return;
            }
        }

        private int GetRandomValidPointIndex(int excludedIndex)
        {
            int validCount = GetValidPointCount();
            if (validCount <= 0) return -1;
            if (validCount == 1) return GetFirstValidPointIndex();

            int attempts = patrolPoints.Length * 3;
            for (int i = 0; i < attempts; i++)
            {
                int index = Random.Range(0, patrolPoints.Length);
                if (index != excludedIndex && patrolPoints[index] != null)
                    return index;
            }

            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (i != excludedIndex && patrolPoints[i] != null)
                    return i;
            }

            return GetFirstValidPointIndex();
        }

        private int GetFirstValidPointIndex()
        {
            if (patrolPoints == null) return -1;
            for (int i = 0; i < patrolPoints.Length; i++)
                if (patrolPoints[i] != null) return i;
            return -1;
        }

        private int GetValidPointCount()
        {
            if (patrolPoints == null) return 0;
            int count = 0;
            for (int i = 0; i < patrolPoints.Length; i++)
                if (patrolPoints[i] != null) count++;
            return count;
        }

        private bool HasValidPatrolPoints() => GetValidPointCount() > 0;

        public void SuspendPatrol(bool stopMovement = false)
        {
            patrolEnabled = false;
            waiting = false;
            if (stopMovement) motor.Stop();
        }

        public void ResumePatrol()
        {
            patrolEnabled = true;
            waiting = false;

            if (movementMode != EnemyDefaultMovementMode.PatrolPoints || !HasValidPatrolPoints())
                return;

            if (currentPoint < 0 || currentPoint >= patrolPoints.Length || patrolPoints[currentPoint] == null)
                currentPoint = GetFirstValidPointIndex();

            if (currentPoint >= 0)
                MoveToCurrentPoint();
        }

        private void OnValidate()
        {
            if (maximumWaitTime < minimumWaitTime)
                maximumWaitTime = minimumWaitTime;
        }

        private void OnDrawGizmosSelected()
        {
            if (patrolPoints == null || patrolPoints.Length == 0)
                return;

            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] == null) continue;
                Gizmos.DrawSphere(patrolPoints[i].position, 0.15f);

                if (!randomPatrolOrder)
                {
                    int nextIndex = i + 1;
                    if (nextIndex < patrolPoints.Length && patrolPoints[nextIndex] != null)
                        Gizmos.DrawLine(patrolPoints[i].position, patrolPoints[nextIndex].position);
                }
            }
        }
    }
}
