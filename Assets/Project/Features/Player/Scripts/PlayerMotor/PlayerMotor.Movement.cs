using UnityEngine;

/// <summary>
/// Movement, sprint, ground detection, gravity, and animation-timed jump logic for PlayerMotor.
/// </summary>
public partial class PlayerMotor
{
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
}
