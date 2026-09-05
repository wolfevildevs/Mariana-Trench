using UnityEngine;
using UnityEngine.Events;

namespace Project.Features.InteractionSystem
{
    public class Interactable : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField] private bool isInteractable = true;
        [SerializeField] private MonoBehaviour manipulatorComponent;

        [Header("Animation After Completion")]
        [SerializeField] private MonoBehaviour animationComponent;
        [SerializeField] private bool keepPlayerLockedDuringAnimation = true;

        [Header("Events")]
        public UnityEvent OnHover;
        public UnityEvent OnHoverExit;
        public UnityEvent OnInteractionStart;
        public UnityEvent OnGrab;
        public UnityEvent OnManipulate;
        public UnityEvent OnComplete;
        public UnityEvent OnRelease;
        public UnityEvent OnCancel;
        public UnityEvent OnAnimationStart;
        public UnityEvent OnAnimationComplete;

        public bool IsInteractable => isInteractable;

        public IManipulator Manipulator =>
            manipulatorComponent != null
                ? manipulatorComponent as IManipulator
                : null;

        public IInteractionAnimation InteractionAnimation =>
            animationComponent != null
                ? animationComponent as IInteractionAnimation
                : null;

        public bool KeepPlayerLockedDuringAnimation =>
            keepPlayerLockedDuringAnimation;

        public virtual bool CanInteract()
        {
            return isActiveAndEnabled &&
                   isInteractable &&
                   Manipulator != null;
        }

        public void SetInteractable(bool value)
        {
            isInteractable = value;
        }

        public void TriggerHover() => OnHover?.Invoke();
        public void TriggerHoverExit() => OnHoverExit?.Invoke();
        public void TriggerInteractionStart() => OnInteractionStart?.Invoke();
        public void TriggerGrab() => OnGrab?.Invoke();
        public void TriggerManipulate() => OnManipulate?.Invoke();
        public void TriggerComplete() => OnComplete?.Invoke();
        public void TriggerRelease() => OnRelease?.Invoke();
        public void TriggerCancel() => OnCancel?.Invoke();
        public void TriggerAnimationStart() => OnAnimationStart?.Invoke();
        public void TriggerAnimationComplete() => OnAnimationComplete?.Invoke();
    }
}
