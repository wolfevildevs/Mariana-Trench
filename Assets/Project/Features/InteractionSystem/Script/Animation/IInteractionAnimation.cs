namespace Project.Features.InteractionSystem
{
    public interface IInteractionAnimation
    {
        bool IsComplete { get; }

        void Begin();

        void Cancel();
    }
}
