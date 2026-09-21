using System;
using UnityEngine;

/// <summary>
/// Core player locomotion controller. Handles movement, sprinting, gravity, animation-timed jumping,
/// stance changes, CharacterController resizing, stance clearance checks, crouch/prone penetration prevention,
/// head/camera movement and rotation clearance, and collision-safe yaw rotation with optional automatic wall clearance nudging.
/// </summary>
[DisallowMultipleComponent]

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInputReader))]
/// Implementation is split across partial files by responsibility while preserving one Unity component and all serialized data.
public partial class PlayerMotor : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Player input source used for movement, sprint, jump, crouch, and prone commands.")]
    [SerializeField] private PlayerInputReader input;
    [Tooltip("Optional transform placed near the player feet for ground checks. Leave empty to use CharacterController.isGrounded.")]
    [SerializeField] private Transform groundCheck;

    [Header("Movement Speeds")]
    [Tooltip("Maximum movement speed while walking.")]
    [Min(0f)] [SerializeField] private float walkSpeed = 4f;
    [Tooltip("Maximum movement speed while sprinting.")]
    [Min(0f)] [SerializeField] private float runSpeed = 7f;
    [Tooltip("Maximum movement speed while crouching.")]
    [Min(0f)] [SerializeField] private float crouchSpeed = 2.25f;
    [Tooltip("Maximum movement speed while prone.")]
    [Min(0f)] [SerializeField] private float proneSpeed = 1.2f;
    [Tooltip("Rate at which planar velocity approaches the requested movement velocity.")]
    [Min(0f)] [SerializeField] private float acceleration = 18f;
    [Tooltip("Rate at which planar velocity returns to zero when movement input stops.")]
    [Min(0f)] [SerializeField] private float deceleration = 24f;

    [Header("Jump & Gravity")]
    [Tooltip("Target jump height used to calculate the vertical takeoff velocity.")]
    [Min(0f)] [SerializeField] private float jumpHeight = 1.5f;
    [Tooltip("Gravity acceleration applied to the player every frame. Use a negative value.")]
    [SerializeField] private float gravity = -20f;
    [Tooltip("Allows jump requests while the player is crouching.")]
    [SerializeField] private bool allowJumpWhileCrouched = false;
    [Tooltip("Maximum time to wait for the jump Animation Event before cancelling the queued jump.")]
    [Min(0.1f)] [SerializeField] private float jumpEventTimeout = 1f;

    [Header("Ground Check")]
    [Tooltip("Radius of the optional ground-check sphere.")]
    [Min(0.01f)] [SerializeField] private float groundDistance = 0.2f;
    [Tooltip("Layers considered valid ground by the optional ground-check sphere.")]
    [SerializeField] private LayerMask groundMask = ~0;

    [Header("Character Controller Heights")]
    [Tooltip("CharacterController height used while standing.")]
    [Min(0.2f)] [SerializeField] private float standingHeight = 1.8f;
    [Tooltip("CharacterController height used while crouching.")]
    [Min(0.2f)] [SerializeField] private float crouchingHeight = 1.2f;
    [Tooltip("CharacterController height used while prone.")]
    [Min(0.2f)] [SerializeField] private float proneHeight = 0.65f;
    [Tooltip("Speed used to resize the CharacterController when changing stance.")]
    [Min(0.01f)] [SerializeField] private float stanceResizeSpeed = 8f;
    [Tooltip("Layers checked for overhead obstructions before entering a taller stance.")]
    [SerializeField] private LayerMask obstructionMask = ~0;

    [Header("Stance Entry Clearance")]
    [Tooltip("Layers that block crouch/prone entry and stance movement checks. Do not include the Player layer.")]
    [SerializeField] private LayerMask stanceBlockMask = ~0;
    [Tooltip("Small safety margin kept between stance check volumes and nearby surfaces.")]
    [Min(0f)] [SerializeField] private float stanceCheckSkin = 0.03f;

    [Header("Crouch Clearance - CheckBox")]
    [Tooltip("Half-width of the crouch check box. The original field name is kept to preserve existing Inspector values.")]
    [Min(0.05f)] [SerializeField] private float crouchCheckRadius = 0.28f;
    [Tooltip("Total height of the crouch clearance box.")]
    [Min(0.2f)] [SerializeField] private float crouchCheckHeight = 1.05f;
    [Tooltip("Front-to-back depth of the crouch clearance box.")]
    [Min(0.05f)] [SerializeField] private float crouchCheckDepth = 0.55f;
    [Tooltip("Forward/backward offset of the crouch check box relative to PlayerRoot.")]
    [SerializeField] private float crouchCheckForwardOffset = 0f;

    [Header("Prone Clearance - CheckBox")]
    [Tooltip("Half-width of the prone check box. The original field name is kept to preserve existing Inspector values.")]
    [Min(0.05f)] [SerializeField] private float proneCheckRadius = 0.23f;
    [Tooltip("Front-to-back length of the prone clearance box.")]
    [Min(0.2f)] [SerializeField] private float proneCheckLength = 1.4f;
    [Tooltip("Vertical position of the prone check box center relative to PlayerRoot.")]
    [Min(0.05f)] [SerializeField] private float proneCheckHeight = 0.30f;
    [Tooltip("Total height of the prone clearance box.")]
    [Min(0.05f)] [SerializeField] private float proneCheckBoxHeight = 0.45f;
    [Tooltip("Forward/backward offset for the prone check box when the visible body is not centered on PlayerRoot.")]
    [SerializeField] private float proneCheckForwardOffset = 0f;

    [Header("Crouch Movement Blocking - BoxCast")]
    [Tooltip("Prevents the crouched body volume from moving through blocking geometry.")]
    [SerializeField] private bool preventCrouchPenetration = true;
    [Tooltip("Small gap kept between the crouch body volume and an obstacle while moving.")]
    [Min(0f)] [SerializeField] private float crouchMoveSkin = 0.03f;

    [Header("Prone Movement Blocking - BoxCast")]
    [Tooltip("Prevents the prone body volume from crawling through blocking geometry.")]
    [SerializeField] private bool preventPronePenetration = true;
    [Tooltip("Small gap kept between the prone body volume and an obstacle while moving.")]
    [Min(0f)] [SerializeField] private float proneMoveSkin = 0.03f;

    [Header("Head / Camera Clearance")]
    [Tooltip("Prevents player movement from carrying the head/camera clearance volume into blocking geometry. The camera itself is never repositioned by this system.")]
    [SerializeField] private bool preventHeadCameraPenetration = true;
    [Tooltip("Optional transform used as the base position of the head/camera clearance sphere. Create an empty object near the eyes/head for direct visual control. If left empty, the gameplay camera is used.")]
    [SerializeField] private Transform headClearanceProbe;
    [Tooltip("Additional position offset applied on top of the probe position. Use this to fine-tune the clearance sphere without moving the probe object itself.")]
    [SerializeField] private Vector3 headClearanceOffset = Vector3.zero;
    [Tooltip("When enabled, Head Clearance Offset is interpreted in PlayerRoot local space. When disabled, the offset is interpreted in world space.")]
    [SerializeField] private bool useLocalHeadClearanceOffset = true;
    [Tooltip("Gameplay camera reference used as a fallback probe and optionally to respect the Near Clip Plane. Automatically resolved from children when left empty.")]
    [SerializeField] private Camera playerCamera;
    [Tooltip("Layers that block head/camera movement. Player-owned colliders are ignored automatically.")]
    [SerializeField] private LayerMask headClearanceBlockMask = ~0;
    [Tooltip("Radius of the head/camera clearance sphere used to stop player movement before the view reaches geometry.")]
    [Min(0.01f)] [SerializeField] private float headClearanceRadius = 0.08f;
    [Tooltip("Additional safety gap kept between the clearance sphere and blocking geometry.")]
    [Min(0f)] [SerializeField] private float headClearanceSkin = 0.02f;
    [Tooltip("When enabled, the effective clearance radius is never smaller than the gameplay camera Near Clip Plane.")]
    [SerializeField] private bool respectCameraNearClipPlane = true;
    [Tooltip("Allows the player to move out of geometry if the head/camera clearance sphere begins a frame already overlapping a blocker. This prevents zero-distance SphereCast hits from freezing movement.")]
    [SerializeField] private bool allowHeadClearanceOverlapRecovery = true;
    [Tooltip("Enables head/camera movement and rotation safety while prone. Disable this when the prone probe naturally sits close to the ground and would otherwise block crawling.")]
    [SerializeField] private bool enableHeadCameraSafetyWhileProne = false;

    [Header("Head / Camera Rotation Safety")]
    [Tooltip("Prevents yaw rotation from swinging the configured head/camera clearance sphere through blocking geometry. This works in Standing, Crouching, and Prone.")]
    [SerializeField] private bool preventHeadCameraRotationPenetration = true;
    [Tooltip("Maximum angular step in degrees used while sweeping the clearance sphere through a requested yaw rotation. Smaller values are more precise but perform more physics checks.")]
    [Range(1f, 30f)] [SerializeField] private float headCameraRotationSweepStepDegrees = 5f;

    [Header("Rotation Safety")]
    [Tooltip("Prevents the crouch or prone body volume from rotating through blocking geometry.")]
    [SerializeField] private bool preventStanceRotationPenetration = true;
    [Tooltip("When a requested body or head/camera rotation is blocked, tries to move the player a short distance away from geometry before limiting the rotation. Head/camera blocks prioritize a small backward nudge first.")]
    [SerializeField] private bool enableRotationAutoNudge = true;
    [Tooltip("Maximum horizontal distance the automatic rotation solver may move the player to create enough turning clearance.")]
    [Min(0f)] [SerializeField] private float rotationAutoNudgeMaxDistance = 0.18f;
    [Tooltip("Distance increment used while searching for the smallest valid automatic nudge.")]
    [Min(0.005f)] [SerializeField] private float rotationAutoNudgeStep = 0.02f;
    [Tooltip("Number of binary-search refinement steps used to find the largest safe partial rotation when a full turn is still blocked.")]
    [Range(1, 10)] [SerializeField] private int rotationBinarySearchIterations = 6;
    [Tooltip("Side-angle used by the auto-nudge solver when the direct push-away direction is not enough.")]
    [Range(0f, 90f)] [SerializeField] private float rotationNudgeProbeAngle = 35f;

    private CharacterController controller;
    private Vector3 planarVelocity;
    private float verticalVelocity;
    private PlayerStance stance = PlayerStance.Standing;
    private bool jumpQueued;
    private float jumpQueuedTime;

    // Debug information used by Gizmos while playing.
    private Vector3 lastCrouchCastStart;
    private Vector3 lastCrouchCastEnd;
    private bool lastCrouchMoveBlocked;
    private RaycastHit lastCrouchMoveHit;

    private Vector3 lastProneCastStart;
    private Vector3 lastProneCastEnd;
    private bool lastProneMoveBlocked;
    private RaycastHit lastProneMoveHit;

    private Vector3 lastHeadClearanceCastStart;
    private Vector3 lastHeadClearanceCastEnd;
    private bool lastHeadClearanceBlocked;
    private bool lastHeadClearanceRecovering;
    private RaycastHit lastHeadClearanceHit;

    private bool lastHeadRotationBlocked;
    private Vector3 lastHeadRotationRequestedCenter;
    private Vector3 lastHeadRotationAppliedCenter;
    private Vector3 lastHeadRotationAwayDirection;

    private bool lastRotationBlocked;
    private bool lastRotationUsedNudge;
    private Vector3 lastRotationOriginalPosition;
    private Vector3 lastRotationSolvedPosition;
    private Quaternion lastRotationRequestedRotation;
    private Quaternion lastRotationAppliedRotation;

    /// <summary>
    /// Raised whenever the player successfully changes stance.
    /// </summary>
    public event Action<PlayerStance> StanceChanged;
    /// <summary>
    /// Raised when a valid jump is requested so the animation system can start the jump animation.
    /// </summary>
    public event Action JumpRequested;

    /// <summary>Current player stance.</summary>
    public PlayerStance Stance => stance;
    /// <summary>True when the player is currently touching valid ground.</summary>
    public bool IsGrounded { get; private set; }
    /// <summary>True while the player is standing, moving, and actively sprinting.</summary>
    public bool IsRunning { get; private set; }
    /// <summary>True while waiting for the jump Animation Event to apply the jump impulse.</summary>
    public bool IsJumpQueued => jumpQueued;
    /// <summary>Current movement input read from PlayerInputReader.</summary>
    public Vector2 MoveInput => input != null ? input.Move : Vector2.zero;
    /// <summary>Current horizontal movement speed in world units per second.</summary>
    public float PlanarSpeed => new Vector2(planarVelocity.x, planarVelocity.z).magnitude;
    /// <summary>Current vertical velocity used for gravity and jumping.</summary>
    public float VerticalVelocity => verticalVelocity;
    /// <summary>Configured maximum walking speed.</summary>
    public float WalkSpeed => walkSpeed;
    /// <summary>Configured maximum running speed.</summary>
    public float RunSpeed => runSpeed;
    /// <summary>Configured maximum crouch movement speed.</summary>
    public float CrouchSpeed => crouchSpeed;
    /// <summary>Configured maximum prone movement speed.</summary>
    public float ProneSpeed => proneSpeed;

    /// <summary>
    /// Resolves references and initializes the CharacterController at standing height.
    /// </summary>
    private void Awake()
    {
        ResolveReferences();
        ApplyControllerHeightInstant(standingHeight);
    }

    /// <summary>
    /// Resolves references when the component is added or reset in the Inspector.
    /// </summary>
    private void Reset()
    {
        ResolveReferences();
    }

    /// <summary>
    /// Executes the complete per-frame motor pipeline in a deterministic order:
    /// ground check, stance input, controller resize, horizontal movement, jump request, and final movement.
    /// </summary>
    private void Update()
    {
        if (controller == null)
            return;

        CheckGround();
        HandleStanceInput();
        UpdateControllerHeight();
        HandleHorizontalMovement();
        HandleJumpRequest();
        UpdateJumpRequestTimeout();
        ApplyGravityAndMove();
    }

    /// <summary>
    /// Finds the CharacterController and PlayerInputReader when they are not assigned.
    /// </summary>
    private void ResolveReferences()
    {
        if (controller == null)
            controller = GetComponent<CharacterController>();

        if (input == null)
            input = GetComponent<PlayerInputReader>();

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>(true);

    }
}
