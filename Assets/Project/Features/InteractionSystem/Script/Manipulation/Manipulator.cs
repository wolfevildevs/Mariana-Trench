using UnityEngine;

namespace Project.Features.InteractionSystem
{
    /// <summary>
    /// Optional completion policy for manipulators.
    /// Manipulators that do not implement this interface keep the old behaviour:
    /// the Interactable remains available after completion.
    /// </summary>
    public interface IInteractionCompletionPolicy
    {
        bool AllowReinteractionAfterComplete { get; }
    }

    public abstract class Manipulator :
        MonoBehaviour,
        IManipulator,
        IInteractionCompletionPolicy
    {
        [Header("Completion")]
        [Tooltip("If enabled, this Interactable can be used again after the manipulation reaches Complete. If disabled, CompletingState disables the Interactable after completion.")]
        [SerializeField] private bool allowReinteractionAfterComplete = true;

        public bool IsComplete { get; protected set; }

        public bool AllowReinteractionAfterComplete =>
            allowReinteractionAfterComplete;

        public virtual void Begin()
        {
            IsComplete = false;
        }

        public abstract void Manipulate(
            Vector2 mousePosition,
            Vector2 mouseDelta
        );

        public abstract void ResetManipulation();

        public virtual void End()
        {
        }
    }
}
