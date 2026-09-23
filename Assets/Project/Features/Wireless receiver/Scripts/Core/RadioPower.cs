using System;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.RadioSystem.Core
{
    /// <summary>
    /// Owns only the radio power state.
    /// It deliberately has no save-system dependency.
    /// A future global save system can read IsPoweredOn and restore with SetPoweredOn().
    /// </summary>
    public sealed class RadioPower : MonoBehaviour
    {
        [Header("Power")]
        [SerializeField] private bool startPoweredOn;

        [Header("Inspector Events")]
        [SerializeField] private UnityEvent onPoweredOn;
        [SerializeField] private UnityEvent onPoweredOff;

        public bool IsPoweredOn { get; private set; }

        public event Action<bool> PowerChanged;

        private void Awake()
        {
            ApplyState(startPoweredOn, false);
        }

        public void TogglePower() => SetPoweredOn(!IsPoweredOn);
        public void PowerOn() => SetPoweredOn(true);
        public void PowerOff() => SetPoweredOn(false);

        /// <summary>
        /// Public restore/control hook. This is intentionally generic so a future save system,
        /// cutscene system, or gameplay event can restore the state without the radio depending on it.
        /// </summary>
        public void SetPoweredOn(bool poweredOn)
        {
            ApplyState(poweredOn, true);
        }

        private void ApplyState(bool poweredOn, bool notify)
        {
            if (IsPoweredOn == poweredOn && notify)
                return;

            IsPoweredOn = poweredOn;

            if (!notify)
                return;

            if (poweredOn)
                onPoweredOn?.Invoke();
            else
                onPoweredOff?.Invoke();

            PowerChanged?.Invoke(poweredOn);
        }
    }
}
