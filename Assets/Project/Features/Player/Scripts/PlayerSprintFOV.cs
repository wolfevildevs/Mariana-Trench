using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Smoothly widens the player camera field of view while sprinting
/// and returns it to the normal value when sprinting stops.
///
/// Supports:
/// - Standard Unity Camera
/// - Cinemachine 3 Camera
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMotor))]
public class PlayerSprintFOV : MonoBehaviour
{
    // =========================================================
    // Camera Mode
    // =========================================================

    private enum CameraMode
    {
        UnityCamera,
        Cinemachine
    }

    [Header("Camera Mode")]
    [Tooltip("Select which camera system should receive the sprint FOV.")]
    [SerializeField]
    private CameraMode cameraMode = CameraMode.UnityCamera;


    // =========================================================
    // References
    // =========================================================

    [Header("References")]

    [Tooltip("PlayerMotor used to determine whether the player is currently running.")]
    [SerializeField]
    private PlayerMotor motor;

    [Tooltip("Standard Unity Camera. Used only when Camera Mode is Unity Camera.")]
    [SerializeField]
    private Camera playerCamera;

    [Tooltip("Cinemachine Camera. Used only when Camera Mode is Cinemachine.")]
    [SerializeField]
    private CinemachineCamera cinemachineCamera;


    // =========================================================
    // Field Of View
    // =========================================================

    [Header("Field Of View")]

    [Tooltip("Field of view used while the player is not sprinting.")]
    [SerializeField]
    private float normalFOV = 60f;

    [Tooltip("Field of view target used while the player is sprinting.")]
    [SerializeField]
    private float sprintFOV = 70f;

    [Tooltip("Smoothing time for FOV transitions. Lower values produce faster transitions.")]
    [Min(0.01f)]
    [SerializeField]
    private float smoothTime = 0.18f;


    // =========================================================
    // Runtime
    // =========================================================

    private float fovVelocity;


    // =========================================================
    // Unity
    // =========================================================

    private void Awake()
    {
        ResolveReferences();
        ValidateCameraReference();
    }

    private void Reset()
    {
        ResolveReferences();
    }

    private void LateUpdate()
    {
        if (motor == null)
            return;

        float targetFOV =
            motor.IsRunning
                ? sprintFOV
                : normalFOV;

        switch (cameraMode)
        {
            case CameraMode.UnityCamera:
                UpdateUnityCameraFOV(targetFOV);
                break;

            case CameraMode.Cinemachine:
                UpdateCinemachineFOV(targetFOV);
                break;
        }
    }


    // =========================================================
    // Unity Camera
    // =========================================================

    private void UpdateUnityCameraFOV(float targetFOV)
    {
        if (playerCamera == null)
            return;

        playerCamera.fieldOfView =
            Mathf.SmoothDamp(
                playerCamera.fieldOfView,
                targetFOV,
                ref fovVelocity,
                smoothTime
            );
    }


    // =========================================================
    // Cinemachine
    // =========================================================

    private void UpdateCinemachineFOV(float targetFOV)
    {
        if (cinemachineCamera == null)
            return;

        LensSettings lens =
            cinemachineCamera.Lens;

        lens.FieldOfView =
            Mathf.SmoothDamp(
                lens.FieldOfView,
                targetFOV,
                ref fovVelocity,
                smoothTime
            );

        cinemachineCamera.Lens =
            lens;
    }


    // =========================================================
    // References
    // =========================================================

    private void ResolveReferences()
    {
        if (motor == null)
        {
            motor =
                GetComponent<PlayerMotor>();
        }

        // Keeping the original automatic behaviour
        // for the standard Unity Camera.
        if (playerCamera == null)
        {
            playerCamera =
                GetComponentInChildren<Camera>(true);
        }
    }


    // =========================================================
    // Validation
    // =========================================================

    private void ValidateCameraReference()
    {
        switch (cameraMode)
        {
            case CameraMode.UnityCamera:

                if (playerCamera == null)
                {
                    Debug.LogWarning(
                        $"{nameof(PlayerSprintFOV)}: " +
                        "Camera Mode is Unity Camera, but no Camera was assigned.",
                        this
                    );
                }

                break;


            case CameraMode.Cinemachine:

                if (cinemachineCamera == null)
                {
                    Debug.LogWarning(
                        $"{nameof(PlayerSprintFOV)}: " +
                        "Camera Mode is Cinemachine, but no Cinemachine Camera was assigned.",
                        this
                    );
                }

                break;
        }
    }
}