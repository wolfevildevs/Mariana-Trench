using UnityEngine;

namespace Project.Features.InteractionSystem
{
    public class CircularManipulator : Manipulator
    {
        [Header("Rotation")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 localRotationAxis = Vector3.forward;
        [SerializeField] private float minAngle = 0f;
        [SerializeField] private float maxAngle = 360f;
        [SerializeField] private float sensitivity = 1f;
        [SerializeField] private bool invertDirection;
        [SerializeField] private bool useVerticalMouseInput;

        private Quaternion initialLocalRotation;
        private float currentAngle;

        private void Awake()
        {
            if (target == null)
                target = transform;

            if (localRotationAxis.sqrMagnitude < 0.0001f)
                localRotationAxis = Vector3.forward;

            initialLocalRotation = target.localRotation;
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

            currentAngle += input * sensitivity;

            currentAngle = Mathf.Clamp(
                currentAngle,
                minAngle,
                maxAngle
            );

            target.localRotation =
                initialLocalRotation *
                Quaternion.AngleAxis(
                    currentAngle,
                    localRotationAxis.normalized
                );

            IsComplete = Mathf.Approximately(
                currentAngle,
                maxAngle
            );
        }

        public override void ResetManipulation()
        {
            currentAngle = 0f;
            IsComplete = false;

            if (target != null)
                target.localRotation = initialLocalRotation;
        }
    }
}
