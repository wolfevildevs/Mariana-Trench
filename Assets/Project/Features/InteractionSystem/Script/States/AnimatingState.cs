namespace Project.Features.InteractionSystem
{
    public class AnimatingState : IInteractionState
    {
        private readonly InteractionContext context;
        private readonly InteractionStateMachine stateMachine;
        private readonly IInteractionAnimation animation;
        private readonly bool keepPlayerLocked;

        private bool finished;

        public AnimatingState(
            InteractionContext context,
            InteractionStateMachine stateMachine,
            IInteractionAnimation animation,
            bool keepPlayerLocked)
        {
            this.context = context;
            this.stateMachine = stateMachine;
            this.animation = animation;
            this.keepPlayerLocked = keepPlayerLocked;
        }

        public void Enter()
        {
            if (!IsAlive(animation))
            {
                Finish();
                return;
            }

            context.CurrentInteractable?.TriggerAnimationStart();
            animation.Begin();

            if (!keepPlayerLocked)
                context.InteractionLock?.Unlock();

            if (animation.IsComplete)
                Finish();
        }

        public void Update()
        {
            if (!IsAlive(animation))
            {
                Finish();
                return;
            }

            if (animation.IsComplete)
                Finish();
        }

        public void Exit()
        {
            if (!finished && IsAlive(animation))
                animation.Cancel();
        }

        private void Finish()
        {
            if (finished)
                return;

            finished = true;

            context.CurrentInteractable?.TriggerAnimationComplete();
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
