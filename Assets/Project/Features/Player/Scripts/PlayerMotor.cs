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
public class PlayerMotor : MonoBehaviour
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
    /// Applies a yaw rotation request while protecting both the crouch/prone body volume and the
    /// head/camera clearance sphere from rotating through world geometry. When a requested turn is blocked,
    /// the solver first tries a short automatic nudge, prioritizing backward movement for head/camera blocks,
    /// and then falls back to the largest safe partial rotation.
    /// </summary>
    /// <param name="requestedYawDelta">Requested yaw change in degrees for the current frame.</param>
    /// <returns>The yaw change in degrees that was actually applied.</returns>
    public float ApplySafeYawRotation(float requestedYawDelta)
    {
        if (Mathf.Abs(requestedYawDelta) <= 0.0001f)
            return 0f;

        Quaternion startRotation = transform.rotation;
        Vector3 startPosition = transform.position;
        Quaternion requestedRotation =
            Quaternion.AngleAxis(requestedYawDelta, Vector3.up) * startRotation;

        lastRotationOriginalPosition = startPosition;
        lastRotationSolvedPosition = startPosition;
        lastRotationRequestedRotation = requestedRotation;
        lastRotationAppliedRotation = startRotation;
        lastRotationBlocked = false;
        lastRotationUsedNudge = false;

        lastHeadRotationRequestedCenter =
            GetHeadClearanceCenter(startPosition, requestedRotation);

        lastHeadRotationAppliedCenter =
            GetHeadClearanceCenter(startPosition, startRotation);

        lastHeadRotationAwayDirection = Vector3.zero;
        lastHeadRotationBlocked =
            ShouldUseHeadCameraRotationSafety() &&
            !IsHeadCameraRotationSweepClear(
                startPosition,
                startRotation,
                requestedRotation,
                out lastHeadRotationAwayDirection);

        bool usesStanceRotationSafety =
            preventStanceRotationPenetration &&
            (stance == PlayerStance.Crouching || stance == PlayerStance.Prone);

        bool usesHeadRotationSafety =
            ShouldUseHeadCameraRotationSafety();

        if (!usesStanceRotationSafety && !usesHeadRotationSafety)
        {
            transform.rotation = requestedRotation;
            lastRotationAppliedRotation = requestedRotation;
            lastHeadRotationAppliedCenter =
                GetHeadClearanceCenter(transform.position, requestedRotation);
            return requestedYawDelta;
        }

        if (IsCombinedRotationClear(
            startPosition,
            startRotation,
            requestedRotation))
        {
            transform.rotation = requestedRotation;
            lastRotationAppliedRotation = requestedRotation;
            lastHeadRotationAppliedCenter =
                GetHeadClearanceCenter(transform.position, requestedRotation);
            return requestedYawDelta;
        }

        lastRotationBlocked = true;

        if (enableRotationAutoNudge &&
            IsGrounded &&
            rotationAutoNudgeMaxDistance > 0f &&
            TryFindRotationNudge(
                startPosition,
                startRotation,
                requestedRotation,
                out Vector3 nudgedPosition))
        {
            Vector3 nudge = nudgedPosition - transform.position;

            if (controller != null)
                controller.Move(nudge);
            else
                transform.position = nudgedPosition;

            lastRotationUsedNudge = nudge.sqrMagnitude > 0.000001f;
            lastRotationSolvedPosition = transform.position;

            if (IsCombinedRotationClear(
                transform.position,
                startRotation,
                requestedRotation))
            {
                transform.rotation = requestedRotation;
                lastRotationAppliedRotation = requestedRotation;
                lastHeadRotationAppliedCenter =
                    GetHeadClearanceCenter(transform.position, requestedRotation);
                return requestedYawDelta;
            }
        }

        // If the full turn is still blocked, find the largest safe fraction of the requested yaw.
        Vector3 solvePosition = transform.position;
        float safeFraction = 0f;
        float blockedFraction = 1f;

        for (int i = 0; i < rotationBinarySearchIterations; i++)
        {
            float testFraction = (safeFraction + blockedFraction) * 0.5f;
            Quaternion testRotation =
                Quaternion.AngleAxis(requestedYawDelta * testFraction, Vector3.up) *
                startRotation;

            if (IsCombinedRotationClear(
                solvePosition,
                startRotation,
                testRotation))
            {
                safeFraction = testFraction;
            }
            else
            {
                blockedFraction = testFraction;
            }
        }

        float appliedYaw = requestedYawDelta * safeFraction;
        Quaternion safeRotation =
            Quaternion.AngleAxis(appliedYaw, Vector3.up) * startRotation;

        transform.rotation = safeRotation;
        lastRotationSolvedPosition = transform.position;
        lastRotationAppliedRotation = safeRotation;
        lastHeadRotationAppliedCenter =
            GetHeadClearanceCenter(transform.position, safeRotation);

        return appliedYaw;
    }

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

    /// <summary>
    /// Updates IsGrounded using the optional ground-check sphere or CharacterController.isGrounded.
    /// </summary>
    private void CheckGround()
    {
        if (groundCheck != null)
        {
            IsGrounded = Physics.CheckSphere(
                groundCheck.position,
                groundDistance,
                groundMask,
                QueryTriggerInteraction.Ignore);
        }
        else
        {
            IsGrounded = controller.isGrounded;
        }

        if (IsGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
    }

    /// <summary>
    /// Converts movement input into stance-dependent planar velocity with acceleration and deceleration.
    /// </summary>
    private void HandleHorizontalMovement()
    {
        Vector2 moveInput = input != null
            ? Vector2.ClampMagnitude(input.Move, 1f)
            : Vector2.zero;

        IsRunning =
            stance == PlayerStance.Standing &&
            input != null &&
            input.SprintHeld &&
            moveInput.sqrMagnitude > 0.01f;

        float targetSpeed = GetCurrentMaxSpeed();

        Vector3 desiredDirection =
            transform.right * moveInput.x +
            transform.forward * moveInput.y;

        if (desiredDirection.sqrMagnitude > 1f)
            desiredDirection.Normalize();

        Vector3 desiredVelocity = desiredDirection * targetSpeed;

        float changeRate = desiredVelocity.sqrMagnitude > 0.001f
            ? acceleration
            : deceleration;

        planarVelocity = Vector3.MoveTowards(
            planarVelocity,
            desiredVelocity,
            changeRate * Time.deltaTime);
    }

    /// <summary>
    /// Queues a valid jump and notifies the animation system instead of applying the jump impulse immediately.
    /// </summary>
    private void HandleJumpRequest()
    {
        if (input == null || !input.JumpPressedThisFrame)
            return;

        if (jumpQueued || !IsGrounded || !CanJumpFromCurrentStance())
            return;

        jumpQueued = true;
        jumpQueuedTime = Time.time;
        JumpRequested?.Invoke();
    }

    /// <summary>
    /// Returns whether jumping is allowed from the current stance.
    /// </summary>
    private bool CanJumpFromCurrentStance()
    {
        return stance == PlayerStance.Standing ||
               (stance == PlayerStance.Crouching && allowJumpWhileCrouched);
    }

    /// <summary>
    /// Applies the queued jump impulse. Intended to be called by an Animation Event at the takeoff frame.
    /// </summary>
    public void ApplyJumpImpulseFromAnimation()
    {
        if (!jumpQueued)
            return;

        if (!IsGrounded || !CanJumpFromCurrentStance())
        {
            jumpQueued = false;
            return;
        }

        verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        jumpQueued = false;
    }

    /// <summary>
    /// Cancels a queued jump if its Animation Event is not received within the configured timeout.
    /// </summary>
    private void UpdateJumpRequestTimeout()
    {
        if (!jumpQueued)
            return;

        if (Time.time - jumpQueuedTime >= jumpEventTimeout)
            jumpQueued = false;
    }

    /// <summary>
    /// Applies gravity, limits crouch/prone movement against obstacles, and moves the CharacterController.
    /// </summary>
    private void ApplyGravityAndMove()
    {
        verticalVelocity += gravity * Time.deltaTime;

        // Convert planar velocity to a frame displacement so the active stance volume can be checked before CharacterController.Move.
        Vector3 horizontalDisplacement = planarVelocity * Time.deltaTime;

        if (stance == PlayerStance.Crouching && preventCrouchPenetration)
        {
            horizontalDisplacement = GetSafeCrouchDisplacement(horizontalDisplacement);
            lastProneMoveBlocked = false;
        }
        else if (stance == PlayerStance.Prone && preventPronePenetration)
        {
            horizontalDisplacement = GetSafeProneDisplacement(horizontalDisplacement);
            lastCrouchMoveBlocked = false;
        }
        else
        {
            lastCrouchMoveBlocked = false;
            lastProneMoveBlocked = false;
        }

        // Final head/camera guard: do not let root movement carry the configured
        // head/eye clearance sphere into a wall. This limits the PLAYER movement;
        // it never pulls CameraRoot away from its normal follow target.
        if (ShouldUseHeadCameraMovementSafety())
        {
            horizontalDisplacement = GetSafeHeadClearanceDisplacement(horizontalDisplacement);
        }
        else
        {
            lastHeadClearanceBlocked = false;
            lastHeadClearanceRecovering = false;
        }

        Vector3 motion = horizontalDisplacement;
        motion.y = verticalVelocity * Time.deltaTime;

        controller.Move(motion);
    }

    /// <summary>
    /// Returns whether head/camera movement safety should be active for the current stance.
    /// Prone can disable this independently so the clearance sphere does not collide with the ground and freeze crawling.
    /// </summary>
    private bool ShouldUseHeadCameraMovementSafety()
    {
        return preventHeadCameraPenetration &&
               (stance != PlayerStance.Prone || enableHeadCameraSafetyWhileProne);
    }

    /// <summary>
    /// Returns whether head/camera yaw-rotation safety should be active for the current stance.
    /// When prone head/camera safety is disabled, body-box rotation safety still remains active.
    /// </summary>
    private bool ShouldUseHeadCameraRotationSafety()
    {
        return preventHeadCameraRotationPenetration &&
               (stance != PlayerStance.Prone || enableHeadCameraSafetyWhileProne);
    }

    /// <summary>
    /// Sweeps the configured head/camera clearance sphere through the requested horizontal root displacement.
    /// If geometry would be reached, the requested player displacement is shortened before CharacterController.Move.
    /// The camera transform is never repositioned by this method.
    /// </summary>
    private Vector3 GetSafeHeadClearanceDisplacement(Vector3 desiredDisplacement)
    {
        desiredDisplacement.y = 0f;

        float distance = desiredDisplacement.magnitude;

        if (distance <= 0.00001f)
        {
            lastHeadClearanceBlocked = false;
            lastHeadClearanceRecovering = false;
            return desiredDisplacement;
        }

        Vector3 direction = desiredDisplacement / distance;
        Vector3 origin = GetHeadClearanceCenter();
        float effectiveRadius = GetEffectiveHeadClearanceRadius();

        lastHeadClearanceCastStart = origin;
        lastHeadClearanceCastEnd = origin + desiredDisplacement;
        lastHeadClearanceBlocked = false;
        lastHeadClearanceRecovering = false;

        // A moving door, an animated head target, or another external transform can place the
        // clearance sphere slightly inside geometry between motor updates. A SphereCast that starts
        // overlapped commonly reports a zero-distance hit in every direction, which would otherwise
        // reduce allowed movement to zero and permanently trap the player.
        Collider[] startingOverlaps = allowHeadClearanceOverlapRecovery
            ? Physics.OverlapSphere(
                origin,
                effectiveRadius,
                headClearanceBlockMask,
                QueryTriggerInteraction.Ignore)
            : Array.Empty<Collider>();

        RaycastHit[] hits = Physics.SphereCastAll(
            origin,
            effectiveRadius,
            direction,
            distance + headClearanceSkin,
            headClearanceBlockMask,
            QueryTriggerInteraction.Ignore);

        bool foundExternalHit = false;
        RaycastHit nearestHit = default;
        float nearestDistance = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || IsOwnCollider(hit.collider))
                continue;

            bool startedOverlapping =
                ContainsCollider(startingOverlaps, hit.collider);

            if (allowHeadClearanceOverlapRecovery &&
                startedOverlapping &&
                IsMovingAwayFromCollider(hit.collider, origin, direction))
            {
                // Ignore the zero-distance contact from a collider that already contains the sphere
                // only while the requested movement points toward that collider's nearest escape side.
                // Other colliders are still processed normally, so recovery cannot tunnel through new geometry.
                if (hit.distance <= headClearanceSkin + 0.001f)
                {
                    lastHeadClearanceRecovering = true;
                    continue;
                }
            }

            // A sphere that is merely touching a surface must always be allowed to move away from it.
            if (hit.distance <= headClearanceSkin + 0.001f &&
                Vector3.Dot(direction, hit.normal) > 0.05f)
            {
                continue;
            }

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                nearestHit = hit;
                foundExternalHit = true;
            }
        }

        if (!foundExternalHit)
            return desiredDisplacement;

        lastHeadClearanceBlocked = true;
        lastHeadClearanceHit = nearestHit;

        float allowedDistance = Mathf.Max(0f, nearestHit.distance - headClearanceSkin);
        allowedDistance = Mathf.Min(allowedDistance, distance);

        lastHeadClearanceCastEnd = origin + direction * allowedDistance;
        return direction * allowedDistance;
    }

    /// <summary>
    /// Returns the transform used as the base position of the head/camera clearance sphere.
    /// </summary>
    private Transform GetHeadClearanceProbe()
    {
        if (headClearanceProbe != null)
            return headClearanceProbe;

        if (playerCamera != null)
            return playerCamera.transform;

        Camera fallbackCamera = GetComponentInChildren<Camera>(true);
        return fallbackCamera != null
            ? fallbackCamera.transform
            : null;
    }

    /// <summary>
    /// Returns the base world-space position used before applying the configurable clearance offset.
    /// Falls back to PlayerRoot only when no probe or gameplay camera is available.
    /// </summary>
    private Vector3 GetHeadClearanceBasePosition()
    {
        Transform probe = GetHeadClearanceProbe();
        return probe != null ? probe.position : transform.position;
    }

    /// <summary>
    /// Returns the final world-space center of the head/camera clearance sphere after applying
    /// the configurable local-space or world-space offset.
    /// </summary>
    private Vector3 GetHeadClearanceCenter()
    {
        return GetHeadClearanceCenter(transform.position, transform.rotation);
    }

    /// <summary>
    /// Predicts the head/camera clearance sphere center for an arbitrary PlayerRoot position and rotation.
    /// This allows rotation safety to test where the sphere would move before the yaw is actually applied.
    /// </summary>
    private Vector3 GetHeadClearanceCenter(
        Vector3 rootPosition,
        Quaternion rootRotation)
    {
        Vector3 currentBasePosition = GetHeadClearanceBasePosition();
        Vector3 localBasePosition = transform.InverseTransformPoint(currentBasePosition);
        Vector3 rootScale = transform.lossyScale;

        Vector3 scaledLocalBase =
            Vector3.Scale(localBasePosition, rootScale);

        Vector3 predictedBasePosition =
            rootPosition +
            rootRotation * scaledLocalBase;

        Vector3 offset = useLocalHeadClearanceOffset
            ? rootRotation * Vector3.Scale(headClearanceOffset, rootScale)
            : headClearanceOffset;

        return predictedBasePosition + offset;
    }

    /// <summary>
    /// Returns the final radius used by the movement clearance query, including the optional camera Near Clip Plane.
    /// </summary>
    private float GetEffectiveHeadClearanceRadius()
    {
        float radius = Mathf.Max(0.01f, headClearanceRadius);

        if (respectCameraNearClipPlane && playerCamera != null)
            radius = Mathf.Max(radius, playerCamera.nearClipPlane);

        return radius;
    }

    /// <summary>
    /// Checks the entire swept arc of the head/camera clearance sphere between two yaw rotations.
    /// The arc is split into short angular steps so fast mouse movement cannot skip through thin geometry.
    /// </summary>
    private bool IsHeadCameraRotationSweepClear(
        Vector3 rootPosition,
        Quaternion startRotation,
        Quaternion desiredRotation,
        out Vector3 awayDirection)
    {
        awayDirection = Vector3.zero;

        if (!ShouldUseHeadCameraRotationSafety())
            return true;

        float totalAngle =
            Quaternion.Angle(startRotation, desiredRotation);

        if (totalAngle <= 0.0001f)
            return true;

        float stepDegrees =
            Mathf.Max(1f, headCameraRotationSweepStepDegrees);

        int steps =
            Mathf.Max(1, Mathf.CeilToInt(totalAngle / stepDegrees));

        float sphereRadius =
            GetEffectiveHeadClearanceRadius() +
            headClearanceSkin;

        Vector3 previousCenter =
            GetHeadClearanceCenter(rootPosition, startRotation);

        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Quaternion testRotation =
                Quaternion.Slerp(startRotation, desiredRotation, t);

            Vector3 nextCenter =
                GetHeadClearanceCenter(rootPosition, testRotation);

            Vector3 segment =
                nextCenter - previousCenter;

            float segmentDistance =
                segment.magnitude;

            if (segmentDistance > 0.00001f)
            {
                Vector3 segmentDirection =
                    segment / segmentDistance;

                RaycastHit[] hits =
                    Physics.SphereCastAll(
                        previousCenter,
                        sphereRadius,
                        segmentDirection,
                        segmentDistance,
                        headClearanceBlockMask,
                        QueryTriggerInteraction.Ignore);

                float nearestDistance =
                    float.PositiveInfinity;

                RaycastHit nearestHit =
                    default;

                bool foundHit =
                    false;

                foreach (RaycastHit hit in hits)
                {
                    if (hit.collider == null ||
                        IsOwnCollider(hit.collider))
                    {
                        continue;
                    }

                    // Allow a sphere that is touching a wall to rotate away from that wall.
                    if (hit.distance <= headClearanceSkin &&
                        Vector3.Dot(segmentDirection, hit.normal) > 0.05f)
                    {
                        continue;
                    }

                    if (hit.distance < nearestDistance)
                    {
                        nearestDistance = hit.distance;
                        nearestHit = hit;
                        foundHit = true;
                    }
                }

                if (foundHit)
                {
                    awayDirection =
                        nearestHit.normal;

                    awayDirection.y = 0f;
                    return false;
                }
            }

            Collider[] overlaps =
                Physics.OverlapSphere(
                    nextCenter,
                    sphereRadius,
                    headClearanceBlockMask,
                    QueryTriggerInteraction.Ignore);

            foreach (Collider overlap in overlaps)
            {
                if (overlap == null ||
                    IsOwnCollider(overlap))
                {
                    continue;
                }

                // This overlap is only a fallback for cases where the arc SphereCast did not
                // provide a usable hit normal. Use collider bounds instead of Collider.ClosestPoint
                // so this remains valid for non-convex MeshColliders used by level geometry.
                Vector3 away =
                    GetSafeHorizontalAwayDirection(
                        overlap,
                        nextCenter);

                awayDirection = away;
                return false;
            }

            previousCenter =
                nextCenter;
        }

        return true;
    }

    /// <summary>
    /// Checks whether moving the PlayerRoot by a short displacement keeps the head/camera clearance sphere
    /// clear of geometry. This is used to validate automatic rotation nudges.
    /// </summary>
    private bool IsHeadClearanceTranslationClear(
        Vector3 rootPosition,
        Quaternion rootRotation,
        Vector3 displacement)
    {
        float distance =
            displacement.magnitude;

        if (distance <= 0.00001f)
            return true;

        Vector3 startCenter =
            GetHeadClearanceCenter(rootPosition, rootRotation);

        Vector3 targetCenter =
            GetHeadClearanceCenter(
                rootPosition + displacement,
                rootRotation);

        Vector3 centerDisplacement =
            targetCenter - startCenter;

        float centerDistance =
            centerDisplacement.magnitude;

        if (centerDistance <= 0.00001f)
            return true;

        Vector3 direction =
            centerDisplacement / centerDistance;

        float sphereRadius =
            GetEffectiveHeadClearanceRadius() +
            headClearanceSkin;

        RaycastHit[] hits =
            Physics.SphereCastAll(
                startCenter,
                sphereRadius,
                direction,
                centerDistance,
                headClearanceBlockMask,
                QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null ||
                IsOwnCollider(hit.collider))
            {
                continue;
            }

            // Allow automatic nudging away from a surface the sphere is already touching.
            if (hit.distance <= headClearanceSkin &&
                Vector3.Dot(direction, hit.normal) > 0.05f)
            {
                continue;
            }

            return false;
        }

        Collider[] targetOverlaps =
            Physics.OverlapSphere(
                targetCenter,
                sphereRadius,
                headClearanceBlockMask,
                QueryTriggerInteraction.Ignore);

        foreach (Collider overlap in targetOverlaps)
        {
            if (overlap == null ||
                IsOwnCollider(overlap))
            {
                continue;
            }

            return false;
        }

        return true;
    }

    /// <summary>
    /// Handles crouch and prone input, validates available space, and changes stance when allowed.
    /// </summary>
    private void HandleStanceInput()
    {
        if (input == null)
            return;

        // PRONE BUTTON
        if (input.PronePressedThisFrame)
        {
            if (stance == PlayerStance.Prone)
            {
                if (CanFitHeight(standingHeight))
                {
                    SetStance(PlayerStance.Standing);
                }
                else if (CanFitHeight(crouchingHeight) && CanEnterCrouch())
                {
                    SetStance(PlayerStance.Crouching);
                }
            }
            else
            {
                if (CanEnterProne())
                    SetStance(PlayerStance.Prone);
            }

            return;
        }

        // CROUCH BUTTON
        if (!input.CrouchPressedThisFrame)
            return;

        switch (stance)
        {
            case PlayerStance.Standing:
                if (CanEnterCrouch())
                    SetStance(PlayerStance.Crouching);
                break;

            case PlayerStance.Crouching:
                if (CanFitHeight(standingHeight))
                    SetStance(PlayerStance.Standing);
                break;

            case PlayerStance.Prone:
                if (CanFitHeight(crouchingHeight) && CanEnterCrouch())
                    SetStance(PlayerStance.Crouching);
                break;
        }
    }

    // -----------------------------------------------------------------
    // Crouch target-volume validation.
    // Uses OverlapBox, like prone, so the target crouch volume can be validated while ignoring the player own colliders.
    // -----------------------------------------------------------------
    /// <summary>
    /// Checks whether the configured crouch body volume is free of external blocking colliders.
    /// </summary>
    private bool CanEnterCrouch()
    {
        Vector3 center = GetCrouchBoxCenter(transform.position);
        Vector3 halfExtents = GetCrouchHalfExtents();

        Collider[] overlaps = Physics.OverlapBox(
            center,
            halfExtents,
            GetCrouchBoxRotation(),
            stanceBlockMask,
            QueryTriggerInteraction.Ignore);

        return !ContainsExternalObstacle(overlaps);
    }

    /// <summary>
    /// Calculates the world-space center of the crouch clearance box for a supplied root position.
    /// </summary>
    private Vector3 GetCrouchBoxCenter(Vector3 rootPosition)
    {
        return GetCrouchBoxCenter(rootPosition, transform.rotation);
    }

    /// <summary>
    /// Calculates the crouch box center for an arbitrary root rotation.
    /// This is used by the rotation-clearance solver before the rotation is actually applied.
    /// </summary>
    private Vector3 GetCrouchBoxCenter(Vector3 rootPosition, Quaternion rootRotation)
    {
        float safeHeight = Mathf.Max(0.05f, crouchCheckHeight);

        // Raise the bottom of the check box by the skin value so the ground itself is not treated as an obstacle.
        float centerHeight = stanceCheckSkin + safeHeight * 0.5f;
        Vector3 up = rootRotation * Vector3.up;
        Vector3 forward = rootRotation * Vector3.forward;

        return rootPosition +
               up * centerHeight +
               forward * crouchCheckForwardOffset;
    }

    /// <summary>
    /// Returns the half-extents used by crouch OverlapBox and BoxCast queries.
    /// </summary>
    private Vector3 GetCrouchHalfExtents()
    {
        return new Vector3(
            Mathf.Max(0.01f, crouchCheckRadius),
            Mathf.Max(0.01f, crouchCheckHeight * 0.5f),
            Mathf.Max(0.01f, crouchCheckDepth * 0.5f));
    }

    /// <summary>
    /// Returns the rotation used by crouch physics queries.
    /// </summary>
    private Quaternion GetCrouchBoxRotation()
    {
        return transform.rotation;
    }

    // -----------------------------------------------------------------
    // Swept crouch body check.
    // Sweeps the crouch body volume through the requested movement to prevent penetration.
    // -----------------------------------------------------------------
    /// <summary>
    /// Sweeps the crouch volume through the desired displacement and shortens movement before an obstacle is penetrated.
    /// </summary>
    private Vector3 GetSafeCrouchDisplacement(Vector3 desiredDisplacement)
    {
        desiredDisplacement.y = 0f;

        float distance = desiredDisplacement.magnitude;
        if (distance <= 0.00001f)
        {
            lastCrouchMoveBlocked = false;
            return desiredDisplacement;
        }

        Vector3 direction = desiredDisplacement / distance;
        Vector3 center = GetCrouchBoxCenter(transform.position);
        Vector3 halfExtents = GetCrouchHalfExtents();
        Quaternion rotation = GetCrouchBoxRotation();

        lastCrouchCastStart = center;
        lastCrouchCastEnd = center + desiredDisplacement;
        lastCrouchMoveBlocked = false;

        RaycastHit[] hits = Physics.BoxCastAll(
            center,
            halfExtents,
            direction,
            rotation,
            distance + crouchMoveSkin,
            stanceBlockMask,
            QueryTriggerInteraction.Ignore);

        bool foundExternalHit = false;
        RaycastHit nearestHit = default;
        float nearestDistance = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (IsOwnCollider(hit.collider))
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                nearestHit = hit;
                foundExternalHit = true;
            }
        }

        if (foundExternalHit)
        {
            lastCrouchMoveBlocked = true;
            lastCrouchMoveHit = nearestHit;

            float allowedDistance = Mathf.Max(0f, nearestHit.distance - crouchMoveSkin);
            allowedDistance = Mathf.Min(allowedDistance, distance);

            lastCrouchCastEnd = center + direction * allowedDistance;
            return direction * allowedDistance;
        }

        return desiredDisplacement;
    }

    // -----------------------------------------------------------------
    // Prone target-volume validation.
    // Uses OverlapBox instead of CheckBox so the player own colliders can be ignored.
    // -----------------------------------------------------------------
    /// <summary>
    /// Checks whether the configured prone body volume is free of external blocking colliders.
    /// </summary>
    private bool CanEnterProne()
    {
        Vector3 center = GetProneBoxCenter(transform.position);
        Vector3 halfExtents = GetProneHalfExtents();

        Collider[] overlaps = Physics.OverlapBox(
            center,
            halfExtents,
            GetProneBoxRotation(),
            stanceBlockMask,
            QueryTriggerInteraction.Ignore);

        return !ContainsExternalObstacle(overlaps);
    }

    // -----------------------------------------------------------------
    // NEW: Swept prone body check. Prevents the visible prone body from
    // moving through an obstacle even though CharacterController is small.
    // -----------------------------------------------------------------
    /// <summary>
    /// Sweeps the prone body volume through the desired displacement and shortens movement before an obstacle is penetrated.
    /// </summary>
    private Vector3 GetSafeProneDisplacement(Vector3 desiredDisplacement)
    {
        desiredDisplacement.y = 0f;

        float distance = desiredDisplacement.magnitude;
        if (distance <= 0.00001f)
        {
            lastProneMoveBlocked = false;
            return desiredDisplacement;
        }

        Vector3 direction = desiredDisplacement / distance;
        Vector3 center = GetProneBoxCenter(transform.position);
        Vector3 halfExtents = GetProneHalfExtents();
        Quaternion rotation = GetProneBoxRotation();

        lastProneCastStart = center;
        lastProneCastEnd = center + desiredDisplacement;
        lastProneMoveBlocked = false;

        RaycastHit[] hits = Physics.BoxCastAll(
            center,
            halfExtents,
            direction,
            rotation,
            distance + proneMoveSkin,
            stanceBlockMask,
            QueryTriggerInteraction.Ignore);

        bool foundExternalHit = false;
        RaycastHit nearestHit = default;
        float nearestDistance = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (IsOwnCollider(hit.collider))
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                nearestHit = hit;
                foundExternalHit = true;
            }
        }

        if (foundExternalHit)
        {
            lastProneMoveBlocked = true;
            lastProneMoveHit = nearestHit;

            float allowedDistance = Mathf.Max(0f, nearestHit.distance - proneMoveSkin);
            allowedDistance = Mathf.Min(allowedDistance, distance);

            lastProneCastEnd = center + direction * allowedDistance;
            return direction * allowedDistance;
        }

        return desiredDisplacement;
    }

    /// <summary>
    /// Returns true when a physics overlap contains any collider that does not belong to this player.
    /// </summary>
    private bool ContainsExternalObstacle(Collider[] colliders)
    {
        foreach (Collider col in colliders)
        {
            if (col == null)
                continue;

            if (IsOwnCollider(col))
                continue;

            return true;
        }

        return false;
    }

    /// <summary>
    /// Returns true when the supplied collider belongs to the same root object as this player.
    /// </summary>
    private bool IsOwnCollider(Collider col)
    {
        if (col == null)
            return false;

        return col.transform.root == transform.root;
    }

    /// <summary>
    /// Returns true when a collider reference is present in an overlap result array.
    /// </summary>
    private static bool ContainsCollider(Collider[] colliders, Collider target)
    {
        if (colliders == null || target == null)
            return false;

        foreach (Collider col in colliders)
        {
            if (col == target)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Returns true when the requested horizontal movement points toward the nearest safe escape side
    /// of a collider that currently overlaps the head/camera clearance sphere.
    /// </summary>
    private static bool IsMovingAwayFromCollider(
        Collider collider,
        Vector3 sphereCenter,
        Vector3 movementDirection)
    {
        Vector3 away =
            GetSafeHorizontalAwayDirection(
                collider,
                sphereCenter);

        away.y = 0f;
        movementDirection.y = 0f;

        if (away.sqrMagnitude <= 0.000001f ||
            movementDirection.sqrMagnitude <= 0.000001f)
        {
            return false;
        }

        return Vector3.Dot(
            movementDirection.normalized,
            away.normalized) > 0.05f;
    }

    /// <summary>
    /// Returns a horizontal direction away from a collider without calling Collider.ClosestPoint.
    /// Bounds.ClosestPoint is safe for Box, Sphere, Capsule, convex and non-convex MeshColliders.
    /// This is used only as a fallback when a physics cast did not already provide a surface normal.
    /// </summary>
    private static Vector3 GetSafeHorizontalAwayDirection(
        Collider collider,
        Vector3 referencePoint)
    {
        if (collider == null)
            return Vector3.zero;

        Bounds bounds = collider.bounds;
        Vector3 closestPoint = bounds.ClosestPoint(referencePoint);
        Vector3 away = referencePoint - closestPoint;
        away.y = 0f;

        if (away.sqrMagnitude > 0.000001f)
            return away;

        // Bounds.ClosestPoint returns the input point while it is inside the AABB.
        // Choose the nearest horizontal AABB face so an already-overlapping sphere gets a
        // deterministic escape direction instead of falling back to a potentially ambiguous center vector.
        float toMinX = Mathf.Abs(referencePoint.x - bounds.min.x);
        float toMaxX = Mathf.Abs(bounds.max.x - referencePoint.x);
        float toMinZ = Mathf.Abs(referencePoint.z - bounds.min.z);
        float toMaxZ = Mathf.Abs(bounds.max.z - referencePoint.z);

        float nearest = toMinX;
        Vector3 escape = Vector3.left;

        if (toMaxX < nearest)
        {
            nearest = toMaxX;
            escape = Vector3.right;
        }

        if (toMinZ < nearest)
        {
            nearest = toMinZ;
            escape = Vector3.back;
        }

        if (toMaxZ < nearest)
        {
            escape = Vector3.forward;
        }

        return escape;
    }

    /// <summary>
    /// Calculates the world-space center of the prone clearance box for a supplied root position.
    /// </summary>
    private Vector3 GetProneBoxCenter(Vector3 rootPosition)
    {
        return GetProneBoxCenter(rootPosition, transform.rotation);
    }

    /// <summary>
    /// Calculates the prone box center for an arbitrary root rotation.
    /// This is used by the rotation-clearance solver before the rotation is actually applied.
    /// </summary>
    private Vector3 GetProneBoxCenter(Vector3 rootPosition, Quaternion rootRotation)
    {
        Vector3 up = rootRotation * Vector3.up;
        Vector3 forward = rootRotation * Vector3.forward;

        return rootPosition +
               up * proneCheckHeight +
               forward * proneCheckForwardOffset;
    }

    /// <summary>
    /// Returns the half-extents used by prone OverlapBox and BoxCast queries.
    /// </summary>
    private Vector3 GetProneHalfExtents()
    {
        return new Vector3(
            Mathf.Max(0.01f, proneCheckRadius),
            Mathf.Max(0.01f, proneCheckBoxHeight * 0.5f),
            Mathf.Max(0.01f, proneCheckLength * 0.5f));
    }

    /// <summary>
    /// Returns the rotation used by prone physics queries.
    /// </summary>
    private Quaternion GetProneBoxRotation()
    {
        return transform.rotation;
    }

    // -----------------------------------------------------------------
    // Crouch / prone rotation safety.
    // Tests the same body boxes used by stance entry and movement blocking,
    // so look rotation cannot rotate the visible body through nearby geometry.
    // -----------------------------------------------------------------

    /// <summary>
    /// Returns true when the active crouch/prone box is clear at the supplied root position and rotation.
    /// </summary>
    private bool IsCurrentStanceVolumeClear(Vector3 rootPosition, Quaternion rootRotation)
    {
        if (stance == PlayerStance.Crouching)
        {
            Collider[] overlaps = Physics.OverlapBox(
                GetCrouchBoxCenter(rootPosition, rootRotation),
                GetCrouchHalfExtents(),
                rootRotation,
                stanceBlockMask,
                QueryTriggerInteraction.Ignore);

            return !ContainsExternalObstacle(overlaps);
        }

        if (stance == PlayerStance.Prone)
        {
            Collider[] overlaps = Physics.OverlapBox(
                GetProneBoxCenter(rootPosition, rootRotation),
                GetProneHalfExtents(),
                rootRotation,
                stanceBlockMask,
                QueryTriggerInteraction.Ignore);

            return !ContainsExternalObstacle(overlaps);
        }

        return true;
    }

    /// <summary>
    /// Returns true when every enabled rotation-safety layer accepts the requested yaw.
    /// Crouch/prone body clearance and head/camera clearance are evaluated independently.
    /// </summary>
    private bool IsCombinedRotationClear(
        Vector3 rootPosition,
        Quaternion startRotation,
        Quaternion desiredRotation)
    {
        bool usesStanceRotationSafety =
            preventStanceRotationPenetration &&
            (stance == PlayerStance.Crouching ||
             stance == PlayerStance.Prone);

        if (usesStanceRotationSafety &&
            !IsCurrentStanceVolumeClear(
                rootPosition,
                desiredRotation))
        {
            return false;
        }

        if (ShouldUseHeadCameraRotationSafety() &&
            !IsHeadCameraRotationSweepClear(
                rootPosition,
                startRotation,
                desiredRotation,
                out _))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Attempts to find the smallest nearby horizontal position that allows the full requested rotation.
    /// When the head/camera sweep is blocked, backward directions are tested first so a side-on wall turn
    /// naturally pushes the player away instead of allowing the camera sphere to rotate through the wall.
    /// </summary>
    private bool TryFindRotationNudge(
        Vector3 rootPosition,
        Quaternion currentRotation,
        Quaternion desiredRotation,
        out Vector3 solvedPosition)
    {
        solvedPosition = rootPosition;

        bool usesStanceRotationSafety =
            preventStanceRotationPenetration &&
            (stance == PlayerStance.Crouching ||
             stance == PlayerStance.Prone);

        Vector3 awayDirection =
            Vector3.zero;

        if (usesStanceRotationSafety)
        {
            Collider[] blockers =
                GetCurrentStanceOverlaps(
                    rootPosition,
                    desiredRotation);

            Vector3 desiredCenter =
                GetCurrentStanceBoxCenter(
                    rootPosition,
                    desiredRotation);

            foreach (Collider blocker in blockers)
            {
                if (blocker == null ||
                    IsOwnCollider(blocker))
                {
                    continue;
                }

                // Do not use Collider.ClosestPoint here because non-convex MeshColliders
                // generate Unity warnings. Bounds-based fallback works with every collider type.
                Vector3 away =
                    GetSafeHorizontalAwayDirection(
                        blocker,
                        desiredCenter);

                if (away.sqrMagnitude > 0.000001f)
                    awayDirection += away.normalized;
            }
        }

        Vector3 headAwayDirection = Vector3.zero;

        bool headRotationBlocked =
            ShouldUseHeadCameraRotationSafety() &&
            !IsHeadCameraRotationSweepClear(
                rootPosition,
                currentRotation,
                desiredRotation,
                out headAwayDirection);

        if (headRotationBlocked &&
            headAwayDirection.sqrMagnitude > 0.000001f)
        {
            headAwayDirection.y = 0f;
            awayDirection += headAwayDirection.normalized;
        }

        Vector3 desiredForward =
            desiredRotation * Vector3.forward;

        desiredForward.y = 0f;

        if (desiredForward.sqrMagnitude > 0.000001f)
            desiredForward.Normalize();

        Vector3 currentBack =
            -(currentRotation * Vector3.forward);

        currentBack.y = 0f;

        if (currentBack.sqrMagnitude > 0.000001f)
            currentBack.Normalize();

        Vector3 desiredBack =
            -desiredForward;

        Vector3 desiredRight =
            desiredRotation * Vector3.right;

        desiredRight.y = 0f;

        if (desiredRight.sqrMagnitude > 0.000001f)
            desiredRight.Normalize();

        if (awayDirection.sqrMagnitude <= 0.000001f)
            awayDirection = currentBack;

        awayDirection.y = 0f;

        if (awayDirection.sqrMagnitude > 0.000001f)
            awayDirection.Normalize();

        float step =
            Mathf.Max(0.005f, rotationAutoNudgeStep);

        int stepCount =
            Mathf.Max(
                1,
                Mathf.CeilToInt(
                    rotationAutoNudgeMaxDistance /
                    step));

        for (int i = 1; i <= stepCount; i++)
        {
            float distance =
                Mathf.Min(
                    rotationAutoNudgeMaxDistance,
                    i * step);

            // Camera/head rotation blocks feel most natural when the player is first
            // nudged backward, matching the direction a person would instinctively create clearance.
            if (headRotationBlocked)
            {
                if (TryRotationNudgeCandidate(
                    rootPosition,
                    currentRotation,
                    desiredRotation,
                    currentBack,
                    distance,
                    out solvedPosition))
                {
                    return true;
                }

                if (TryRotationNudgeCandidate(
                    rootPosition,
                    currentRotation,
                    desiredRotation,
                    desiredBack,
                    distance,
                    out solvedPosition))
                {
                    return true;
                }
            }

            if (TryRotationNudgeCandidate(
                rootPosition,
                currentRotation,
                desiredRotation,
                awayDirection,
                distance,
                out solvedPosition))
            {
                return true;
            }

            if (awayDirection.sqrMagnitude > 0.000001f)
            {
                Vector3 leftProbe =
                    Quaternion.AngleAxis(
                        -rotationNudgeProbeAngle,
                        Vector3.up) *
                    awayDirection;

                Vector3 rightProbe =
                    Quaternion.AngleAxis(
                        rotationNudgeProbeAngle,
                        Vector3.up) *
                    awayDirection;

                if (TryRotationNudgeCandidate(
                    rootPosition,
                    currentRotation,
                    desiredRotation,
                    leftProbe,
                    distance,
                    out solvedPosition))
                {
                    return true;
                }

                if (TryRotationNudgeCandidate(
                    rootPosition,
                    currentRotation,
                    desiredRotation,
                    rightProbe,
                    distance,
                    out solvedPosition))
                {
                    return true;
                }
            }

            if (!headRotationBlocked)
            {
                if (TryRotationNudgeCandidate(
                    rootPosition,
                    currentRotation,
                    desiredRotation,
                    currentBack,
                    distance,
                    out solvedPosition))
                {
                    return true;
                }

                if (TryRotationNudgeCandidate(
                    rootPosition,
                    currentRotation,
                    desiredRotation,
                    desiredBack,
                    distance,
                    out solvedPosition))
                {
                    return true;
                }
            }

            if (TryRotationNudgeCandidate(
                rootPosition,
                currentRotation,
                desiredRotation,
                desiredRight,
                distance,
                out solvedPosition))
            {
                return true;
            }

            if (TryRotationNudgeCandidate(
                rootPosition,
                currentRotation,
                desiredRotation,
                -desiredRight,
                distance,
                out solvedPosition))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tests one auto-nudge candidate. The translation path must be safe for every active protection layer,
    /// and the final position must allow the complete requested rotation.
    /// </summary>
    private bool TryRotationNudgeCandidate(
        Vector3 rootPosition,
        Quaternion currentRotation,
        Quaternion desiredRotation,
        Vector3 direction,
        float distance,
        out Vector3 solvedPosition)
    {
        solvedPosition = rootPosition;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.000001f ||
            distance <= 0f)
        {
            return false;
        }

        direction.Normalize();

        Vector3 displacement =
            direction * distance;

        Vector3 candidatePosition =
            rootPosition + displacement;

        bool usesStanceRotationSafety =
            preventStanceRotationPenetration &&
            (stance == PlayerStance.Crouching ||
             stance == PlayerStance.Prone);

        if (usesStanceRotationSafety &&
            !IsCurrentStanceSweepClear(
                rootPosition,
                currentRotation,
                displacement))
        {
            return false;
        }

        if (ShouldUseHeadCameraRotationSafety() &&
            !IsHeadClearanceTranslationClear(
                rootPosition,
                currentRotation,
                displacement))
        {
            return false;
        }

        if (!IsCombinedRotationClear(
            candidatePosition,
            currentRotation,
            desiredRotation))
        {
            return false;
        }

        solvedPosition = candidatePosition;
        return true;
    }

    /// <summary>
    /// Sweeps the active crouch/prone body box through a short translation to make sure an automatic
    /// nudge cannot tunnel through thin geometry on its way to the candidate position.
    /// </summary>
    private bool IsCurrentStanceSweepClear(
        Vector3 rootPosition,
        Quaternion rootRotation,
        Vector3 displacement)
    {
        float distance = displacement.magnitude;
        if (distance <= 0.00001f)
            return true;

        Vector3 direction = displacement / distance;
        Vector3 center = GetCurrentStanceBoxCenter(rootPosition, rootRotation);
        Vector3 halfExtents = GetCurrentStanceHalfExtents();

        RaycastHit[] hits = Physics.BoxCastAll(
            center,
            halfExtents,
            direction,
            rootRotation,
            distance,
            stanceBlockMask,
            QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || IsOwnCollider(hit.collider))
                continue;

            // Ignore a zero-distance contact when the candidate movement is clearly moving away from that surface.
            if (hit.distance <= stanceCheckSkin &&
                Vector3.Dot(direction, hit.normal) > 0.05f)
            {
                continue;
            }

            return false;
        }

        return true;
    }

    /// <summary>
    /// Returns all colliders overlapping the active stance box at an arbitrary root position and rotation.
    /// </summary>
    private Collider[] GetCurrentStanceOverlaps(Vector3 rootPosition, Quaternion rootRotation)
    {
        return Physics.OverlapBox(
            GetCurrentStanceBoxCenter(rootPosition, rootRotation),
            GetCurrentStanceHalfExtents(),
            rootRotation,
            stanceBlockMask,
            QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// Returns the active crouch/prone body-box center at an arbitrary root transform.
    /// </summary>
    private Vector3 GetCurrentStanceBoxCenter(Vector3 rootPosition, Quaternion rootRotation)
    {
        return stance == PlayerStance.Prone
            ? GetProneBoxCenter(rootPosition, rootRotation)
            : GetCrouchBoxCenter(rootPosition, rootRotation);
    }

    /// <summary>
    /// Returns the active crouch/prone body-box half extents.
    /// </summary>
    private Vector3 GetCurrentStanceHalfExtents()
    {
        return stance == PlayerStance.Prone
            ? GetProneHalfExtents()
            : GetCrouchHalfExtents();
    }

    /// <summary>
    /// Changes the active stance and raises StanceChanged when the value actually changes.
    /// </summary>
    private void SetStance(PlayerStance newStance)
    {
        if (stance == newStance)
            return;

        stance = newStance;
        StanceChanged?.Invoke(stance);
    }

    /// <summary>
    /// Returns the maximum movement speed allowed by the current stance and sprint state.
    /// </summary>
    private float GetCurrentMaxSpeed()
    {
        if (stance == PlayerStance.Prone)
            return proneSpeed;

        if (stance == PlayerStance.Crouching)
            return crouchSpeed;

        return IsRunning ? runSpeed : walkSpeed;
    }

    /// <summary>
    /// Returns the CharacterController height required by the current stance.
    /// </summary>
    private float GetTargetHeight()
    {
        switch (stance)
        {
            case PlayerStance.Crouching:
                return crouchingHeight;

            case PlayerStance.Prone:
                return proneHeight;

            default:
                return standingHeight;
        }
    }

    /// <summary>
    /// Smoothly resizes and recenters the CharacterController toward the current stance height.
    /// </summary>
    private void UpdateControllerHeight()
    {
        float targetHeight = Mathf.Max(GetTargetHeight(), controller.radius * 2f);

        float newHeight = Mathf.MoveTowards(
            controller.height,
            targetHeight,
            stanceResizeSpeed * Time.deltaTime);

        controller.height = newHeight;
        controller.center = new Vector3(
            controller.center.x,
            newHeight * 0.5f,
            controller.center.z);
    }

    /// <summary>
    /// Immediately applies a safe CharacterController height and matching center.
    /// </summary>
    private void ApplyControllerHeightInstant(float height)
    {
        if (controller == null)
            return;

        float safeHeight = Mathf.Max(height, controller.radius * 2f);
        controller.height = safeHeight;
        controller.center = new Vector3(
            controller.center.x,
            safeHeight * 0.5f,
            controller.center.z);
    }

    // Keep the original headroom check behavior so transitions back
    // from crouch/prone to a taller stance continue to work as before.
    /// <summary>
    /// Checks overhead clearance before allowing the player to transition into a taller stance.
    /// </summary>
    private bool CanFitHeight(float targetHeight)
    {
        if (targetHeight <= controller.height)
            return true;

        float radius = controller.radius * 0.9f;

        float currentTop =
            transform.position.y +
            controller.center.y +
            controller.height * 0.5f;

        float extraHeight = targetHeight - controller.height;

        Vector3 origin = new Vector3(
            transform.position.x + controller.center.x,
            currentTop - radius,
            transform.position.z + controller.center.z);

        RaycastHit[] hits = Physics.SphereCastAll(
            origin,
            radius,
            Vector3.up,
            extraHeight,
            obstructionMask,
            QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (hit.collider.transform.root == transform.root)
                continue;

            return false;
        }

        return true;
    }

#if UNITY_EDITOR
    /// <summary>
    /// Draws ground, crouch, prone, and movement-cast debug volumes in the Scene view.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        // Ground check
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundDistance);
        }

        // Crouch CheckBox
        Vector3 crouchCenter = GetCrouchBoxCenter(transform.position);
        Vector3 crouchSize = GetCrouchHalfExtents() * 2f;
        DrawWireBox(crouchCenter, crouchSize, GetCrouchBoxRotation(), Color.yellow);

        // Prone CheckBox
        Vector3 proneCenter = GetProneBoxCenter(transform.position);
        Vector3 proneSize = GetProneHalfExtents() * 2f;
        DrawWireBox(proneCenter, proneSize, GetProneBoxRotation(), Color.cyan);

        // Crouch BoxCast debug while playing
        if (Application.isPlaying && stance == PlayerStance.Crouching)
        {
            Color castColor = lastCrouchMoveBlocked ? Color.red : Color.yellow;
            DrawWireBox(lastCrouchCastStart, crouchSize, GetCrouchBoxRotation(), castColor);
            DrawWireBox(lastCrouchCastEnd, crouchSize, GetCrouchBoxRotation(), castColor);
            Gizmos.color = castColor;
            Gizmos.DrawLine(lastCrouchCastStart, lastCrouchCastEnd);

            if (lastCrouchMoveBlocked && lastCrouchMoveHit.collider != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(lastCrouchMoveHit.point, 0.04f);
                Gizmos.DrawLine(
                    lastCrouchMoveHit.point,
                    lastCrouchMoveHit.point + lastCrouchMoveHit.normal * 0.25f);
            }
        }

        // Prone BoxCast debug while playing
        if (Application.isPlaying && stance == PlayerStance.Prone)
        {
            Color castColor = lastProneMoveBlocked ? Color.red : Color.magenta;
            DrawWireBox(lastProneCastStart, proneSize, GetProneBoxRotation(), castColor);
            DrawWireBox(lastProneCastEnd, proneSize, GetProneBoxRotation(), castColor);
            Gizmos.color = castColor;
            Gizmos.DrawLine(lastProneCastStart, lastProneCastEnd);

            if (lastProneMoveBlocked && lastProneMoveHit.collider != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(lastProneMoveHit.point, 0.04f);
                Gizmos.DrawLine(
                    lastProneMoveHit.point,
                    lastProneMoveHit.point + lastProneMoveHit.normal * 0.25f);
            }
        }

        // Head / camera clearance volume. Drawn in Edit Mode as well so it can be tuned visually.
        if (preventHeadCameraPenetration)
        {
            float effectiveRadius = GetEffectiveHeadClearanceRadius();
            Vector3 clearanceBasePosition = GetHeadClearanceBasePosition();
            Vector3 clearanceCenter = GetHeadClearanceCenter();

            // Orange marker = raw probe/camera position before the configurable offset.
            Gizmos.color = new Color(1f, 0.55f, 0f, 1f);
            Gizmos.DrawWireSphere(clearanceBasePosition, 0.025f);
            Gizmos.DrawLine(clearanceBasePosition, clearanceCenter);

            // Cyan = active physics clearance. Gray = intentionally disabled while prone.
            bool headMovementSafetyActive =
                !Application.isPlaying || ShouldUseHeadCameraMovementSafety();

            Gizmos.color = headMovementSafetyActive
                ? new Color(0.2f, 0.8f, 1f, 1f)
                : new Color(0.5f, 0.5f, 0.5f, 1f);

            Gizmos.DrawWireSphere(clearanceCenter, effectiveRadius);

            if (Application.isPlaying && headMovementSafetyActive)
            {
                Color clearanceColor = lastHeadClearanceBlocked
                    ? Color.red
                    : lastHeadClearanceRecovering
                        ? Color.green
                        : new Color(0.2f, 0.8f, 1f, 1f);

                Gizmos.color = clearanceColor;
                Gizmos.DrawWireSphere(lastHeadClearanceCastStart, effectiveRadius);
                Gizmos.DrawLine(lastHeadClearanceCastStart, lastHeadClearanceCastEnd);
                Gizmos.DrawWireSphere(lastHeadClearanceCastEnd, effectiveRadius);

                if (lastHeadClearanceBlocked && lastHeadClearanceHit.collider != null)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawWireSphere(lastHeadClearanceHit.point, 0.04f);
                    Gizmos.DrawLine(
                        lastHeadClearanceHit.point,
                        lastHeadClearanceHit.point + lastHeadClearanceHit.normal * 0.25f);
                }
            }
        }

        // Rotation-safety debug while playing.
        if (Application.isPlaying)
        {
            if (preventStanceRotationPenetration &&
                (stance == PlayerStance.Crouching ||
                 stance == PlayerStance.Prone))
            {
                Vector3 stanceSize = stance == PlayerStance.Prone
                    ? proneSize
                    : crouchSize;

                Vector3 requestedCenter =
                    GetCurrentStanceBoxCenter(
                        lastRotationOriginalPosition,
                        lastRotationRequestedRotation);

                Vector3 appliedCenter =
                    GetCurrentStanceBoxCenter(
                        lastRotationSolvedPosition,
                        lastRotationAppliedRotation);

                if (lastRotationBlocked)
                {
                    DrawWireBox(
                        requestedCenter,
                        stanceSize,
                        lastRotationRequestedRotation,
                        Color.red);
                }

                Color appliedColor = lastRotationUsedNudge
                    ? Color.green
                    : new Color(1f, 0.55f, 0f, 1f);

                DrawWireBox(
                    appliedCenter,
                    stanceSize,
                    lastRotationAppliedRotation,
                    lastRotationBlocked
                        ? appliedColor
                        : Color.white);
            }

            if (ShouldUseHeadCameraRotationSafety())
            {
                float effectiveRadius =
                    GetEffectiveHeadClearanceRadius();

                if (lastHeadRotationBlocked)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawWireSphere(
                        lastHeadRotationRequestedCenter,
                        effectiveRadius);

                    if (lastHeadRotationAwayDirection.sqrMagnitude > 0.000001f)
                    {
                        Gizmos.DrawLine(
                            lastHeadRotationRequestedCenter,
                            lastHeadRotationRequestedCenter +
                            lastHeadRotationAwayDirection.normalized *
                            0.25f);
                    }
                }

                Gizmos.color = lastRotationUsedNudge
                    ? Color.green
                    : new Color(1f, 0.55f, 0f, 1f);

                Gizmos.DrawWireSphere(
                    lastHeadRotationAppliedCenter,
                    effectiveRadius);
            }

            if (lastRotationUsedNudge)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(
                    lastRotationOriginalPosition,
                    lastRotationSolvedPosition);

                Gizmos.DrawWireSphere(
                    lastRotationSolvedPosition,
                    0.035f);
            }
        }
    }

    /// <summary>
    /// Draws a rotated wireframe box while preserving the previous Gizmos matrix and color.
    /// </summary>
    private static void DrawWireBox(
        Vector3 center,
        Vector3 size,
        Quaternion rotation,
        Color color)
    {
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Color oldColor = Gizmos.color;

        Gizmos.color = color;
        Gizmos.matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, size);

        Gizmos.matrix = oldMatrix;
        Gizmos.color = oldColor;
    }
#endif
}
