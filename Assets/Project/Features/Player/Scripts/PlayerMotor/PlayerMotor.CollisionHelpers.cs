using UnityEngine;

/// <summary>
/// Shared collision helper methods used by PlayerMotor clearance and rotation systems.
/// </summary>
public partial class PlayerMotor
{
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

}
