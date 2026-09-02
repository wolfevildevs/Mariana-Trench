using UnityEngine;

public class CircularManipulator : Manipulator
{
    [Header("Rotation")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 localRotationAxis = Vector3.forward;

    [Header("Limits")]
    [SerializeField] private float minAngle = 0f;
    [SerializeField] private float maxAngle = 360f;

    [Header("Settings")]
    [SerializeField] private float sensitivity = 1f;
    [SerializeField] private bool invertDirection = false;

    private float currentAngle;

    public override void Begin(Camera cam, Interactable targetInteractable)
    {
        base.Begin(cam, targetInteractable);

        if (target == null)
            target = transform;

        currentAngle = 0f;
    }

    public override void Manipulate(Vector2 mousePosition, Vector2 mouseDelta)
    {
        // نحول حركة الماوس إلى حركة دائرية
        float horizontal = mouseDelta.x;
        float vertical = mouseDelta.y;

        // الحركة الدائرية تعتمد على مجموع حركة الماوس
        float rotationInput = horizontal - vertical;

        if (invertDirection)
            rotationInput = -rotationInput;

        // تحويل حركة الماوس إلى درجات دوران
        float deltaAngle = rotationInput * sensitivity;

        currentAngle += deltaAngle;

        // تطبيق الحدود
        currentAngle = Mathf.Clamp(
            currentAngle,
            minAngle,
            maxAngle
        );

        // تطبيق الدوران
        target.localRotation = Quaternion.AngleAxis(
            currentAngle,
            localRotationAxis.normalized
        );

        // إكمال التفاعل
        if (Mathf.Approximately(currentAngle, maxAngle))
        {
            Complete();
        }
    }

    public override void End()
    {
        base.End();
    }
}