namespace Project.Features.InteractionSystem
{
    /// <summary>
    /// Optional capability for manipulators that can play a dedicated
    /// cancellation sequence when the player explicitly releases the
    /// interaction button before manipulation completes.
    /// </summary>
    public interface IInteractionCancelable
    {
        bool CanCancelOnRelease { get; }
        bool IsCancelComplete { get; }

        void BeginCancel();
        void UpdateCancel();
    }
}
