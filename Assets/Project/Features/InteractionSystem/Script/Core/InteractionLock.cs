using UnityEngine;

namespace Project.Features.InteractionSystem
{
    public class InteractionLock : MonoBehaviour, IInteractionLock
    {
        [SerializeField] private MonoBehaviour playerMovement;
        [SerializeField] private MonoBehaviour cameraLook;

        private bool isLocked;
        private bool movementWasEnabled;
        private bool cameraLookWasEnabled;

        public void Lock()
        {
            if (isLocked)
                return;

            movementWasEnabled =
                playerMovement != null &&
                playerMovement.enabled;

            cameraLookWasEnabled =
                cameraLook != null &&
                cameraLook.enabled;

            SetEnabled(false);
            isLocked = true;
        }

        public void Unlock()
        {
            if (!isLocked)
                return;

            if (playerMovement != null)
                playerMovement.enabled = movementWasEnabled;

            if (cameraLook != null)
                cameraLook.enabled = cameraLookWasEnabled;

            isLocked = false;
        }

        private void SetEnabled(bool value)
        {
            if (playerMovement != null)
                playerMovement.enabled = value;

            if (cameraLook != null)
                cameraLook.enabled = value;
        }
    }
}
