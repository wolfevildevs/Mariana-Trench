using UnityEngine;

namespace Project.Features.InteractionSystem
{
    public class InteractionContext
    {
        public GameObject Player { get; set; }
        public Camera PlayerCamera { get; set; }

        public IInteractionLock InteractionLock { get; set; }

        public float InteractionDistance { get; set; }
        public LayerMask InteractionLayers { get; set; }

        public Interactable CurrentInteractable { get; set; }
        public IManipulator CurrentManipulator { get; set; }

        public Vector2 MousePosition { get; set; }
        public Vector2 MouseDelta { get; set; }

        public bool IsInteractPressed { get; set; }
        public bool WasInteractPressedThisFrame { get; set; }
        public bool WasInteractReleasedThisFrame { get; set; }
    }
}
