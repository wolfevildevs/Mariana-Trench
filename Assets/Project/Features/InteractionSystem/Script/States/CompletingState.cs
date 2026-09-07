namespace Project.Features.InteractionSystem
{
    public class CompletingState : IInteractionState
    {
        private readonly InteractionContext context;
        private readonly InteractionStateMachine stateMachine;

        public CompletingState(
            InteractionContext context,
            InteractionStateMachine stateMachine)
        {
            this.context = context;
            this.stateMachine = stateMachine;
        }

        public void Enter()
        {
            CompleteInteraction();
        }

        public void Update()
        {
        }

        public void Exit()
        {
        }

        private void CompleteInteraction()
        {
            Interactable interactable = context.CurrentInteractable;

            if (interactable == null)
            {
                CleanupAndReturnToIdle();
                return;
            }

            IManipulator manipulator = context.CurrentManipulator;

            // Completion policy is optional so custom IManipulator
            // implementations that do not use Manipulator keep the
            // original "can interact again" behaviour.
            if (manipulator is IInteractionCompletionPolicy completionPolicy &&
                !completionPolicy.AllowReinteractionAfterComplete)
            {
                interactable.SetInteractable(false);
            }

            IInteractionAnimation animation =
                interactable.InteractionAnimation;

            // Fire OnComplete after applying the completion policy.
            // This lets external gameplay code deliberately override the
            // interactable state from the event if needed.
            interactable.TriggerComplete();

            if (IsAlive(animation))
            {
                stateMachine.ChangeState(
                    new AnimatingState(
                        context,
                        stateMachine,
                        animation,
                        interactable.KeepPlayerLockedDuringAnimation
                    )
                );
                return;
            }

            CleanupAndReturnToIdle();
        }

        private void CleanupAndReturnToIdle()
        {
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

        private static bool IsAlive(IInteractionAnimation animation)
        {
            if (animation == null)
                return false;

            if (animation is UnityEngine.Object unityObject)
                return unityObject != null;

            return true;
        }
    }
}
