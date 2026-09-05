using System;

namespace Project.Features.InteractionSystem
{
    public class InteractionStateMachine
    {
        public IInteractionState CurrentState { get; private set; }

        public void Initialize(IInteractionState initialState)
        {
            CurrentState = initialState;
            CurrentState.Enter();
        }

        public void ChangeState(IInteractionState newState)
        {
            if (newState == null)
                throw new ArgumentNullException(nameof(newState));

            CurrentState?.Exit();
            CurrentState = newState;
            CurrentState.Enter();
        }

        public void Update()
        {
            CurrentState?.Update();
        }
    }
}
