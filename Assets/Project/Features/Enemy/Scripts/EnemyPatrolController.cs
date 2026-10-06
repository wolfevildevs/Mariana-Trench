using UnityEngine;

namespace MarianaTrench.Enemies
{
    public enum EnemyDefaultMovementMode
    {
        Stationary,
        PatrolPoints
    }

    public enum PatrolRouteMode
    {
        Loop,
        PingPong
    }

    public enum PatrolWaitMode
    {
        Fixed,
        RandomRange
    }

    [RequireComponent(typeof(EnemyMotor))]
    [DisallowMultipleComponent]
    public sealed class EnemyPatrolController : MonoBehaviour
    {
        [Header("Default Behaviour")]
        [SerializeField]
        private EnemyDefaultMovementMode movementMode =
            EnemyDefaultMovementMode.Stationary;


        [Header("Patrol Points")]
        [SerializeField]
        private Transform[] patrolPoints;


        [Header("Patrol Order")]
        [Tooltip("When enabled, the enemy chooses patrol points randomly.")]
        [SerializeField]
        private bool randomPatrolOrder = false;

        [SerializeField]
        private PatrolRouteMode routeMode =
            PatrolRouteMode.Loop;


        [Header("Patrol Movement")]
        [SerializeField]
        private EnemyMoveRequest patrolMovement =
            EnemyMoveRequest.Walk;


        [Header("Waiting")]
        [SerializeField]
        private PatrolWaitMode waitMode =
            PatrolWaitMode.Fixed;

        [SerializeField, Min(0f)]
        private float fixedWaitTime = 2f;

        [SerializeField, Min(0f)]
        private float minimumWaitTime = 1f;

        [SerializeField, Min(0f)]
        private float maximumWaitTime = 4f;


        private EnemyMotor motor;

        private int currentPoint;
        private int direction = 1;

        private bool waiting;
        private float waitTimer;

        private bool patrolEnabled = true;


        private void Awake()
        {
            motor = GetComponent<EnemyMotor>();
        }


        private void Start()
        {
            if (movementMode ==
                EnemyDefaultMovementMode.Stationary)
            {
                motor.Stop();
                return;
            }

            if (!HasValidPatrolPoints())
                return;

            // لو الدورية عشوائية،
            // ممكن يبدأ من نقطة عشوائية.
            if (randomPatrolOrder &&
                patrolPoints.Length > 1)
            {
                currentPoint =
                    Random.Range(0, patrolPoints.Length);
            }

            MoveToCurrentPoint();
        }


        private void Update()
        {
            if (!patrolEnabled)
                return;

            if (movementMode !=
                EnemyDefaultMovementMode.PatrolPoints)
                return;

            if (!HasValidPatrolPoints())
                return;


            // العدو ينتظر في نقطة الدورية.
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


            // وصل إلى نقطة الدورية الحالية.
            if (motor.HasReachedDestination())
            {
                motor.Stop();

                StartWaiting();
            }
        }


        private void StartWaiting()
        {
            waiting = true;

            switch (waitMode)
            {
                case PatrolWaitMode.Fixed:

                    waitTimer = fixedWaitTime;
                    break;


                case PatrolWaitMode.RandomRange:

                    waitTimer = Random.Range(
                        minimumWaitTime,
                        maximumWaitTime
                    );

                    break;
            }
        }


        private void MoveToCurrentPoint()
        {
            if (!HasValidPatrolPoints())
                return;

            Transform point =
                patrolPoints[currentPoint];

            if (point == null)
                return;

            motor.TryMoveTo(
                point.position,
                patrolMovement
            );
        }


        private void SelectNextPoint()
        {
            if (patrolPoints.Length <= 1)
                return;


            if (randomPatrolOrder)
            {
                SelectRandomPoint();
                return;
            }


            SelectOrderedPoint();
        }


        private void SelectRandomPoint()
        {
            int previousPoint = currentPoint;

            // الاختيار بهذه الطريقة يضمن
            // عدم اختيار نفس النقطة الحالية.
            int randomIndex =
                Random.Range(
                    0,
                    patrolPoints.Length - 1
                );

            if (randomIndex >= previousPoint)
            {
                randomIndex++;
            }

            currentPoint = randomIndex;
        }


        private void SelectOrderedPoint()
        {
            if (routeMode ==
                PatrolRouteMode.Loop)
            {
                currentPoint =
                    (currentPoint + 1) %
                    patrolPoints.Length;

                return;
            }


            // Ping Pong
            currentPoint += direction;


            if (currentPoint >=
                patrolPoints.Length)
            {
                currentPoint =
                    patrolPoints.Length - 2;

                direction = -1;
            }
            else if (currentPoint < 0)
            {
                currentPoint = 1;
                direction = 1;
            }
        }


        private bool HasValidPatrolPoints()
        {
            return patrolPoints != null &&
                   patrolPoints.Length > 0;
        }


        public void SuspendPatrol(
            bool stopMovement = false)
        {
            patrolEnabled = false;

            waiting = false;

            if (stopMovement)
            {
                motor.Stop();
            }
        }


        public void ResumePatrol()
        {
            patrolEnabled = true;

            if (movementMode ==
                EnemyDefaultMovementMode.PatrolPoints &&
                HasValidPatrolPoints())
            {
                MoveToCurrentPoint();
            }
        }


        private void OnValidate()
        {
            if (maximumWaitTime <
                minimumWaitTime)
            {
                maximumWaitTime =
                    minimumWaitTime;
            }
        }


        private void OnDrawGizmosSelected()
        {
            if (patrolPoints == null ||
                patrolPoints.Length == 0)
                return;


            for (int i = 0;
                 i < patrolPoints.Length;
                 i++)
            {
                if (patrolPoints[i] == null)
                    continue;


                Gizmos.DrawSphere(
                    patrolPoints[i].position,
                    0.15f
                );


                // نظهر الخطوط فقط لو
                // الدورية منتظمة.
                if (!randomPatrolOrder &&
                    i < patrolPoints.Length - 1 &&
                    patrolPoints[i + 1] != null)
                {
                    Gizmos.DrawLine(
                        patrolPoints[i].position,
                        patrolPoints[i + 1].position
                    );
                }
            }
        }
    }
}