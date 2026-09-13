using UnityEngine;

/// <summary>
/// Synchronizes PlayerMotor state with Animator parameters, handles jump triggers,
/// locomotion playback speed, and turn-in-place animation values.
/// </summary>
[DisallowMultipleComponent]

[RequireComponent(typeof(PlayerMotor))]
public class PlayerAnimationController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("PlayerMotor that provides movement, stance, jump, and grounded state to the Animator.")]
    [SerializeField] private PlayerMotor motor;

    [Tooltip("Animator component located on PlayerRoot or any of its child objects.")]
    [SerializeField] private Animator animator;

    [Header("Animator Damp")]
    [Min(0f)]
    [Tooltip("Damping time used when updating movement float parameters in the Animator.")]
    [SerializeField] private float movementDamp = 0.12f;

    [Header("Animation Playback Multipliers")]
    [Tooltip("Animator playback multiplier used while walking.")]
    [Min(0f)] [SerializeField] private float walkPlayback = 1f;
    [Tooltip("Animator playback multiplier used while running.")]
    [Min(0f)] [SerializeField] private float runPlayback = 1f;
    [Tooltip("Animator playback multiplier used while crouching.")]
    [Min(0f)] [SerializeField] private float crouchPlayback = 1f;
    [Tooltip("Animator playback multiplier used while prone.")]
    [Min(0f)] [SerializeField] private float pronePlayback = 1f;

    [Header("Turn In Place")]
    [Tooltip("Angular speed in degrees per second that maps to a full -1 or +1 turn value.")]
    [SerializeField] private float fullTurnSpeed = 120f;
    [Tooltip("Minimum absolute angular speed required before turn-in-place becomes active.")]
    [SerializeField] private float turnStartSpeed = 5f;
    [Tooltip("Damping time applied to the Animator Turn float parameter.")]
    [SerializeField] private float turnDamp = 0.08f;

    private float previousYaw;

    private static readonly int MoveXHash =
        Animator.StringToHash("MoveX");

    private static readonly int MoveYHash =
        Animator.StringToHash("MoveY");

    private static readonly int MoveAmountHash =
        Animator.StringToHash("MoveAmount");

    private static readonly int GroundedHash =
        Animator.StringToHash("Grounded");

    private static readonly int RunningHash =
        Animator.StringToHash("Running");

    private static readonly int CrouchingHash =
        Animator.StringToHash("Crouching");

    private static readonly int ProneHash =
        Animator.StringToHash("Prone");

    private static readonly int VerticalSpeedHash =
        Animator.StringToHash("VerticalSpeed");

    private static readonly int LocomotionPlaybackHash =
        Animator.StringToHash("LocomotionPlayback");

    private static readonly int JumpHash =
        Animator.StringToHash("Jump");

    private static readonly int TurnHash =
        Animator.StringToHash("Turn");

    private static readonly int TurningHash =
        Animator.StringToHash("Turning");

    /// <summary>
    /// Gets the Animator currently driven by this controller.
    /// </summary>
    public Animator CurrentAnimator => animator;

    /// <summary>
    /// Resolves component references and stores the initial yaw used by turn-in-place detection.
    /// </summary>
    private void Awake()
    {
        ResolveReferences();
        previousYaw = transform.eulerAngles.y;
    }

    /// <summary>
    /// Subscribes to jump requests emitted by PlayerMotor.
    /// </summary>
    private void OnEnable()
    {
        ResolveReferences();

        if (motor != null)
            motor.JumpRequested += HandleJumpRequested;
    }

    /// <summary>
    /// Unsubscribes from PlayerMotor events when this component is disabled.
    /// </summary>
    private void OnDisable()
    {
        if (motor != null)
            motor.JumpRequested -= HandleJumpRequested;
    }

    /// <summary>
    /// Automatically resolves references when the component is added or reset in the Inspector.
    /// </summary>
    private void Reset()
    {
        ResolveReferences();
    }

    /// <summary>
    /// Updates locomotion, grounded, stance, vertical speed, and playback Animator parameters every frame.
    /// </summary>
    private void Update()
    {
        if (motor == null || animator == null)
            return;

        Vector2 move =
            Vector2.ClampMagnitude(motor.MoveInput, 1f);

        float moveAmount = move.magnitude;

        animator.SetFloat(
            MoveXHash,
            move.x,
            movementDamp,
            Time.deltaTime);

        animator.SetFloat(
            MoveYHash,
            move.y,
            movementDamp,
            Time.deltaTime);

        animator.SetFloat(
            MoveAmountHash,
            moveAmount,
            movementDamp,
            Time.deltaTime);

        animator.SetFloat(
            VerticalSpeedHash,
            motor.VerticalVelocity);

        animator.SetBool(
            GroundedHash,
            motor.IsGrounded);

        animator.SetBool(
            RunningHash,
            motor.IsRunning);

        animator.SetBool(
            CrouchingHash,
            motor.Stance == PlayerStance.Crouching);

        animator.SetBool(
            ProneHash,
            motor.Stance == PlayerStance.Prone);

        animator.SetFloat(
            LocomotionPlaybackHash,
            GetPlaybackMultiplier());
    }

    /// <summary>
    /// Calculates stationary yaw rotation and drives the turn-in-place Animator parameters.
    /// </summary>
    private void LateUpdate()
    {
        if (motor == null || animator == null)
            return;

        float currentYaw = transform.eulerAngles.y;

        float deltaYaw = Mathf.DeltaAngle(
            previousYaw,
            currentYaw);

        float angularSpeed = Time.deltaTime > 0f
            ? deltaYaw / Time.deltaTime
            : 0f;

        bool isStationary =
            motor.MoveInput.sqrMagnitude < 0.01f;

        bool canTurnInPlace =
            motor.IsGrounded &&
            motor.Stance == PlayerStance.Standing &&
            isStationary;

        bool turning =
            canTurnInPlace &&
            Mathf.Abs(angularSpeed) > turnStartSpeed;

        float turnAmount = turning
            ? Mathf.Clamp(
                angularSpeed / fullTurnSpeed,
                -1f,
                1f)
            : 0f;

        animator.SetFloat(
            TurnHash,
            turnAmount,
            turnDamp,
            Time.deltaTime);

        animator.SetBool(
            TurningHash,
            turning);

        previousYaw = currentYaw;
    }

    /// <summary>
    /// Converts a motor jump request into the Animator Jump trigger.
    /// </summary>
    private void HandleJumpRequested()
    {
        if (animator == null)
            return;

        animator.SetTrigger(JumpHash);
    }

    /// <summary>
    /// Finds PlayerMotor and Animator references when they are not assigned manually.
    /// </summary>
    private void ResolveReferences()
    {
        if (motor == null)
            motor = GetComponent<PlayerMotor>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);
    }

    /// <summary>
    /// Returns the animation playback multiplier for the current locomotion stance.
    /// </summary>
    private float GetPlaybackMultiplier()
    {
        if (motor == null)
            return 1f;

        if (motor.Stance == PlayerStance.Prone)
            return pronePlayback;

        if (motor.Stance == PlayerStance.Crouching)
            return crouchPlayback;

        return motor.IsRunning
            ? runPlayback
            : walkPlayback;
    }
}