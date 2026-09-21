using UnityEngine;

/// <summary>
/// Standing/crouch/prone state transitions, body clearance, penetration blocking, and CharacterController resizing.
/// </summary>
public partial class PlayerMotor
{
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
}
