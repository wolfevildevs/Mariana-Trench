namespace Project.Features.InteractionSystem
{
    public class IdleState : IInteractionState
    {
        private readonly InteractionContext context;
        private readonly InteractionStateMachine stateMachine;

        public IdleState(
            InteractionContext context,
            InteractionStateMachine stateMachine)
        {
            this.context = context;
            this.stateMachine = stateMachine;
        }

        public void Enter()
        {
        }

        public void Update()
        {
            stateMachine.ChangeState(
                new DetectingState(
                    context,
                    stateMachine
                )
            );
        }

        public void Exit()
        {
        }
    }
}
