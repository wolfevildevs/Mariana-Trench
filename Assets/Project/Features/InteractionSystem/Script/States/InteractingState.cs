namespace Project.Features.InteractionSystem
{
    public class InteractingState : IInteractionState
    {
        private readonly InteractionContext context;
        private readonly InteractionStateMachine stateMachine;

        public InteractingState(
            InteractionContext context,
            InteractionStateMachine stateMachine)
        {
            this.context = context;
            this.stateMachine = stateMachine;
        }

        public void Enter()
        {
            if (context.CurrentInteractable == null ||
                context.CurrentManipulator == null)
            {
                Cancel();
                return;
            }

            if (!context.CurrentInteractable.CanInteract())
            {
                Cancel();
                return;
            }

            context.InteractionLock?.Lock();
            context.CurrentInteractable.TriggerGrab();

            stateMachine.ChangeState(
                new ManipulatingState(
                    context,
                    stateMachine
                )
            );
        }

        public void Update()
        {
        }

        public void Exit()
        {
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
    }
}
