using UnityEngine;
using UnityEngine.AI;

namespace MarianaTrench.Enemies
{
    public enum EnemyMoveRequest { Walk, Run }

    public enum EnemyLocomotionState
    {
        Idle,
        Walking,
        Running,
        MovementLocked
    }

    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(EnemyCapabilities))]
    [DisallowMultipleComponent]
    public sealed class EnemyMotor : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] private float walkSpeed = 1.6f;
        [SerializeField, Min(0f)] private float runSpeed = 4.5f;
        [SerializeField, Min(0f)] private float stoppingDistance = 0.3f;
        [SerializeField, Min(0f)] private float arrivalTolerance = 0.08f;

        [Header("Rotation")]
        [SerializeField, Min(0f)] private float angularSpeed = 360f;

        private NavMeshAgent agent;
        private EnemyCapabilities capabilities;
        private bool movementLocked;

        public EnemyLocomotionState CurrentState { get; private set; } = EnemyLocomotionState.Idle;
        public Vector3 Velocity => agent != null ? agent.velocity : Vector3.zero;
        public bool IsMovementLocked => movementLocked;
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => runSpeed;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            capabilities = GetComponent<EnemyCapabilities>();
            agent.stoppingDistance = stoppingDistance;
            agent.angularSpeed = angularSpeed;
            agent.updateRotation = true;
            agent.autoBraking = true;
        }

        public bool TryMoveTo(Vector3 destination, EnemyMoveRequest moveRequest, float customStoppingDistance = -1f)
        {
            if (movementLocked || !agent.enabled || !agent.isOnNavMesh)
                return false;

            agent.stoppingDistance = customStoppingDistance >= 0f ? customStoppingDistance : stoppingDistance;

            switch (moveRequest)
            {
                case EnemyMoveRequest.Walk:
                    if (!capabilities.CanWalk)
                    {
                        Stop();
                        return false;
                    }
                    agent.speed = walkSpeed;
                    CurrentState = EnemyLocomotionState.Walking;
                    break;

                case EnemyMoveRequest.Run:
                    if (!capabilities.CanRun)
                    {
                        if (!capabilities.CanWalk)
                        {
                            Stop();
                            return false;
                        }
                        agent.speed = walkSpeed;
                        CurrentState = EnemyLocomotionState.Walking;
                    }
                    else
                    {
                        agent.speed = runSpeed;
                        CurrentState = EnemyLocomotionState.Running;
                    }
                    break;
            }

            agent.isStopped = false;
            return agent.SetDestination(destination);
        }

        public void Stop()
        {
            if (agent == null)
                return;

            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                if (agent.hasPath)
                    agent.ResetPath();
            }

            if (!movementLocked)
                CurrentState = EnemyLocomotionState.Idle;
        }

        public void SetMovementLocked(bool locked)
        {
            movementLocked = locked;
            if (locked)
            {
                Stop();
                CurrentState = EnemyLocomotionState.MovementLocked;
            }
            else
            {
                CurrentState = EnemyLocomotionState.Idle;
            }
        }

        public void FacePosition(Vector3 worldPosition)
        {
            Vector3 direction = worldPosition - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude <= 0.0001f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                angularSpeed * Time.deltaTime
            );
        }

        public bool HasReachedDestination()
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh || agent.pathPending)
                return false;

            if (float.IsInfinity(agent.remainingDistance))
                return false;

            return agent.remainingDistance <= agent.stoppingDistance + arrivalTolerance;
        }
    }
}
