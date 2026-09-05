namespace Project.Features.InteractionSystem
{
    public interface IInteractionState
    {
        void Enter();
        void Update();
        void Exit();
    }
}
