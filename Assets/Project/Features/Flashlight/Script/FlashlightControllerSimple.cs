using UnityEngine;

public class FlashlightControllerSimple : MonoBehaviour
{
    [SerializeField] private Light flashlight;

    private bool isOn = false;

    private void Start()
    {
        flashlight.enabled = isOn;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F))
        {
            ToggleFlashlight();
        }
    }

    private void ToggleFlashlight()
    {
        isOn = !isOn;
        flashlight.enabled = isOn;
    }
}