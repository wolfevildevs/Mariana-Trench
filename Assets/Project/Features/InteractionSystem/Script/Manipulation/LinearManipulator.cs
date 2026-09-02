using UnityEngine;
using UnityEngine.InputSystem;

public class LinearManipulator : Manipulator
{
    [Header("Movement")]
    [SerializeField] private Transform target;
    [SerializeField] private Transform reference;

    [SerializeField] private Vector3 localAxis = Vector3.forward;

    [Header("Limits")]
    [SerializeField] private float minDistance = 0f;
    [SerializeField] private float maxDistance = 0.6f;

    private Vector3 startLocalPosition;

    private Plane interactionPlane;
    private Vector3 startMouseWorldPosition;
    private float startDistance;

    public override void Begin(Camera cam, Interactable targetInteractable)
    {
        base.Begin(cam, targetInteractable);

        if (target == null)
            target = transform;

        if (reference == null)
            reference = transform.parent;

        startLocalPosition = target.localPosition;

        Vector3 worldAxis = reference.TransformDirection(localAxis.normalized);

        // Plane perpendicular to the movement axis
        interactionPlane = new Plane(worldAxis, target.position);

        // Get initial mouse position
        Ray ray = interactionCamera.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        if (interactionPlane.Raycast(ray, out float enter))
        {
            startMouseWorldPosition = ray.GetPoint(enter);
        }

        startDistance = 0f;
    }

    public override void Manipulate(Vector2 mousePosition, Vector2 mouseDelta)
    {
        Ray ray = interactionCamera.ScreenPointToRay(mousePosition);

        if (!interactionPlane.Raycast(ray, out float enter))
            return;

        Vector3 currentMouseWorldPosition = ray.GetPoint(enter);

        Vector3 worldAxis =
            reference.TransformDirection(localAxis.normalized);

        // Mouse movement along the object's movement axis
        float mouseMovement = Vector3.Dot(
            currentMouseWorldPosition - startMouseWorldPosition,
            worldAxis
        );

        float distance = Mathf.Clamp(
            startDistance + mouseMovement,
            minDistance,
            maxDistance
        );

        target.localPosition =
            startLocalPosition + localAxis.normalized * distance;

        if (Mathf.Approximately(distance, maxDistance))
        {
            Complete();
        }
    }

    public override void End()
    {
        base.End();
    }
}