using UnityEngine;

public abstract class Manipulator : MonoBehaviour
{
    protected Camera interactionCamera;
    protected Interactable interactable;

    public virtual void Begin(Camera cam, Interactable target)
    {
        interactionCamera = cam;
        interactable = target;
    }

    public abstract void Manipulate(Vector2 mousePosition, Vector2 mouseDelta);

    public virtual void End()
    {
        interactionCamera = null;
        interactable = null;
    }

    protected void Complete()
    {
        interactable?.Complete();
    }
}
