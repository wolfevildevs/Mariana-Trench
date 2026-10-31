using UnityEngine;

[RequireComponent(typeof(Collider))]
[DisallowMultipleComponent]
public sealed class HideArea : MonoBehaviour
{
    private Collider areaCollider;

    private void Awake()
    {
        areaCollider = GetComponent<Collider>();
        if (areaCollider != null)
            areaCollider.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerVisibility visibility = other.GetComponentInParent<PlayerVisibility>();
        if (visibility != null)
            visibility.EnterHideArea(this);
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerVisibility visibility = other.GetComponentInParent<PlayerVisibility>();
        if (visibility != null)
            visibility.ExitHideArea(this);
    }
}
