using UnityEngine;
using HorrorGame.RadioSystem.Calls;

namespace HorrorGame.RadioSystem.Core
{
    /// <summary>
    /// Thin facade used by the rest of the game.
    /// External systems talk to this component instead of reaching into radio subsystems directly.
    /// </summary>
    [RequireComponent(typeof(RadioPower))]
    [RequireComponent(typeof(RadioCallReceiver))]
    public sealed class RadioController : MonoBehaviour
    {
        [Header("Radio Subsystems")]
        [SerializeField] private RadioPower power;
        [SerializeField] private RadioCallReceiver callReceiver;

        public bool IsPoweredOn => power != null && power.IsPoweredOn;
        public RadioPower Power => power;
        public RadioCallReceiver CallReceiver => callReceiver;

        private void Awake()
        {
            AutoAssignReferences();
        }

        public void TogglePower() => power?.TogglePower();
        public void PowerOn() => power?.PowerOn();
        public void PowerOff() => power?.PowerOff();

        /// <summary>
        /// Entry point for Story Events, trigger volumes, Timeline events, UnityEvents, etc.
        /// The radio only receives/forwards the call event; the Dialogue System remains external.
        /// </summary>
        public void ReceiveCall(RadioCallData call)
        {
            callReceiver?.ReceiveCall(call);
        }

        private void AutoAssignReferences()
        {
            if (power == null)
                power = GetComponent<RadioPower>();
            if (callReceiver == null)
                callReceiver = GetComponent<RadioCallReceiver>();
        }

        private void Reset()
        {
            AutoAssignReferences();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            AutoAssignReferences();
        }
#endif
    }
}
