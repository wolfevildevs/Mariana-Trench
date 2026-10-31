using UnityEngine;
using UnityEngine.AI;

namespace MarianaTrench.Enemies
{
    public enum EnemyAIState
    {
        Idle,
        Patrol,
        Scare,
        Chase,
        Attack,
        Search,
        ReturnHome
    }

    [RequireComponent(typeof(EnemyMotor))]
    [RequireComponent(typeof(EnemyCapabilities))]
    [RequireComponent(typeof(EnemyVisionSensor))]
    [RequireComponent(typeof(EnemyAnimationController))]
    [DisallowMultipleComponent]
    public sealed class EnemyAIController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private EnemyPatrolController patrolController;

        [SerializeField]
        private Transform homePoint;


        // =========================================================
        // Scare
        // =========================================================

        [Header("Scare")]

        [SerializeField]
        private bool scareOncePerEncounter = true;

        [SerializeField, Min(0f)]
        private float scareRange = 3f;

        [Tooltip("Fallback فقط لو Animation Event لم يعمل.")]
        [SerializeField, Min(0.1f)]
        private float scareFallbackDuration = 3f;


        // =========================================================
        // Chase
        // =========================================================

        [Header("Chase")]

        [SerializeField, Min(0f)]
        private float loseSightGraceTime = 1.5f;

        [SerializeField, Min(0.02f)]
        private float chaseRepathInterval = 0.15f;

        [SerializeField, Min(0f)]
        private float chaseStoppingDistance = 0.7f;


        // =========================================================
        // Attack
        // =========================================================

        [Header("Attack")]

        [SerializeField, Min(0f)]
        private float attackRange = 1.5f;

        [Tooltip("0 = الضربة التالية تبدأ فور انتهاء السابقة.")]
        [SerializeField, Min(0f)]
        private float attackCooldown = 0f;

        [Tooltip("Fallback فقط لو Animation Event لم يعمل.")]
        [SerializeField, Min(0.1f)]
        private float attackFallbackDuration = 3f;


        // =========================================================
        // Search
        // =========================================================

        [Header("Search")]

        [SerializeField, Min(0f)]
        private float searchDuration = 8f;

        [SerializeField, Min(0f)]
        private float searchRadius = 5f;

        [SerializeField, Min(0f)]
        private float minimumSearchWait = 1f;

        [SerializeField, Min(0f)]
        private float maximumSearchWait = 2.5f;

        [SerializeField, Min(1)]
        private int searchPointAttempts = 8;


        // =========================================================
        // Public
        // =========================================================

        public EnemyAIState CurrentState
        {
            get;
            private set;
        }


        // =========================================================
        // Runtime References
        // =========================================================

        private EnemyMotor motor;
        private EnemyCapabilities capabilities;
        private EnemyVisionSensor vision;
        private EnemyAnimationController animationController;


        // =========================================================
        // Runtime State
        // =========================================================

        private Vector3 homePosition;
        private Vector3 lastKnownPlayerPosition;


        // Chase
        private float lostSightTimer;
        private float nextChaseRepathTime;


        // Search
        private float searchTimer;
        private float searchWaitTimer;

        private bool movingToSearchPoint;
        private bool reachedLastKnownPosition;


        // Scare
        private bool hasScaredThisEncounter;
        private float scareFailsafeTimer;


        // Attack
        private float nextAttackAllowedTime;
        private float attackFailsafeTimer;


        // =========================================================
        // Unity
        // =========================================================

        private void Awake()
        {
            motor =
                GetComponent<EnemyMotor>();

            capabilities =
                GetComponent<EnemyCapabilities>();

            vision =
                GetComponent<EnemyVisionSensor>();

            animationController =
                GetComponent<EnemyAnimationController>();


            if (patrolController == null)
            {
                patrolController =
                    GetComponent<EnemyPatrolController>();
            }


            homePosition =
                homePoint != null
                    ? homePoint.position
                    : transform.position;
        }


        private void Start()
        {
            if (patrolController != null &&
                patrolController.HasPatrolRoute)
            {
                CurrentState =
                    EnemyAIState.Patrol;
            }
            else
            {
                CurrentState =
                    EnemyAIState.Idle;

                motor.Stop();
            }
        }


        private void Update()
        {
            bool rawVisible =
                vision.TryGetRawVisibleTarget(
                    out Vector3 visiblePosition
                );


            bool targetHidden =
                vision.IsTargetHidden;


            bool activelyTracking =
                CurrentState == EnemyAIState.Scare ||
                CurrentState == EnemyAIState.Chase ||
                CurrentState == EnemyAIState.Attack;


            // لو الوحش كان بالفعل شايف اللاعب،
            // دخول Hide Area لا يجعله يختفي فجأة.
            bool canAcquireTarget =
                rawVisible &&
                (!targetHidden || activelyTracking);


            if (canAcquireTarget &&
                capabilities.CanChase)
            {
                lastKnownPlayerPosition =
                    visiblePosition;


                if (!activelyTracking)
                {
                    if (CanStartScareNow())
                    {
                        EnterScare();
                    }
                    else
                    {
                        EnterChase();
                    }
                }
            }


            switch (CurrentState)
            {
                case EnemyAIState.Idle:
                case EnemyAIState.Patrol:
                    break;


                case EnemyAIState.Scare:

                    UpdateScare(
                        rawVisible
                    );

                    break;


                case EnemyAIState.Chase:

                    UpdateChase(
                        rawVisible
                    );

                    break;


                case EnemyAIState.Attack:

                    UpdateAttack(
                        rawVisible
                    );

                    break;


                case EnemyAIState.Search:

                    UpdateSearch();
                    break;


                case EnemyAIState.ReturnHome:

                    UpdateReturnHome();
                    break;
            }
        }


        // =========================================================
        // Scare
        // =========================================================

        private bool CanStartScareNow()
        {
            if (!capabilities.CanScare ||
                vision.Target == null)
            {
                return false;
            }


            if (scareOncePerEncounter &&
                hasScaredThisEncounter)
            {
                return false;
            }


            float distance =
                Vector3.Distance(
                    transform.position,
                    vision.Target.position
                );


            return distance <= scareRange;
        }


        private void EnterScare()
        {
            CurrentState =
                EnemyAIState.Scare;


            if (patrolController != null)
            {
                patrolController.SuspendPatrol(
                    true
                );
            }


            motor.Stop();


            hasScaredThisEncounter =
                true;


            scareFailsafeTimer =
                scareFallbackDuration;


            animationController.PlayScare();
        }


        private void UpdateScare(
            bool rawVisible)
        {
            if (vision.Target != null)
            {
                motor.FacePosition(
                    vision.Target.position
                );


                if (rawVisible)
                {
                    lastKnownPlayerPosition =
                        vision.Target.position;
                }
            }


            scareFailsafeTimer -=
                Time.deltaTime;


            if (scareFailsafeTimer <= 0f)
            {
                NotifyScareAnimationFinished();
            }
        }


        public void NotifyScareAnimationFinished()
        {
            if (CurrentState !=
                EnemyAIState.Scare)
            {
                return;
            }


            if (vision.Target != null &&
                vision.TryGetRawVisibleTarget(
                    out Vector3 visiblePosition))
            {
                lastKnownPlayerPosition =
                    visiblePosition;


                float distance =
                    Vector3.Distance(
                        transform.position,
                        vision.Target.position
                    );


                // اللاعب بالفعل قريب بعد الـScare.
                if (capabilities.CanAttack &&
                    distance <= attackRange &&
                    Time.time >= nextAttackAllowedTime)
                {
                    EnterAttack();
                    return;
                }
            }


            EnterChase();
        }


        // =========================================================
        // Chase
        // =========================================================

        private void EnterChase()
        {
            CurrentState =
                EnemyAIState.Chase;


            if (patrolController != null)
            {
                patrolController.SuspendPatrol(
                    true
                );
            }


            lostSightTimer = 0f;

            nextChaseRepathTime = 0f;


            animationController.PlayLocomotion();
        }


        private void UpdateChase(
            bool rawVisible)
        {
            if (vision.Target == null)
            {
                EnterReturnHome();
                return;
            }


            // =====================================================
            // Player Visible
            // =====================================================

            if (rawVisible)
            {
                lastKnownPlayerPosition =
                    vision.Target.position;


                lostSightTimer = 0f;


                float distance =
                    Vector3.Distance(
                        transform.position,
                        vision.Target.position
                    );


                // Scare له أولوية قبل أول ضربة.
                if (CanStartScareNow())
                {
                    EnterScare();
                    return;
                }


                // =================================================
                // Attack
                // =================================================

                if (capabilities.CanAttack &&
                    distance <= attackRange &&
                    Time.time >= nextAttackAllowedTime)
                {
                    EnterAttack();
                    return;
                }


                // =================================================
                // Chase Movement
                // =================================================

                if (Time.time >=
                    nextChaseRepathTime)
                {
                    MoveTowardPlayer();


                    nextChaseRepathTime =
                        Time.time +
                        chaseRepathInterval;
                }


                return;
            }


            // =====================================================
            // Player Lost
            // =====================================================

            lostSightTimer +=
                Time.deltaTime;


            if (Time.time >=
                nextChaseRepathTime)
            {
                motor.TryMoveTo(
                    lastKnownPlayerPosition,
                    EnemyMoveRequest.Run,
                    chaseStoppingDistance
                );


                nextChaseRepathTime =
                    Time.time +
                    chaseRepathInterval;
            }


            if (lostSightTimer <
                loseSightGraceTime)
            {
                return;
            }


            if (capabilities.CanSearch)
            {
                EnterSearch();
            }
            else
            {
                EnterReturnHome();
            }
        }


        private void MoveTowardPlayer()
        {
            if (vision.Target == null)
                return;


            lastKnownPlayerPosition =
                vision.Target.position;


            motor.TryMoveTo(
                vision.Target.position,
                EnemyMoveRequest.Run,
                chaseStoppingDistance
            );
        }


        // =========================================================
        // Attack
        // =========================================================

        private void EnterAttack()
        {
            CurrentState =
                EnemyAIState.Attack;


            motor.Stop();


            nextAttackAllowedTime =
                Time.time +
                attackCooldown;


            attackFailsafeTimer =
                attackFallbackDuration;


            // أول ضربة.
            animationController.PlayAttack();
        }


        private void StartNextAttack()
        {
            CurrentState =
                EnemyAIState.Attack;


            motor.Stop();


            nextAttackAllowedTime =
                Time.time +
                attackCooldown;


            attackFailsafeTimer =
                attackFallbackDuration;


            // مهم:
            // نجبر نفس Attack State على البدء من البداية فورًا.
            animationController.PlayAttack(
                true
            );
        }


        private void UpdateAttack(
            bool rawVisible)
        {
            if (vision.Target != null)
            {
                motor.FacePosition(
                    vision.Target.position
                );


                if (rawVisible)
                {
                    lastKnownPlayerPosition =
                        vision.Target.position;
                }
            }


            // لا نعيد تشغيل Attack هنا.
            // ننتظر Animation Event.
            attackFailsafeTimer -=
                Time.deltaTime;


            if (attackFailsafeTimer <= 0f)
            {
                NotifyAttackAnimationFinished();
            }
        }


        public void NotifyAttackAnimationFinished()
        {
            if (CurrentState !=
                EnemyAIState.Attack)
            {
                return;
            }


            // =====================================================
            // Player still inside attack range?
            // =====================================================

            if (vision.Target != null &&
                vision.TryGetRawVisibleTarget(
                    out Vector3 visiblePosition))
            {
                lastKnownPlayerPosition =
                    visiblePosition;


                float distance =
                    Vector3.Distance(
                        transform.position,
                        vision.Target.position
                    );


                if (capabilities.CanAttack &&
                    distance <= attackRange &&
                    Time.time >= nextAttackAllowedTime)
                {
                    // =============================================
                    // أهم تعديل:
                    // الضربة التالية مباشرة.
                    // لا نرجع Locomotion أو Chase.
                    // =============================================

                    StartNextAttack();
                    return;
                }
            }


            // اللاعب خرج من Range
            // أو اختفى.
            EnterChase();
        }


        // =========================================================
        // Search
        // =========================================================

        private void EnterSearch()
        {
            CurrentState =
                EnemyAIState.Search;


            searchTimer = 0f;
            searchWaitTimer = 0f;


            movingToSearchPoint = true;

            reachedLastKnownPosition = false;


            animationController.PlayLocomotion();


            MoveToSearchPosition(
                lastKnownPlayerPosition
            );
        }


        private void UpdateSearch()
        {
            if (reachedLastKnownPosition)
            {
                searchTimer +=
                    Time.deltaTime;


                if (searchTimer >=
                    searchDuration)
                {
                    animationController.PlayLocomotion();

                    EnterReturnHome();

                    return;
                }
            }


            // =====================================================
            // Moving
            // =====================================================

            if (movingToSearchPoint)
            {
                if (motor.HasReachedDestination())
                {
                    motor.Stop();


                    movingToSearchPoint =
                        false;


                    if (!reachedLastKnownPosition)
                    {
                        reachedLastKnownPosition =
                            true;
                    }


                    searchWaitTimer =
                        Random.Range(
                            minimumSearchWait,
                            maximumSearchWait
                        );


                    // الوحش يقف ويبحث حوله.
                    animationController.PlaySearch();
                }


                return;
            }


            // =====================================================
            // Search Animation Wait
            // =====================================================

            searchWaitTimer -=
                Time.deltaTime;


            if (searchWaitTimer > 0f)
                return;


            // =====================================================
            // New Search Point
            // =====================================================

            if (TryGetRandomSearchPoint(
                    out Vector3 point))
            {
                animationController.PlayLocomotion();


                MoveToSearchPosition(
                    point
                );


                movingToSearchPoint =
                    true;
            }
            else
            {
                searchWaitTimer =
                    0.5f;
            }
        }


        private void MoveToSearchPosition(
            Vector3 position)
        {
            if (capabilities.CanWalk)
            {
                motor.TryMoveTo(
                    position,
                    EnemyMoveRequest.Walk
                );
            }
            else
            {
                motor.TryMoveTo(
                    position,
                    EnemyMoveRequest.Run
                );
            }
        }


        private bool TryGetRandomSearchPoint(
            out Vector3 result)
        {
            for (int i = 0;
                 i < searchPointAttempts;
                 i++)
            {
                Vector2 randomCircle =
                    Random.insideUnitCircle *
                    searchRadius;


                Vector3 candidate =
                    lastKnownPlayerPosition +
                    new Vector3(
                        randomCircle.x,
                        0f,
                        randomCircle.y
                    );


                if (NavMesh.SamplePosition(
                        candidate,
                        out NavMeshHit hit,
                        1.5f,
                        NavMesh.AllAreas))
                {
                    result =
                        hit.position;

                    return true;
                }
            }


            result =
                Vector3.zero;


            return false;
        }


        // =========================================================
        // Return Home
        // =========================================================

        private void EnterReturnHome()
        {
            CurrentState =
                EnemyAIState.ReturnHome;


            animationController.PlayLocomotion();


            if (capabilities.CanWalk)
            {
                motor.TryMoveTo(
                    homePosition,
                    EnemyMoveRequest.Walk
                );
            }
            else
            {
                motor.TryMoveTo(
                    homePosition,
                    EnemyMoveRequest.Run
                );
            }
        }


        private void UpdateReturnHome()
        {
            if (!motor.HasReachedDestination())
                return;


            motor.Stop();


            // Encounter جديد.
            hasScaredThisEncounter =
                false;


            if (patrolController != null &&
                patrolController.HasPatrolRoute)
            {
                CurrentState =
                    EnemyAIState.Patrol;


                patrolController.ResumePatrol();
            }
            else
            {
                CurrentState =
                    EnemyAIState.Idle;
            }
        }


        // =========================================================
        // Validation
        // =========================================================

        private void OnValidate()
        {
            if (maximumSearchWait <
                minimumSearchWait)
            {
                maximumSearchWait =
                    minimumSearchWait;
            }
        }
    }
}