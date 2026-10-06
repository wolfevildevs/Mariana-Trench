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

        [Header("Locomotion")]
        [SerializeField, Min(0f)]
        private float movementThreshold = 0.05f;

        [SerializeField, Min(0f)]
        private float locomotionDampTime = 0.12f;

        [Header("Action Blending")]
        [SerializeField, Min(0f)]
        private float actionCrossFadeDuration = 0.12f;

        [Header("Animator State Names")]
        [SerializeField]
        private string locomotionStateName = "Locomotion";

        [SerializeField]
        private string attackStateName = "Attack";

        [SerializeField]
        private string jumpStateName = "Jump";

        [SerializeField]
        private string pounceStateName = "Pounce";

        [SerializeField]
        private string grabStateName = "Grab";

        [SerializeField]
        private string hitStateName = "Hit";

        [SerializeField]
        private string recoverStateName = "Recover";

        [SerializeField]
        private string executionStateName = "Execution";

        [SerializeField]
        private string deathStateName = "Death";


        private EnemyMotor motor;

        private int locomotionStateHash;
        private int attackStateHash;
        private int jumpStateHash;
        private int pounceStateHash;
        private int grabStateHash;
        private int hitStateHash;
        private int recoverStateHash;
        private int executionStateHash;
        private int deathStateHash;

        private static readonly int LocomotionSpeedHash =
            Animator.StringToHash("LocomotionSpeed");


        private void Awake()
        {
            motor = GetComponent<EnemyMotor>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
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


        private void UpdateLocomotion()
        {
            float targetValue = GetLocomotionValue();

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


            switch (motor.CurrentState)
            {
                case EnemyLocomotionState.Walking:
                    return 0.5f;

                case EnemyLocomotionState.Running:
                    return 1f;

                default:
                    return 0f;
            }
        }


        private void CacheAnimatorStates()
        {
            const int layerIndex = 0;

            string layerName =
                animator.GetLayerName(layerIndex);

            locomotionStateHash =
                CreateStateHash(layerName, locomotionStateName);

            attackStateHash =
                CreateStateHash(layerName, attackStateName);

            jumpStateHash =
                CreateStateHash(layerName, jumpStateName);

            pounceStateHash =
                CreateStateHash(layerName, pounceStateName);

            grabStateHash =
                CreateStateHash(layerName, grabStateName);

            hitStateHash =
                CreateStateHash(layerName, hitStateName);

            recoverStateHash =
                CreateStateHash(layerName, recoverStateName);

            executionStateHash =
                CreateStateHash(layerName, executionStateName);

            deathStateHash =
                CreateStateHash(layerName, deathStateName);
        }


        private int CreateStateHash(
            string layerName,
            string stateName)
        {
            return Animator.StringToHash(
                $"{layerName}.{stateName}"
            );
        }


        private bool PlayState(
            int stateHash,
            string stateName)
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

            animator.CrossFadeInFixedTime(
                stateHash,
                actionCrossFadeDuration,
                layerIndex,
                0f
            );

            return true;
        }


        public bool PlayAttack()
        {
            return PlayState(
                attackStateHash,
                attackStateName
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


        public bool PlayLocomotion()
        {
            return PlayState(
                locomotionStateHash,
                locomotionStateName
            );
        }
    }
}