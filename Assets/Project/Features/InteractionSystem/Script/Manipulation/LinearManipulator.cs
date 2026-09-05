using UnityEngine;

namespace Project.Features.InteractionSystem
{
    public class LinearManipulator : Manipulator
    {
        [Header("Movement")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 localAxis = Vector3.forward;
        [SerializeField] private float minDistance = 0f;
        [SerializeField] private float maxDistance = 0.5f;
        [SerializeField] private float sensitivity = 0.01f;
        [SerializeField] private bool invertDirection;
        [SerializeField] private bool useVerticalMouseInput;

        private Vector3 initialLocalPosition;
        private float currentDistance;

        private void Awake()
        {
            if (target == null)
                target = transform;

            if (localAxis.sqrMagnitude < 0.0001f)
                localAxis = Vector3.forward;

            initialLocalPosition = target.localPosition;
        }

        public override void Begin()
        {
            base.Begin();
            ResetManipulation();
        }

        public override void Manipulate(
            Vector2 mousePosition,
            Vector2 mouseDelta)
        {
            float input = useVerticalMouseInput
                ? mouseDelta.y
                : mouseDelta.x;

            if (invertDirection)
                input = -input;

            currentDistance += input * sensitivity;

            currentDistance = Mathf.Clamp(
                currentDistance,
                minDistance,
                maxDistance
            );

            target.localPosition =
                initialLocalPosition +
                localAxis.normalized * currentDistance;

            IsComplete = Mathf.Approximately(
                currentDistance,
                maxDistance
            );
        }

        public override void ResetManipulation()
        {
            currentDistance = 0f;
            IsComplete = false;

            if (target != null)
                target.localPosition = initialLocalPosition;
        }
    }
}
