namespace Project.Features.InteractionSystem
{
    public class CancelledState : IInteractionState
    {
        private readonly InteractionContext context;
        private readonly InteractionStateMachine stateMachine;

        public CancelledState(
            InteractionContext context,
            InteractionStateMachine stateMachine)
        {
            this.context = context;
            this.stateMachine = stateMachine;
        }

        public void Enter()
        {
            Cleanup();
        }

        public void Update()
        {
            stateMachine.ChangeState(
                new IdleState(
                    context,
                    stateMachine
                )
            );
        }

        public void Exit()
        {
        }

        private void Cleanup()
        {
            Interactable interactable =
                context.CurrentInteractable;

            IManipulator manipulator =
                interactable != null
                    ? interactable.Manipulator
                    : null;

            if (IsAlive(manipulator))
                manipulator.ResetManipulation();

            interactable?.TriggerCancel();

            context.InteractionLock?.Unlock();

            context.CurrentManipulator = null;
            context.CurrentInteractable = null;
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
