using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMotor))]
public class PlayerAnimationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMotor motor;
    [SerializeField] private Animator animator;

    [Header("Animator Damp")]
    [Min(0f)] [SerializeField] private float movementDamp = 0.12f;

    [Header("Animation Playback Multipliers")]
    [Min(0f)] [SerializeField] private float walkPlayback = 1f;
    [Min(0f)] [SerializeField] private float runPlayback = 1f;
    [Min(0f)] [SerializeField] private float crouchPlayback = 1f;
    [Min(0f)] [SerializeField] private float pronePlayback = 1f;

    [Header("Turn In Place")]
    [SerializeField] private float fullTurnSpeed = 120f;
    [SerializeField] private float turnStartSpeed = 5f;
    [SerializeField] private float turnDamp = 0.08f;

    [Header("Upper Body Layer Settings")]
    [SerializeField] private int upperBodyLayerIndex = 1;

    private float previousYaw;

    // Hashes للحركة الأساسية (القدمين والجسم)
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveYHash = Animator.StringToHash("MoveY");
    private static readonly int MoveAmountHash = Animator.StringToHash("MoveAmount");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int RunningHash = Animator.StringToHash("Running");
    private static readonly int CrouchingHash = Animator.StringToHash("Crouching");
    private static readonly int ProneHash = Animator.StringToHash("Prone");
    private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
    private static readonly int LocomotionPlaybackHash = Animator.StringToHash("LocomotionPlayback");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int TurnHash = Animator.StringToHash("Turn");
    private static readonly int TurningHash = Animator.StringToHash("Turning");
    
    // Hash الخاص بالكشاف (Bool فقط)
    private static readonly int IsHoldingFlashlightHash = Animator.StringToHash("IsHoldingFlashlight");

    public Animator CurrentAnimator => animator;

    private void Awake()
    {
        ResolveReferences();
        previousYaw = transform.eulerAngles.y;
    }

    private void OnEnable()
    {
        ResolveReferences();
        if (motor != null)
            motor.JumpRequested += HandleJumpRequested;
    }

    private void OnDisable()
    {
        if (motor != null)
            motor.JumpRequested -= HandleJumpRequested;
    }

    private void Update()
    {
        if (motor == null || animator == null)
            return;

        // 1. تحديث مدخلات الحركة الخاصة بالقدمين (Blend Tree)
        Vector2 move = Vector2.ClampMagnitude(motor.MoveInput, 1f);
        float moveAmount = move.magnitude;

        animator.SetFloat(MoveXHash, move.x, movementDamp, Time.deltaTime);
        animator.SetFloat(MoveYHash, move.y, movementDamp, Time.deltaTime);
        animator.SetFloat(MoveAmountHash, moveAmount, movementDamp, Time.deltaTime);

        // 2. تحديث حالات الشخصية (قفز، جري، انحناء، أرضية)
        animator.SetFloat(VerticalSpeedHash, motor.VerticalVelocity);
        animator.SetBool(GroundedHash, motor.IsGrounded);
        animator.SetBool(RunningHash, motor.IsRunning);
        animator.SetBool(CrouchingHash, motor.Stance == PlayerStance.Crouching);
        animator.SetBool(ProneHash, motor.Stance == PlayerStance.Prone);

        animator.SetFloat(LocomotionPlaybackHash, GetPlaybackMultiplier());
    }

    private void LateUpdate()
    {
        if (motor == null || animator == null)
            return;

        // 3. حساب الدوران في المكان (Turn in Place)
        float currentYaw = transform.eulerAngles.y;
        float deltaYaw = Mathf.DeltaAngle(previousYaw, currentYaw);
        float angularSpeed = Time.deltaTime > 0f ? deltaYaw / Time.deltaTime : 0f;

        bool isStationary = motor.MoveInput.sqrMagnitude < 0.01f;
        bool canTurnInPlace = motor.IsGrounded && motor.Stance == PlayerStance.Standing && isStationary;
        bool turning = canTurnInPlace && Mathf.Abs(angularSpeed) > turnStartSpeed;

        float turnAmount = turning ? Mathf.Clamp(angularSpeed / fullTurnSpeed, -1f, 1f) : 0f;

        animator.SetFloat(TurnHash, turnAmount, turnDamp, Time.deltaTime);
        animator.SetBool(TurningHash, turning);

        previousYaw = currentYaw;
    }

    /// <summary>
    /// التحكم بحالة حمل الكشاف للجزء العلوي باستخدام Bool فقط
    /// </summary>
    public void SetUpperBodyFlashlightState(bool isHolding)
    {
        if (animator == null) return;
        animator.SetBool(IsHoldingFlashlightHash, isHolding);
    }

    private void HandleJumpRequested()
    {
        if (animator != null)
            animator.SetTrigger(JumpHash);
    }

    private void ResolveReferences()
    {
        if (motor == null) motor = GetComponent<PlayerMotor>();
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
    }

    private float GetPlaybackMultiplier()
    {
        if (motor == null) return 1f;
        if (motor.Stance == PlayerStance.Prone) return pronePlayback;
        if (motor.Stance == PlayerStance.Crouching) return crouchPlayback;
        return motor.IsRunning ? runPlayback : walkPlayback;
    }
}