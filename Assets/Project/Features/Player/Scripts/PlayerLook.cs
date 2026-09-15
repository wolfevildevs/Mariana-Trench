using UnityEngine;

/// <summary>
/// Handles player yaw and camera pitch using stance-specific look sensitivity and pitch limits.
/// Yaw requests are routed through PlayerMotor so crouch/prone turns can be collision-safe,
/// while pitch continues to rotate CameraRoot directly.
/// </summary>
[DisallowMultipleComponent]

[RequireComponent(typeof(PlayerInputReader))]
[RequireComponent(typeof(PlayerMotor))]
public class PlayerLook : MonoBehaviour
{
    // =========================================================
    // Look Settings
    // =========================================================

    /// <summary>
    /// Stores look sensitivity and pitch limits for one player stance.
    /// </summary>
    [System.Serializable]
    private class LookSettings
    {
        [Tooltip("Mouse/look sensitivity used while this stance is active.")]
        [Min(0f)]
        public float sensitivity = 0.1f;

        [Tooltip("Minimum allowed pitch angle for this stance.")]
        public float minPitch = -90f;

        [Tooltip("Maximum allowed pitch angle for this stance.")]
        public float maxPitch = 90f;
    }


    // =========================================================
    // References
    // =========================================================

    [Header("References")]

    [Tooltip("Input reader that provides the current look vector.")]
    [SerializeField]
    private PlayerInputReader input;

    [Tooltip("PlayerMotor used to select the active stance-specific look settings.")]
    [SerializeField]
    private PlayerMotor motor;

    [Tooltip("Transform that receives camera pitch rotation, usually CameraRoot.")]
    [SerializeField]
    private Transform cameraRoot;


    // =========================================================
    // Standing
    // =========================================================

    [Header("Standing Look Settings")]

    [Tooltip("Look sensitivity and pitch limits used while standing.")]
    [SerializeField]
    private LookSettings standingLook = new LookSettings
    {
        sensitivity = 0.1f,
        minPitch = -90f,
        maxPitch = 90f
    };


    // =========================================================
    // Crouch
    // =========================================================

    [Header("Crouch Look Settings")]

    [Tooltip("Look sensitivity and pitch limits used while crouching.")]
    [SerializeField]
    private LookSettings crouchLook = new LookSettings
    {
        sensitivity = 0.09f,
        minPitch = -80f,
        maxPitch = 80f
    };


    // =========================================================
    // Prone
    // =========================================================

    [Header("Prone Look Settings")]

    [Tooltip("Look sensitivity and pitch limits used while prone.")]
    [SerializeField]
    private LookSettings proneLook = new LookSettings
    {
        sensitivity = 0.07f,
        minPitch = -55f,
        maxPitch = 55f
    };


    // =========================================================
    // Runtime
    // =========================================================

    private float pitch;


    // =========================================================
    // Unity
    // =========================================================

    /// <summary>
    /// Resolves input and motor references when the component initializes.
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
    /// Locks and hides the cursor while player look is active.
    /// </summary>
    private void OnEnable()
    {
        Cursor.lockState =
            CursorLockMode.Locked;

        Cursor.visible =
            false;
    }

    /// <summary>
    /// Unlocks and shows the cursor when player look is disabled.
    /// </summary>
    private void OnDisable()
    {
        Cursor.lockState =
            CursorLockMode.None;

        Cursor.visible =
            true;
    }

    /// <summary>
    /// Reads look input, applies the active stance sensitivity, sends yaw through PlayerMotor's
    /// collision-safe rotation solver, and clamps CameraRoot pitch to the active stance limits.
    /// </summary>
    private void Update()
    {
        if (input == null ||
            cameraRoot == null)
        {
            return;
        }

        LookSettings settings =
            GetCurrentLookSettings();

        Vector2 lookInput =
            input.Look;


        // =====================================================
        // Sensitivity
        // =====================================================

        float mouseX =
            lookInput.x *
            settings.sensitivity;

        float mouseY =
            lookInput.y *
            settings.sensitivity;


        // =====================================================
        // Yaw - PlayerRoot
        // =====================================================

        if (motor != null)
        {
            motor.ApplySafeYawRotation(mouseX);
        }
        else
        {
            // Fallback keeps the original behavior if PlayerMotor is temporarily unavailable.
            transform.Rotate(
                Vector3.up *
                mouseX
            );
        }


        // =====================================================
        // Pitch - CameraRoot
        // =====================================================

        pitch -=
            mouseY;

        pitch =
            Mathf.Clamp(
                pitch,
                settings.minPitch,
                settings.maxPitch
            );

        cameraRoot.localRotation =
            Quaternion.Euler(
                pitch,
                0f,
                0f
            );
    }


    // =========================================================
    // Current Settings
    // =========================================================

    /// <summary>
    /// Returns the look settings assigned to the player current stance.
    /// </summary>
    private LookSettings GetCurrentLookSettings()
    {
        if (motor == null)
            return standingLook;

        switch (motor.Stance)
        {
            case PlayerStance.Crouching:
                return crouchLook;

            case PlayerStance.Prone:
                return proneLook;

            default:
                return standingLook;
        }
    }


    // =========================================================
    // References
    // =========================================================

    /// <summary>
    /// Finds PlayerInputReader and PlayerMotor when they are not assigned manually.
    /// </summary>
    private void ResolveReferences()
    {
        if (input == null)
        {
            input =
                GetComponent<PlayerInputReader>();
        }

        if (motor == null)
        {
            motor =
                GetComponent<PlayerMotor>();
        }
    }
}