using UnityEngine;
using Game.Sanity;

public class FlashlightControllerSimple : MonoBehaviour
{
    [Header("Flashlight")]
    [SerializeField] private Light flashlight;

    [Header("Sanity Integration")]
    [SerializeField] private SanitySystem sanitySystem;

    [SerializeField] private bool isOn = false;

    private void Awake()
    {
        if (sanitySystem == null)
        {
            sanitySystem = GetComponentInParent<SanitySystem>();
        }

        if (flashlight == null)
        {
            Debug.LogError(
                "FlashlightControllerSimple: Flashlight Light reference is missing.",
                this);
        }

        if (sanitySystem == null)
        {
            Debug.LogWarning(
                "FlashlightControllerSimple: SanitySystem was not found in parents. " +
                "The flashlight will still work, but it will not affect Sanity.",
                this);
        }
    }

    private void Start()
    {
        ApplyFlashlightState();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F))
        {
            ToggleFlashlight();
        }
    }

    private void OnDisable()
    {
        if (sanitySystem != null)
        {
            sanitySystem.SetFlashlightSafeLight(false);
        }
    }

    private void ToggleFlashlight()
    {
        isOn = !isOn;
        ApplyFlashlightState();
    }

    private void ApplyFlashlightState()
    {
        if (flashlight != null)
        {
            flashlight.enabled = isOn;
        }

        if (sanitySystem != null)
        {
            sanitySystem.SetFlashlightSafeLight(isOn);
        }
    }
}