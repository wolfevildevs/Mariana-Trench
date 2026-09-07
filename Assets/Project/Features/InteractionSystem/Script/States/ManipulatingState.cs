namespace Project.Features.InteractionSystem
{
    public class ManipulatingState : IInteractionState
    {
        private readonly InteractionContext context;
        private readonly InteractionStateMachine stateMachine;

        private IManipulator activeManipulator;

        public ManipulatingState(
            InteractionContext context,
            InteractionStateMachine stateMachine)
        {
            this.context = context;
            this.stateMachine = stateMachine;
        }

        public void Enter()
        {
            if (context.CurrentManipulator == null)
            {
                Cancel();
                return;
            }

            activeManipulator = context.CurrentManipulator;
            activeManipulator.Begin();
        }

        public void Update()
        {
            Interactable interactable =
                context.CurrentInteractable;

            if (interactable == null ||
                !interactable.CanInteract() ||
                activeManipulator == null)
            {
                Cancel();
                return;
            }

            // Dedicated cancel animation is allowed ONLY for an explicit
            // interaction-button release frame. A generic !IsInteractPressed
            // fallback still uses the normal Release path.
            if (context.WasInteractReleasedThisFrame)
            {
                if (TryStartCancelOnRelease())
                    return;

                Release();
                return;
            }

            if (!context.IsInteractPressed)
            {
                Release();
                return;
            }

            activeManipulator.Manipulate(
                context.MousePosition,
                context.MouseDelta
            );

            bool isComplete =
                activeManipulator.IsComplete;

            interactable.TriggerManipulate();

            if (context.CurrentInteractable == null)
            {
                Cancel();
                return;
            }

            if (isComplete)
            {
                stateMachine.ChangeState(
                    new CompletingState(
                        context,
                        stateMachine
                    )
                );
            }
        }

        public void Exit()
        {
            if (IsAlive(activeManipulator))
                activeManipulator.End();

            activeManipulator = null;
        }

        private bool TryStartCancelOnRelease()
        {
            if (!(activeManipulator is IInteractionCancelable cancelable))
                return false;

            if (!cancelable.CanCancelOnRelease)
                return false;

            stateMachine.ChangeState(
                new CancellingState(
                    context,
                    stateMachine,
                    cancelable
                )
            );

            return true;
        }

        private void Release()
        {
            Interactable interactable =
                context.CurrentInteractable;

            IManipulator manipulator =
                interactable != null
                    ? interactable.Manipulator
                    : null;

            if (IsAlive(manipulator))
                manipulator.ResetManipulation();

            interactable?.TriggerRelease();

            context.InteractionLock?.Unlock();

            context.CurrentManipulator = null;
            context.CurrentInteractable = null;

            stateMachine.ChangeState(
                new IdleState(
                    context,
                    stateMachine
                )
            );
        }

        private void Cancel()
        {
            stateMachine.ChangeState(
                new CancelledState(
                    context,
                    stateMachine
                )
            );
        }

        private static bool IsAlive(IManipulator manipulator)
        {
            if (manipulator == null)
                return false;

            if (manipulator is UnityEngine.Object unityObject)
                return unityObject != null;

            return true;
        }
    }
}
