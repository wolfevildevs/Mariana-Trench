using UnityEngine;

public class FlashlightController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform flashlightSocket;
    [SerializeField] private Transform playerCamera;
    [SerializeField] private Transform flashlightLight;

    [Header("Aim")]
    [SerializeField] private float maxAimDistance = 100f;
    [SerializeField] private LayerMask aimMask = ~0;

    [Header("Smoothing")]
    [SerializeField] private float positionSmooth = 20f;
    [SerializeField] private float rotationSmooth = 15f;

    private void LateUpdate()
    {
        if (flashlightSocket == null ||
            playerCamera == null ||
            flashlightLight == null)
            return;

        Vector3 targetPoint;

        Ray ray = new Ray(playerCamera.position, playerCamera.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, maxAimDistance, aimMask))
        {
            targetPoint = hit.point;
        }
        else
        {
            targetPoint =
                playerCamera.position +
                playerCamera.forward * maxAimDistance;
        }

        // Position follows the flashlight in the player's hand
        flashlightLight.position = Vector3.Lerp(
            flashlightLight.position,
            flashlightSocket.position,
            positionSmooth * Time.deltaTime
        );

        // Light aims toward where the player is looking
        Vector3 direction =
            (targetPoint - flashlightLight.position).normalized;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        flashlightLight.rotation = Quaternion.Slerp(
            flashlightLight.rotation,
            targetRotation,
            rotationSmooth * Time.deltaTime
        );
    }
}