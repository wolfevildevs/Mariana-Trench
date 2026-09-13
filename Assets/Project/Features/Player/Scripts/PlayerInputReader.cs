using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Centralizes Unity Input System actions and exposes simple movement, look,
/// sprint, jump, crouch, and prone input values to the player systems.
/// </summary>
[DisallowMultipleComponent]

public class PlayerInputReader : MonoBehaviour
{
    [Header("Actions")]
    [Tooltip("Input action that provides 2D movement input.")]
    [SerializeField] private InputActionReference moveAction;
    [Tooltip("Input action that provides 2D camera/look input.")]
    [SerializeField] private InputActionReference lookAction;
    [Tooltip("Button action used to request a jump.")]
    [SerializeField] private InputActionReference jumpAction;
    [Tooltip("Button action held while requesting sprint.")]
    [SerializeField] private InputActionReference sprintAction;
    [Tooltip("Button action used to toggle crouch behavior.")]
    [SerializeField] private InputActionReference crouchAction;
    [Tooltip("Button action used to toggle prone behavior.")]
    [SerializeField] private InputActionReference proneAction;

    /// <summary>Current normalized movement input.</summary>
    public Vector2 Move => moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
    /// <summary>Current look input, typically supplied by the mouse or right stick.</summary>
    public Vector2 Look => lookAction != null ? lookAction.action.ReadValue<Vector2>() : Vector2.zero;
    /// <summary>True while the sprint action is held.</summary>
    public bool SprintHeld => sprintAction != null && sprintAction.action.IsPressed();
    /// <summary>True only on the frame the jump action is pressed.</summary>
    public bool JumpPressedThisFrame => jumpAction != null && jumpAction.action.WasPressedThisFrame();
    /// <summary>True only on the frame the crouch action is pressed.</summary>
    public bool CrouchPressedThisFrame => crouchAction != null && crouchAction.action.WasPressedThisFrame();
    /// <summary>True only on the frame the prone action is pressed.</summary>
    public bool PronePressedThisFrame => proneAction != null && proneAction.action.WasPressedThisFrame();

    /// <summary>
    /// Enables all configured input actions when this component becomes active.
    /// </summary>
    private void OnEnable()
    {
        SetActionsEnabled(true);
    }

    /// <summary>
    /// Disables all configured input actions when this component becomes inactive.
    /// </summary>
    private void OnDisable()
    {
        SetActionsEnabled(false);
    }

    /// <summary>
    /// Enables or disables every player input action as a group.
    /// </summary>
    private void SetActionsEnabled(bool enabled)
    {
        SetActionEnabled(moveAction, enabled);
        SetActionEnabled(lookAction, enabled);
        SetActionEnabled(jumpAction, enabled);
        SetActionEnabled(sprintAction, enabled);
        SetActionEnabled(crouchAction, enabled);
        SetActionEnabled(proneAction, enabled);
    }

    /// <summary>
    /// Safely enables or disables one InputActionReference when it exists.
    /// </summary>
    private static void SetActionEnabled(InputActionReference reference, bool enabled)
    {
        if (reference == null || reference.action == null)
            return;

        if (enabled)
            reference.action.Enable();
        else
            reference.action.Disable();
    }
}
