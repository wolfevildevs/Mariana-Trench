using UnityEngine;
using UnityEngine.Events;

public class Interactable : MonoBehaviour
{
    [SerializeField] private bool canInteract = true;
    [SerializeField] private UnityEvent onComplete;

    public bool CanInteract() => canInteract;

    public void Complete()
    {
        onComplete?.Invoke();
    }
}
