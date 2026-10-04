using UnityEngine;
using UnityEngine.UI;

public class CrosshairManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("صورة النقطة في منتصف الشاشة")]
    [SerializeField] private Image crosshairImage;

    [Header("Crosshair Settings")]
    [SerializeField] private Color defaultColor = new Color(1f, 1f, 1f, 0.7f);
    [SerializeField] private Color interactColor = new Color(1f, 0f, 0f, 0.9f);
    [SerializeField] private Vector3 defaultScale = Vector3.one;
    [SerializeField] private Vector3 interactScale = new Vector3(1.3f, 1.3f, 1.3f);

    private void Start()
    {
        SetDefaultCrosshair();
    }

    /// <summary>
    /// إرجاع النقطة للشكل واللون الافتراضي
    /// </summary>
    public void SetDefaultCrosshair()
    {
        if (crosshairImage == null) return;
        crosshairImage.color = defaultColor;
        crosshairImage.transform.localScale = defaultScale;
    }

    /// <summary>
    /// تغيير شكل النقطة عند التأشير على غرض قابل للتفاعل
    /// </summary>
    public void SetInteractCrosshair()
    {
        if (crosshairImage == null) return;
        crosshairImage.color = interactColor;
        crosshairImage.transform.localScale = interactScale;
    }

    /// <summary>
    /// إخفاء/إظهار النقطة (مثلاً أثناء المشاهد السينمائية)
    /// </summary>
    public void SetCrosshairVisibility(bool visible)
    {
        if (crosshairImage == null) return;
        crosshairImage.gameObject.SetActive(visible);
    }
}