using UnityEngine;

namespace Project.Features.InteractionSystem
{
    public interface IManipulator
    {
        bool IsComplete { get; }

        void Begin();

        void Manipulate(
            Vector2 mousePosition,
            Vector2 mouseDelta
        );

        void ResetManipulation();

        void End();
    }
}
