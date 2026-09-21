using UnityEngine;

namespace Game.Sanity
{
    [RequireComponent(typeof(Collider))]
    public abstract class SanityZoneBase : MonoBehaviour
    {
        protected virtual void Reset()
        {
            Collider zoneCollider = GetComponent<Collider>();

            if (zoneCollider != null)
            {
                zoneCollider.isTrigger = true;
            }
        }

        protected virtual void OnTriggerEnter(Collider other)
        {
            SanityZoneReceiver receiver =
                other.GetComponentInParent<SanityZoneReceiver>();

            if (receiver != null)
            {
                receiver.EnterZone(this);
            }
        }

        protected virtual void OnTriggerExit(Collider other)
        {
            SanityZoneReceiver receiver =
                other.GetComponentInParent<SanityZoneReceiver>();

            if (receiver != null)
            {
                receiver.ExitZone(this);
            }
        }
    }
}
