using UnityEngine;
using HorrorGame.RadioSystem.Core;

namespace HorrorGame.RadioSystem.Input
{
    /// <summary>
    /// Optional input adapter for controlling radio power.
    ///
    /// Direct keyboard polling uses Unity's legacy Input API and works when
    /// Active Input Handling is set to "Input Manager (Old)" or "Both".
    ///
    /// When using the New Input System only, keep direct polling disabled and
    /// bind your Input Action / PlayerInput UnityEvent to ToggleRadio().
    ///
    /// The Radio core itself remains independent from any specific input system.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RadioKeyboardInput : MonoBehaviour
    {
        [Header("Radio")]
        [SerializeField] private RadioController radio;

        [Header("Direct Keyboard Shortcut")]
        [Tooltip("If enabled, this component polls the keyboard directly when the Legacy Input Manager is available.")]
        [SerializeField] private bool enableDirectKeyboardShortcut = true;

        [Tooltip("Keyboard key used to toggle the radio when direct keyboard polling is enabled.")]
        [SerializeField] private KeyCode toggleKey = KeyCode.R;

        public bool EnableDirectKeyboardShortcut
        {
            get => enableDirectKeyboardShortcut;
            set => enableDirectKeyboardShortcut = value;
        }

        public KeyCode ToggleKey
        {
            get => toggleKey;
            set => toggleKey = value;
        }

        private void Awake()
        {
            AutoAssignReferences();
        }

        private void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!enableDirectKeyboardShortcut || radio == null)
                return;

            if (UnityEngine.Input.GetKeyDown(toggleKey))
                radio.TogglePower();
#endif
        }

        /// <summary>
        /// Universal input entry point.
        /// Can be called from UnityEvents, PlayerInput, UI buttons,
        /// animation/event bridges, or any external input script.
        /// </summary>
        public void ToggleRadio()
        {
            radio?.TogglePower();
        }

        public void PowerOn()
        {
            radio?.PowerOn();
        }

        public void PowerOff()
        {
            radio?.PowerOff();
        }

        private void AutoAssignReferences()
        {
            if (radio == null)
                radio = GetComponent<RadioController>();

            if (radio == null)
                radio = GetComponentInParent<RadioController>();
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
