namespace Project.Features.InteractionSystem
{
    /// <summary>
    /// User-driven release cancellation path.
    ///
    /// This is intentionally separate from CancelledState:
    /// - CancellingState = the player explicitly released the interaction
    ///   button and the active manipulator supports a cancel animation.
    /// - CancelledState = invalid/external cancellation and immediate cleanup.
    /// </summary>
    public class CancellingState : IInteractionState
    {
        private readonly InteractionContext context;
        private readonly InteractionStateMachine stateMachine;
        private readonly IInteractionCancelable cancelable;

        private bool finishing;

        public CancellingState(
            InteractionContext context,
            InteractionStateMachine stateMachine,
            IInteractionCancelable cancelable)
        {
            this.context = context;
            this.stateMachine = stateMachine;
            this.cancelable = cancelable;
        }

        public void Enter()
        {
            Interactable interactable =
                context.CurrentInteractable;

            IManipulator manipulator =
                context.CurrentManipulator;

            if (interactable == null ||
                !IsAlive(manipulator) ||
                !IsAlive(cancelable))
            {
                FinishAndReturnToIdle();
                return;
            }

            // The player released E, so preserve the normal Release event.
            // Do not fire OnCancel here; OnCancel remains reserved for the
            // existing invalid/external CancelledState path.
            interactable.TriggerRelease();

            cancelable.BeginCancel();

            if (cancelable.IsCancelComplete)
                FinishAndReturnToIdle();
        }

        public void Update()
        {
            if (finishing)
                return;

            Interactable interactable =
                context.CurrentInteractable;

            IManipulator manipulator =
                context.CurrentManipulator;

            if (interactable == null ||
                !IsAlive(manipulator) ||
                !IsAlive(cancelable))
            {
                FinishAndReturnToIdle();
                return;
            }

            cancelable.UpdateCancel();

            if (cancelable.IsCancelComplete)
                FinishAndReturnToIdle();
        }

        public void Exit()
        {
        }

        private void FinishAndReturnToIdle()
        {
            if (finishing)
                return;

            finishing = true;

            IManipulator manipulator =
                context.CurrentManipulator;

            if (IsAlive(manipulator))
                manipulator.ResetManipulation();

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

        private static bool IsAlive(IManipulator manipulator)
        {
            if (manipulator == null)
                return false;

            if (manipulator is UnityEngine.Object unityObject)
                return unityObject != null;

            return true;
        }

        private static bool IsAlive(IInteractionCancelable value)
        {
            if (value == null)
                return false;

            if (value is UnityEngine.Object unityObject)
                return unityObject != null;

            return true;
        }
    }
}
