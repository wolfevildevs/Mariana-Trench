using UnityEngine;
using UnityEngine.InputSystem;

public class InteractionManager : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactDistance = 3f;

    [Header("Player Control")]
    [SerializeField] private Behaviour playerMovement;
    [SerializeField] private Behaviour playerLook;

    [Header("Input")]
    [SerializeField] private InputActionReference interactAction;
    [SerializeField] private InputActionReference mousePointAction;
    [SerializeField] private InputActionReference mouseDeltaAction;

    private Interactable current;
    private Manipulator activeManipulator;

    private bool movementWasEnabled;
    private bool lookWasEnabled;

    private void OnEnable()
    {
        interactAction?.action.Enable();
        mousePointAction?.action.Enable();
        mouseDeltaAction?.action.Enable();
    }

    private void OnDisable()
    {
        StopInteraction();

        interactAction?.action.Disable();
        mousePointAction?.action.Disable();
        mouseDeltaAction?.action.Disable();
    }

    private void Update()
    {
        // أثناء التفاعل
        if (activeManipulator != null)
        {
            Vector2 point = mousePointAction.action.ReadValue<Vector2>();
            Vector2 delta = mouseDeltaAction.action.ReadValue<Vector2>();

            activeManipulator.Manipulate(point, delta);

            if (!interactAction.action.IsPressed())
            {
                StopInteraction();
            }

            return;
        }

        Detect();

        if (current != null &&
            interactAction.action.WasPressedThisFrame())
        {
            StartInteraction(current);
        }
    }

    private void Detect()
    {
        current = null;

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
        {
            current = hit.collider.GetComponentInParent<Interactable>();
        }
    }

    private void StartInteraction(Interactable target)
    {
        if (!target.CanInteract())
            return;

        activeManipulator = target.GetComponent<Manipulator>();

        if (activeManipulator == null)
            return;

        if (playerMovement != null)
        {
            movementWasEnabled = playerMovement.enabled;
            playerMovement.enabled = false;
        }

        if (playerLook != null)
        {
            lookWasEnabled = playerLook.enabled;
            playerLook.enabled = false;
        }

        activeManipulator.Begin(playerCamera, target);
    }

    private void StopInteraction()
    {
        if (activeManipulator != null)
        {
            activeManipulator.End();
            activeManipulator = null;
        }

        if (playerMovement != null)
            playerMovement.enabled = movementWasEnabled;

        if (playerLook != null)
            playerLook.enabled = lookWasEnabled;
    }
}