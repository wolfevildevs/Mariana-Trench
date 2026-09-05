using UnityEngine;

namespace Project.Features.InteractionSystem
{
    public abstract class Manipulator : MonoBehaviour, IManipulator
    {
        public bool IsComplete { get; protected set; }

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
