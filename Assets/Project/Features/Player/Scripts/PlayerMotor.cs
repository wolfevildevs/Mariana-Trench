using System;
using UnityEngine;

/// <summary>
/// Core player locomotion controller. Handles movement, sprinting, gravity, animation-timed jumping,
/// stance changes, CharacterController resizing, stance clearance checks, and crouch/prone penetration prevention.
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

        Vector3 motion = horizontalDisplacement;
        motion.y = verticalVelocity * Time.deltaTime;

        controller.Move(motion);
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
        float safeHeight = Mathf.Max(0.05f, crouchCheckHeight);

        // Raise the bottom of the check box by the skin value so the ground itself is not treated as an obstacle.
        float centerHeight = stanceCheckSkin + safeHeight * 0.5f;

        return rootPosition +
               transform.up * centerHeight +
               transform.forward * crouchCheckForwardOffset;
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
    /// Calculates the world-space center of the prone clearance box for a supplied root position.
    /// </summary>
    private Vector3 GetProneBoxCenter(Vector3 rootPosition)
    {
        return rootPosition +
               transform.up * proneCheckHeight +
               transform.forward * proneCheckForwardOffset;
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
