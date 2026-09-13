using UnityEngine;

/// <summary>
/// Smoothly widens the player camera field of view while sprinting
/// and returns it to the normal value when sprinting stops.
/// </summary>
[DisallowMultipleComponent]

[RequireComponent(typeof(PlayerMotor))]
public class PlayerSprintFOV : MonoBehaviour
{
    [Header("References")]
    [Tooltip("PlayerMotor used to determine whether the player is currently running.")]
    [SerializeField] private PlayerMotor motor;
    [Tooltip("Camera whose field of view will be animated while sprinting.")]
    [SerializeField] private Camera playerCamera;

    [Header("Field Of View")]
    [Tooltip("Field of view used while the player is not sprinting.")]
    [SerializeField] private float normalFOV = 60f;
    [Tooltip("Field of view target used while the player is sprinting.")]
    [SerializeField] private float sprintFOV = 70f;

    [Tooltip("Smoothing time for FOV transitions. Lower values produce faster transitions.")]
    [Min(0.01f)]
    [SerializeField] private float smoothTime = 0.18f;

    private float fovVelocity;

    /// <summary>
    /// Resolves PlayerMotor and Camera references when they are not assigned.
    /// </summary>
    private void Awake()
    {
        if (motor == null)
            motor = GetComponent<PlayerMotor>();

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>(true);
    }

    /// <summary>
    /// Smoothly moves the camera FOV toward the normal or sprint target based on PlayerMotor.IsRunning.
    /// </summary>
    private void LateUpdate()
    {
        if (motor == null || playerCamera == null)
            return;

        float targetFOV = motor.IsRunning
            ? sprintFOV
            : normalFOV;

        playerCamera.fieldOfView = Mathf.SmoothDamp(
            playerCamera.fieldOfView,
            targetFOV,
            ref fovVelocity,
            smoothTime);
    }
}