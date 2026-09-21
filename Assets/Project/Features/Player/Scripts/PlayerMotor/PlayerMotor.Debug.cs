using UnityEngine;

/// <summary>
/// Scene-view diagnostics and gizmos for PlayerMotor physics volumes and safety solvers.
/// </summary>
public partial class PlayerMotor
{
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
