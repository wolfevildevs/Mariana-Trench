using UnityEngine;

public class FlashlightController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light flashlightLight;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip toggleSound;
    [SerializeField] private PlayerAnimationController animController;
    [SerializeField] private PlayerMotor motor;

    [Header("Flashlight Settings")]
    [SerializeField] private bool isOn = false;
    [SerializeField] private float maxBattery = 100f;
    [SerializeField] private float batteryDrainRate = 1.5f;
    [SerializeField] private KeyCode toggleKey = KeyCode.F;

    [Header("Flicker Settings (Horror Effect)")]
    [SerializeField] private bool enableFlicker = true;
    [Range(0f, 1f)] [SerializeField] private float flickerChance = 0.05f;
    [SerializeField] private float minIntensity = 0.2f;
    [SerializeField] private float maxIntensity = 1.5f;

    private float currentBattery;

    public bool IsOn => isOn;
    public float CurrentBattery => currentBattery;

    private void Start()
    {
        currentBattery = maxBattery;
        
        if (flashlightLight != null)
            flashlightLight.enabled = isOn;

        ResolveReferences();

        if (animController != null)
            animController.SetUpperBodyFlashlightState(isOn);
    }

    private void Update()
    {
        ResolveReferences();

        bool isProne = motor != null && motor.Stance == PlayerStance.Prone;

        // إغلاق الكشاف فوراً إذا انبطح اللاعب وكان الكشاف يعمل
        if (isProne && isOn)
        {
            SetFlashlightState(false);
        }

        // زر تشغيل/إيقاف الكشاف (يُمنع عند الانبطاح)
        if (Input.GetKeyDown(toggleKey) && !isProne)
        {
            ToggleFlashlight();
        }

        // استهلاك البطارية وتأثير الرعب
        if (isOn)
        {
            DrainBattery();
            HandleFlicker();
        }
    }

    public void ToggleFlashlight()
    {
        if (currentBattery <= 0f && !isOn) return;
        
        // منع التشغيل أثناء الانبطاح
        if (motor != null && motor.Stance == PlayerStance.Prone) return;

        SetFlashlightState(!isOn);
    }

    private void SetFlashlightState(bool state)
    {
        isOn = state;

        if (flashlightLight != null)
            flashlightLight.enabled = isOn;

        if (audioSource != null && toggleSound != null)
            audioSource.PlayOneShot(toggleSound);

        if (animController != null)
        {
            animController.SetUpperBodyFlashlightState(isOn);
        }
    }

    private void DrainBattery()
    {
        if (currentBattery > 0f)
        {
            currentBattery -= batteryDrainRate * Time.deltaTime;
            if (currentBattery <= 0f)
            {
                currentBattery = 0f;
                SetFlashlightState(false);
            }
        }
    }

    private void HandleFlicker()
    {
        if (!enableFlicker || flashlightLight == null) return;

        if (currentBattery < (maxBattery * 0.25f) || Random.value < flickerChance)
        {
            flashlightLight.intensity = Random.Range(minIntensity, maxIntensity);
        }
        else
        {
            flashlightLight.intensity = maxIntensity;
        }
    }

    public void Recharge(float amount)
    {
        currentBattery = Mathf.Clamp(currentBattery + amount, 0f, maxBattery);
    }

    private void ResolveReferences()
    {
        if (animController == null)
            animController = GetComponentInParent<PlayerAnimationController>();

        if (motor == null)
            motor = GetComponentInParent<PlayerMotor>();
    }
}