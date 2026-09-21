using UnityEngine;

/// <summary>
/// Collision-safe yaw rotation, stance/head combined checks, automatic clearance nudging, and partial-turn solving.
/// </summary>
public partial class PlayerMotor
{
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

}
