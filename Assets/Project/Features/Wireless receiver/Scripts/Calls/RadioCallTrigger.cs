using UnityEngine;
using UnityEngine.Events;
using HorrorGame.RadioSystem.Core;

namespace HorrorGame.RadioSystem.Calls
{
    /// <summary>
    /// Optional bridge for firing a radio call from either a trigger volume or any UnityEvent.
    /// Put it on a story object/zone, assign a RadioController and RadioCallData,
    /// then either enable Trigger Volume or call TriggerCall() from another event.
    /// </summary>
    public sealed class RadioCallTrigger : MonoBehaviour
    {
        [Header("Call")]
        [SerializeField] private RadioController radio;
        [SerializeField] private RadioCallData call;
        [SerializeField] private bool triggerOnce = true;

        [Header("Optional Trigger Volume")]
        [Tooltip("Enable this only when this GameObject is a physical trigger zone.")]
        [SerializeField] private bool triggerOnEnter;
        [SerializeField] private LayerMask enteringLayers = ~0;

        [Header("Optional Local Event")]
        [SerializeField] private UnityEvent onTriggered;

        public bool HasTriggered { get; private set; }

        /// <summary>
        /// Hook this method to ANY UnityEvent/Timeline/quest/story event.
        /// </summary>
        public void TriggerCall()
        {
            if (triggerOnce && HasTriggered)
                return;

            if (radio == null || call == null)
            {
                Debug.LogWarning($"[RadioCallTrigger] '{name}' is missing RadioController or RadioCallData.", this);
                return;
            }

            HasTriggered = true;
            radio.ReceiveCall(call);
            onTriggered?.Invoke();
        }

        public void ResetTrigger()
        {
            HasTriggered = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!triggerOnEnter || other == null)
                return;

            int layerMask = 1 << other.gameObject.layer;
            if ((enteringLayers.value & layerMask) == 0)
                return;

            TriggerCall();
        }
    }
}
