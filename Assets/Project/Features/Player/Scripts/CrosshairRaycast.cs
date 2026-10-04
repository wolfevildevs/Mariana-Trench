using UnityEngine;

public class CrosshairRaycast : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Main player camera used for raycasting.")]
    [SerializeField] private Camera playerCamera;

    [Tooltip("The AimTarget Transform object in Hierarchy used by Animation Rigging.")]
    [SerializeField] private Transform aimTarget;

    [Tooltip("Reference to the PlayerMotor script to check stances.")]
    [SerializeField] private PlayerMotor motor;

    [Header("Raycast Settings")]
    [Tooltip("Maximum interaction/aiming distance in world units.")]
    [SerializeField] private float aimDistance = 20f;

    [Tooltip("Layers that the aim point should snap to.")]
    [SerializeField] private LayerMask aimableMask = ~0;

    [Header("Aim Target Smoothing")]
    [SerializeField] private float targetSmoothSpeed = 25f;

    private void Awake()
    {
        ResolveReferences();
    }

    private void Update()
    {
        ResolveReferences();

        if (playerCamera == null || aimTarget == null) return;

        // عند الانبطاح: إعادة الـ AimTarget إلى نقطة افتراضية أمام الكاميرا وإيقاف التتبع لدعم أنيميشن الـ Prone
        if (motor != null && motor.Stance == PlayerStance.Prone)
        {
            ResetAimTargetForProne();
            return;
        }

        UpdateAimTargetPosition();
    }

    private void UpdateAimTargetPosition()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Vector3 targetPosition;

        if (Physics.Raycast(ray, out RaycastHit hit, aimDistance, aimableMask))
        {
            targetPosition = hit.point;
        }
        else
        {
            targetPosition = ray.origin + (ray.direction * aimDistance);
        }

        aimTarget.position = Vector3.Lerp(aimTarget.position, targetPosition, Time.deltaTime * targetSmoothSpeed);
    }

    private void ResetAimTargetForProne()
    {
        Vector3 proneDefaultPoint = playerCamera.transform.position + (playerCamera.transform.forward * 5f);
        aimTarget.position = Vector3.Lerp(aimTarget.position, proneDefaultPoint, Time.deltaTime * targetSmoothSpeed);
    }

    private void ResolveReferences()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (motor == null)
            motor = GetComponentInParent<PlayerMotor>();
    }
}