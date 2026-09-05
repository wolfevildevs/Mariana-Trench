using UnityEngine;
using UnityEngine.InputSystem;

namespace Project.Features.InteractionSystem
{
    public class InteractionInput : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference interactAction;
        [SerializeField] private InputActionReference pointAction;
        [SerializeField] private InputActionReference deltaAction;

        public bool IsInteractPressed =>
            interactAction != null &&
            interactAction.action.IsPressed();

        public bool WasInteractPressedThisFrame =>
            interactAction != null &&
            interactAction.action.WasPressedThisFrame();

        public bool WasInteractReleasedThisFrame =>
            interactAction != null &&
            interactAction.action.WasReleasedThisFrame();

        public Vector2 MousePosition =>
            pointAction != null
                ? pointAction.action.ReadValue<Vector2>()
                : Vector2.zero;

        public Vector2 MouseDelta =>
            deltaAction != null
                ? deltaAction.action.ReadValue<Vector2>()
                : Vector2.zero;

        private void OnEnable()
        {
            interactAction?.action.Enable();
            pointAction?.action.Enable();
            deltaAction?.action.Enable();
        }

        private void OnDisable()
        {
            interactAction?.action.Disable();
            pointAction?.action.Disable();
            deltaAction?.action.Disable();
        }
    }
}
