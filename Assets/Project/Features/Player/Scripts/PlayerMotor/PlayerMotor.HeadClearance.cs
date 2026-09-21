using System;
using UnityEngine;

/// <summary>
/// Head/camera movement and rotation clearance checks. This protects the player root without repositioning the camera.
/// </summary>
public partial class PlayerMotor
{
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

}
