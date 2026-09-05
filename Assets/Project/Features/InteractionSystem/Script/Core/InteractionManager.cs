using UnityEngine;

namespace Project.Features.InteractionSystem
{
    [RequireComponent(typeof(InteractionInput))]
    [RequireComponent(typeof(InteractionLock))]
    public class InteractionManager : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float interactionDistance = 3f;
        [SerializeField] private LayerMask interactionLayers;

        private InteractionContext context;
        private InteractionStateMachine stateMachine;
        private InteractionInput input;

        private void Awake()
        {
            InitializeContext();
            InitializeInput();
            InitializeStateMachine();
        }

        private void Update()
        {
            UpdateContextInput();
            stateMachine?.Update();
        }

        private void InitializeContext()
        {
            context = new InteractionContext
            {
                Player = gameObject,
                PlayerCamera = Camera.main,
                InteractionLock = GetComponent<IInteractionLock>(),
                InteractionDistance = interactionDistance,
                InteractionLayers = interactionLayers
            };
        }

        private void InitializeInput()
        {
            input = GetComponent<InteractionInput>();

            if (input == null)
            {
                Debug.LogError(
                    "InteractionManager requires InteractionInput.",
                    this
                );
            }
        }

        private void InitializeStateMachine()
        {
            stateMachine = new InteractionStateMachine();

            stateMachine.Initialize(
                new IdleState(
                    context,
                    stateMachine
                )
            );
        }

        private void UpdateContextInput()
        {
            if (input == null)
                return;

            context.MousePosition = input.MousePosition;
            context.MouseDelta = input.MouseDelta;

            context.IsInteractPressed = input.IsInteractPressed;
            context.WasInteractPressedThisFrame =
                input.WasInteractPressedThisFrame;
            context.WasInteractReleasedThisFrame =
                input.WasInteractReleasedThisFrame;
        }
    }
}
