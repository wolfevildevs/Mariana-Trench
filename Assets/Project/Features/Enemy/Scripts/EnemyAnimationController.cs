using UnityEngine;

namespace MarianaTrench.Enemies
{
    [RequireComponent(typeof(EnemyMotor))]
    [DisallowMultipleComponent]
    public sealed class EnemyAnimationController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private Animator animator;


        // =========================================================
        // Locomotion
        // =========================================================

        [Header("Locomotion")]

        [SerializeField, Min(0f)]
        private float movementThreshold = 0.08f;

        [SerializeField, Min(0f)]
        private float locomotionDampTime = 0.06f;


        // =========================================================
        // Actions
        // =========================================================

        [Header("Action Blending")]

        [SerializeField, Min(0f)]
        private float actionCrossFadeDuration = 0.1f;


        // =========================================================
        // State Names
        // =========================================================

        [Header("Animator State Names")]

        [SerializeField]
        private string locomotionStateName =
            "Locomotion";

        [SerializeField]
        private string searchStateName =
            "Search";

        [SerializeField]
        private string scareStateName =
            "Scare";

        [SerializeField]
        private string attackStateName =
            "Attack";

        [SerializeField]
        private string jumpStateName =
            "Jump";

        [SerializeField]
        private string pounceStateName =
            "Pounce";

        [SerializeField]
        private string grabStateName =
            "Grab";

        [SerializeField]
        private string hitStateName =
            "Hit";

        [SerializeField]
        private string recoverStateName =
            "Recover";

        [SerializeField]
        private string executionStateName =
            "Execution";

        [SerializeField]
        private string deathStateName =
            "Death";


        // =========================================================
        // Runtime
        // =========================================================

        private EnemyMotor motor;


        private int locomotionStateHash;
        private int searchStateHash;
        private int scareStateHash;
        private int attackStateHash;

        private int jumpStateHash;
        private int pounceStateHash;
        private int grabStateHash;

        private int hitStateHash;
        private int recoverStateHash;

        private int executionStateHash;
        private int deathStateHash;


        private static readonly int LocomotionSpeedHash =
            Animator.StringToHash(
                "LocomotionSpeed"
            );


        // =========================================================
        // Unity
        // =========================================================

        private void Awake()
        {
            motor =
                GetComponent<EnemyMotor>();


            if (animator == null)
            {
                animator =
                    GetComponentInChildren<Animator>();
            }


            if (animator == null)
            {
                Debug.LogError(
                    $"[{name}] EnemyAnimationController: No Animator found.",
                    this
                );

                enabled = false;

                return;
            }


            CacheAnimatorStates();
        }


        private void Update()
        {
            UpdateLocomotion();
        }


        // =========================================================
        // Locomotion
        // =========================================================

        private void UpdateLocomotion()
        {
            float targetValue =
                GetLocomotionValue();


            if (targetValue <= 0.001f)
            {
                animator.SetFloat(
                    LocomotionSpeedHash,
                    0f
                );

                return;
            }


            animator.SetFloat(
                LocomotionSpeedHash,
                targetValue,
                locomotionDampTime,
                Time.deltaTime
            );
        }


        private float GetLocomotionValue()
        {
            if (motor.IsMovementLocked)
                return 0f;


            float speed =
                motor.Velocity.magnitude;


            if (speed <= movementThreshold)
                return 0f;


            float walkSpeed =
                Mathf.Max(
                    motor.WalkSpeed,
                    0.01f
                );


            float runSpeed =
                Mathf.Max(
                    motor.RunSpeed,
                    walkSpeed + 0.01f
                );


            // Idle -> Walk
            if (speed <= walkSpeed)
            {
                float normalized =
                    Mathf.InverseLerp(
                        0f,
                        walkSpeed,
                        speed
                    );


                return Mathf.Lerp(
                    0f,
                    0.5f,
                    normalized
                );
            }


            // Walk -> Run
            float runNormalized =
                Mathf.InverseLerp(
                    walkSpeed,
                    runSpeed,
                    speed
                );


            return Mathf.Lerp(
                0.5f,
                1f,
                runNormalized
            );
        }


        // =========================================================
        // Hashes
        // =========================================================

        private void CacheAnimatorStates()
        {
            const int layerIndex = 0;


            string layerName =
                animator.GetLayerName(
                    layerIndex
                );


            locomotionStateHash =
                CreateStateHash(
                    layerName,
                    locomotionStateName
                );


            searchStateHash =
                CreateStateHash(
                    layerName,
                    searchStateName
                );


            scareStateHash =
                CreateStateHash(
                    layerName,
                    scareStateName
                );


            attackStateHash =
                CreateStateHash(
                    layerName,
                    attackStateName
                );


            jumpStateHash =
                CreateStateHash(
                    layerName,
                    jumpStateName
                );


            pounceStateHash =
                CreateStateHash(
                    layerName,
                    pounceStateName
                );


            grabStateHash =
                CreateStateHash(
                    layerName,
                    grabStateName
                );


            hitStateHash =
                CreateStateHash(
                    layerName,
                    hitStateName
                );


            recoverStateHash =
                CreateStateHash(
                    layerName,
                    recoverStateName
                );


            executionStateHash =
                CreateStateHash(
                    layerName,
                    executionStateName
                );


            deathStateHash =
                CreateStateHash(
                    layerName,
                    deathStateName
                );
        }


        private int CreateStateHash(
            string layerName,
            string stateName)
        {
            return Animator.StringToHash(
                $"{layerName}.{stateName}"
            );
        }


        // =========================================================
        // State Playback
        // =========================================================

        private bool PlayState(
            int stateHash,
            string stateName,
            bool forceRestart = false)
        {
            const int layerIndex = 0;


            if (!animator.HasState(
                    layerIndex,
                    stateHash))
            {
                Debug.LogWarning(
                    $"[{name}] Animator state '{stateName}' does not exist.",
                    this
                );

                return false;
            }


            AnimatorStateInfo current =
                animator.GetCurrentAnimatorStateInfo(
                    layerIndex
                );


            // لو نفس State شغالة بالفعل
            // ومش مطلوب Restart، سيبها تكمل.
            if (!forceRestart &&
                !animator.IsInTransition(layerIndex) &&
                current.fullPathHash == stateHash)
            {
                return true;
            }


            // =====================================================
            // Force Restart
            // =====================================================

            if (forceRestart)
            {
                // نعيد نفس الأنيميشن من Frame 0 مباشرة.
                animator.Play(
                    stateHash,
                    layerIndex,
                    0f
                );

                return true;
            }


            // =====================================================
            // Normal Cross Fade
            // =====================================================

            animator.CrossFadeInFixedTime(
                stateHash,
                actionCrossFadeDuration,
                layerIndex,
                0f
            );


            return true;
        }


        // =========================================================
        // Public Animation API
        // =========================================================

        public bool PlayLocomotion()
        {
            return PlayState(
                locomotionStateHash,
                locomotionStateName
            );
        }


        public bool PlaySearch()
        {
            return PlayState(
                searchStateHash,
                searchStateName
            );
        }


        public bool PlayScare()
        {
            return PlayState(
                scareStateHash,
                scareStateName
            );
        }


        public bool PlayAttack(
            bool forceRestart = false)
        {
            return PlayState(
                attackStateHash,
                attackStateName,
                forceRestart
            );
        }


        public bool PlayJump()
        {
            return PlayState(
                jumpStateHash,
                jumpStateName
            );
        }


        public bool PlayPounce()
        {
            return PlayState(
                pounceStateHash,
                pounceStateName
            );
        }


        public bool PlayGrab()
        {
            return PlayState(
                grabStateHash,
                grabStateName
            );
        }


        public bool PlayHit()
        {
            return PlayState(
                hitStateHash,
                hitStateName
            );
        }


        public bool PlayRecover()
        {
            return PlayState(
                recoverStateHash,
                recoverStateName
            );
        }


        public bool PlayExecution()
        {
            return PlayState(
                executionStateHash,
                executionStateName
            );
        }


        public bool PlayDeath()
        {
            return PlayState(
                deathStateHash,
                deathStateName
            );
        }
    }
}