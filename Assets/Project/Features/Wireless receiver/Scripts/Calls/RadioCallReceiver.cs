using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using HorrorGame.RadioSystem.Core;

namespace HorrorGame.RadioSystem.Calls
{
    public enum PoweredOffCallPolicy
    {
        QueueUntilPoweredOn = 0,
        IgnoreWhilePoweredOff = 1,
        ReceiveEvenWhilePoweredOff = 2
    }

    [Serializable]
    public sealed class RadioCallUnityEvent : UnityEvent<RadioCallData> { }

    /// <summary>
    /// Event receiver for incoming Don/story calls.
    /// It does not play dialogue, subtitles, voice audio, choices, or story logic.
    /// It simply accepts a RadioCallData token and emits events for an external Dialogue/Story system.
    /// </summary>
    [RequireComponent(typeof(RadioPower))]
    public sealed class RadioCallReceiver : MonoBehaviour
    {
        [Header("Dependency")]
        [SerializeField] private RadioPower power;

        [Header("Powered-Off Behavior")]
        [SerializeField] private PoweredOffCallPolicy poweredOffPolicy = PoweredOffCallPolicy.QueueUntilPoweredOn;

        [Header("Event Output")]
        [Tooltip("Connect your future Dialogue System here. The RadioCallData contains the Call ID used to select the conversation.")]
        [SerializeField] private RadioCallUnityEvent onCallReceived;

        [Tooltip("Optional debug/story hook fired when a call is waiting because the radio is off.")]
        [SerializeField] private RadioCallUnityEvent onCallQueued;

        [Tooltip("Optional hook fired when policy is Ignore While Powered Off.")]
        [SerializeField] private RadioCallUnityEvent onCallIgnored;

        private readonly Queue<RadioCallData> _queuedCalls = new Queue<RadioCallData>();

        public int QueuedCallCount => _queuedCalls.Count;

        public event Action<RadioCallData> CallReceived;
        public event Action<RadioCallData> CallQueued;
        public event Action<RadioCallData> CallIgnored;

        private void Awake()
        {
            AutoAssignReferences();
        }

        private void OnEnable()
        {
            AutoAssignReferences();
            if (power != null)
                power.PowerChanged += HandlePowerChanged;
        }

        private void OnDisable()
        {
            if (power != null)
                power.PowerChanged -= HandlePowerChanged;
        }

        /// <summary>
        /// Main event entry point. Any zone, UnityEvent, Timeline signal, quest event, or script can call this.
        /// </summary>
        public void ReceiveCall(RadioCallData call)
        {
            if (call == null)
                return;

            bool poweredOn = power == null || power.IsPoweredOn;
            if (poweredOn || poweredOffPolicy == PoweredOffCallPolicy.ReceiveEvenWhilePoweredOff)
            {
                DispatchCall(call);
                return;
            }

            if (poweredOffPolicy == PoweredOffCallPolicy.QueueUntilPoweredOn)
            {
                _queuedCalls.Enqueue(call);
                CallQueued?.Invoke(call);
                onCallQueued?.Invoke(call);
                return;
            }

            CallIgnored?.Invoke(call);
            onCallIgnored?.Invoke(call);
        }

        /// <summary>
        /// Sends all calls that accumulated while the radio was off.
        /// The external Dialogue System remains responsible for sequencing conversations if several arrive together.
        /// </summary>
        public void FlushQueuedCalls()
        {
            if (power != null && !power.IsPoweredOn &&
                poweredOffPolicy != PoweredOffCallPolicy.ReceiveEvenWhilePoweredOff)
                return;

            while (_queuedCalls.Count > 0)
                DispatchCall(_queuedCalls.Dequeue());
        }

        public void ClearQueuedCalls()
        {
            _queuedCalls.Clear();
        }

        private void DispatchCall(RadioCallData call)
        {
            CallReceived?.Invoke(call);
            onCallReceived?.Invoke(call);
        }

        private void HandlePowerChanged(bool poweredOn)
        {
            if (poweredOn && poweredOffPolicy == PoweredOffCallPolicy.QueueUntilPoweredOn)
                FlushQueuedCalls();
        }

        private void AutoAssignReferences()
        {
            if (power == null)
                power = GetComponent<RadioPower>();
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
