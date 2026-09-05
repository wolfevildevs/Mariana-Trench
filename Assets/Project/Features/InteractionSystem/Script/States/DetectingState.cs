using UnityEngine;

namespace Project.Features.InteractionSystem
{
    public class DetectingState : IInteractionState
    {
        private readonly InteractionContext context;
        private readonly InteractionStateMachine stateMachine;

        public DetectingState(
            InteractionContext context,
            InteractionStateMachine stateMachine)
        {
            this.context = context;
            this.stateMachine = stateMachine;
        }

        public void Enter()
        {
            context.CurrentInteractable = null;
            context.CurrentManipulator = null;
        }

        public void Update()
        {
            DetectInteractable();

            if (context.CurrentInteractable == null)
                return;

            if (context.WasInteractPressedThisFrame)
                BeginInteraction();
        }

        public void Exit()
        {
        }

        private void DetectInteractable()
        {
            if (context.PlayerCamera == null)
                return;

            Ray ray = new Ray(
                context.PlayerCamera.transform.position,
                context.PlayerCamera.transform.forward
            );

            if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                context.InteractionDistance,
                context.InteractionLayers))
            {
                Interactable interactable =
                    hit.collider.GetComponentInParent<Interactable>();

                if (interactable != null &&
                    interactable.CanInteract())
                {
                    SetCurrentInteractable(interactable);
                    return;
                }
            }

            ClearCurrentInteractable();
        }

        private void SetCurrentInteractable(Interactable interactable)
        {
            if (context.CurrentInteractable == interactable)
                return;

            Interactable previous = context.CurrentInteractable;

            if (previous != null)
                previous.TriggerHoverExit();

            context.CurrentInteractable = interactable;
            interactable.TriggerHover();
        }

        private void ClearCurrentInteractable()
        {
            Interactable previous = context.CurrentInteractable;

            context.CurrentInteractable = null;
            context.CurrentManipulator = null;

            if (previous != null)
                previous.TriggerHoverExit();
        }

        private void BeginInteraction()
        {
            Interactable interactable = context.CurrentInteractable;

            if (interactable == null ||
                !interactable.CanInteract())
            {
                ClearCurrentInteractable();
                return;
            }

            context.CurrentManipulator =
                interactable.Manipulator;

            interactable.TriggerInteractionStart();

            if (context.CurrentInteractable == null ||
                context.CurrentManipulator == null)
            {
                stateMachine.ChangeState(
                    new CancelledState(
                        context,
                        stateMachine
                    )
                );
                return;
            }

            stateMachine.ChangeState(
                new InteractingState(
                    context,
                    stateMachine
                )
            );
        }
    }
}
