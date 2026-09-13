using UnityEngine;

/// <summary>
/// Makes CameraRoot follow a target point and applies stance-specific camera bob settings.
/// Also draws Scene-view gizmos that visualize the follow point and current bob range.
/// </summary>
[DisallowMultipleComponent]

[RequireComponent(typeof(PlayerMotor))]
public class PlayerCameraStance : MonoBehaviour
{
    // =========================================================
    // Bob Settings
    // =========================================================

    /// <summary>
    /// Groups all camera-bob values used by a single player stance.
    /// </summary>
    [System.Serializable]
    private class CameraBobSettings
    {
        [Tooltip("Vertical distance the camera moves up and down during camera bob.")]
        [Min(0f)]
        public float amplitude = 0.04f;

        [Tooltip("Base frequency of the camera bob cycle.")]
        [Min(0f)]
        public float frequency = 7f;

        [Tooltip("How quickly the camera bob blends in and returns to its neutral position.")]
        [Min(0f)]
        public float smoothSpeed = 12f;

        [Tooltip("Minimum planar movement speed required before camera bob starts.")]
        [Min(0f)]
        public float minimumMoveSpeed = 0.1f;
    }


    // =========================================================
    // References
    // =========================================================

    [Header("References")]
    [Tooltip("PlayerMotor used to read stance, grounded state, and movement speed.")]
    [SerializeField] private PlayerMotor motor;

    [Tooltip("Transform used as the camera pivot and responsible for camera pitch.")]
    [SerializeField] private Transform cameraRoot;

    [Tooltip("World-space target followed by the camera. Usually placed under the character head bone.")]
    [SerializeField] private Transform followTarget;


    // =========================================================
    // Follow
    // =========================================================

    [Header("Follow")]

    [Tooltip("Additional local-space position offset applied relative to PlayerRoot.")]
    [SerializeField] private Vector3 followOffset = Vector3.zero;

    [Tooltip("How quickly CameraRoot follows the target position.")]
    [Min(0f)]
    [SerializeField] private float followSpeed = 25f;


    // =========================================================
    // Standing Camera Bob
    // =========================================================

    [Header("Standing Camera Bob")]

    [Tooltip("Camera bob settings used while the player is standing or running.")]
    [SerializeField]
    private CameraBobSettings standingBob = new CameraBobSettings
    {
        amplitude = 0.04f,
        frequency = 7f,
        smoothSpeed = 12f,
        minimumMoveSpeed = 0.1f
    };


    // =========================================================
    // Crouch Camera Bob
    // =========================================================

    [Header("Crouch Camera Bob")]

    [Tooltip("Camera bob settings used while the player is crouching.")]
    [SerializeField]
    private CameraBobSettings crouchBob = new CameraBobSettings
    {
        amplitude = 0.025f,
        frequency = 5f,
        smoothSpeed = 10f,
        minimumMoveSpeed = 0.05f
    };


    // =========================================================
    // Prone Camera Bob
    // =========================================================

    [Header("Prone Camera Bob")]

    [Tooltip("Camera bob settings used while the player is prone.")]
    [SerializeField]
    private CameraBobSettings proneBob = new CameraBobSettings
    {
        amplitude = 0.012f,
        frequency = 3f,
        smoothSpeed = 8f,
        minimumMoveSpeed = 0.03f
    };


    // =========================================================
    // Gizmos
    // =========================================================

    [Header("Gizmos")]

    [Tooltip("Draw camera follow and bob debug gizmos while this object is selected.")]
    [SerializeField]
    private bool drawCameraGizmos = true;

    [Min(0.005f)]
    [Tooltip("Radius of the small wire spheres used by camera debug gizmos.")]
    [SerializeField]
    private float gizmoSphereRadius = 0.025f;


    // =========================================================
    // Runtime
    // =========================================================

    private float bobTimer;
    private float currentBob;


    // =========================================================
    // Unity
    // =========================================================

    /// <summary>
    /// Resolves required component references at runtime.
    /// </summary>
    private void Awake()
    {
        ResolveReferences();
    }

    /// <summary>
    /// Resolves references when the component is added or reset in the Inspector.
    /// </summary>
    private void Reset()
    {
        ResolveReferences();
    }

    /// <summary>
    /// Updates stance-specific camera bob and smoothly follows the configured target after player movement has updated.
    /// </summary>
    private void LateUpdate()
    {
        if (motor == null ||
            cameraRoot == null ||
            followTarget == null)
        {
            return;
        }

        CameraBobSettings bobSettings =
            GetCurrentBobSettings();


        // =====================================================
        // Follow Position
        // =====================================================

        Vector3 basePosition =
            followTarget.position +
            transform.TransformVector(followOffset);


        // =====================================================
        // Should Bob?
        // =====================================================

        bool shouldBob =
            motor.IsGrounded &&
            motor.PlanarSpeed >
            bobSettings.minimumMoveSpeed;


        // =====================================================
        // Calculate Bob
        // =====================================================

        float targetBob = 0f;

        if (shouldBob)
        {
            float referenceSpeed =
                GetReferenceSpeed();

            float movementMultiplier =
                Mathf.Clamp(
                    motor.PlanarSpeed /
                    Mathf.Max(0.01f, referenceSpeed),
                    0.35f,
                    2f
                );

            bobTimer +=
                Time.deltaTime *
                bobSettings.frequency *
                movementMultiplier *
                Mathf.PI *
                2f;

            targetBob =
                Mathf.Sin(bobTimer) *
                bobSettings.amplitude;
        }
        else
        {
            bobTimer = 0f;
        }


        // =====================================================
        // Smooth Bob
        // =====================================================

        float bobLerp =
            1f -
            Mathf.Exp(
                -bobSettings.smoothSpeed *
                Time.deltaTime
            );

        currentBob =
            Mathf.Lerp(
                currentBob,
                targetBob,
                bobLerp
            );


        // =====================================================
        // Desired Position
        // =====================================================

        Vector3 desiredPosition =
            basePosition +
            transform.up *
            currentBob;


        // =====================================================
        // Follow Smoothing
        // =====================================================

        if (followSpeed <= 0f)
        {
            cameraRoot.position =
                desiredPosition;
        }
        else
        {
            float followLerp =
                1f -
                Mathf.Exp(
                    -followSpeed *
                    Time.deltaTime
                );

            cameraRoot.position =
                Vector3.Lerp(
                    cameraRoot.position,
                    desiredPosition,
                    followLerp
                );
        }
    }


    // =========================================================
    // Current Bob Settings
    // =========================================================

    /// <summary>
    /// Selects the camera-bob settings that match the player current stance.
    /// </summary>
    private CameraBobSettings GetCurrentBobSettings()
    {
        if (motor == null)
            return standingBob;

        switch (motor.Stance)
        {
            case PlayerStance.Crouching:
                return crouchBob;

            case PlayerStance.Prone:
                return proneBob;

            default:
                return standingBob;
        }
    }


    // =========================================================
    // Reference Speed
    // =========================================================

    /// <summary>
    /// Returns the stance-appropriate movement speed used to scale bob frequency with actual player speed.
    /// </summary>
    private float GetReferenceSpeed()
    {
        if (motor == null)
            return 1f;

        switch (motor.Stance)
        {
            case PlayerStance.Crouching:
                return motor.CrouchSpeed;

            case PlayerStance.Prone:
                return motor.ProneSpeed;

            default:
                return motor.IsRunning
                    ? motor.RunSpeed
                    : motor.WalkSpeed;
        }
    }


    // =========================================================
    // References
    // =========================================================

    /// <summary>
    /// Finds PlayerMotor automatically when it has not been assigned.
    /// </summary>
    private void ResolveReferences()
    {
        if (motor == null)
        {
            motor =
                GetComponent<PlayerMotor>();
        }
    }


#if UNITY_EDITOR

    // =========================================================
    // Gizmos
    // =========================================================

    /// <summary>
    /// Draws the follow point, bob range, and current CameraRoot position in the Scene view.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (!drawCameraGizmos ||
            followTarget == null)
        {
            return;
        }

        Vector3 basePosition =
            followTarget.position +
            transform.TransformVector(
                followOffset
            );


        // Display the bob amplitude that belongs to the currently active stance.
        float amplitude =
            standingBob != null
                ? standingBob.amplitude
                : 0.04f;

        if (Application.isPlaying &&
            motor != null)
        {
            CameraBobSettings settings =
                GetCurrentBobSettings();

            if (settings != null)
            {
                amplitude =
                    settings.amplitude;
            }
        }


        Vector3 up =
            transform.up *
            amplitude;

        Vector3 highestPoint =
            basePosition +
            up;

        Vector3 lowestPoint =
            basePosition -
            up;


        // -----------------------------------------------------
        // Base Position
        // -----------------------------------------------------

        Gizmos.color =
            Color.yellow;

        Gizmos.DrawWireSphere(
            basePosition,
            gizmoSphereRadius
        );


        // -----------------------------------------------------
        // Bob Range
        // -----------------------------------------------------

        Gizmos.color =
            Color.cyan;

        Gizmos.DrawLine(
            lowestPoint,
            highestPoint
        );

        Gizmos.DrawWireSphere(
            highestPoint,
            gizmoSphereRadius *
            0.7f
        );

        Gizmos.DrawWireSphere(
            lowestPoint,
            gizmoSphereRadius *
            0.7f
        );


        // -----------------------------------------------------
        // Camera Root
        // -----------------------------------------------------

        if (cameraRoot != null)
        {
            Gizmos.color =
                Color.green;

            Gizmos.DrawWireSphere(
                cameraRoot.position,
                gizmoSphereRadius *
                0.8f
            );

            Gizmos.DrawLine(
                basePosition,
                cameraRoot.position
            );
        }
    }

#endif
}