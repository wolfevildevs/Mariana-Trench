using UnityEngine;

namespace Game.Sanity
{
    /// <summary>
    /// Optional development-only HUD. Do not add this component in release scenes
    /// if you want absolutely no debug UI.
    /// </summary>
    public sealed class SanityDebugHUD : MonoBehaviour
    {
        [SerializeField] private SanityController sanityController;
        [SerializeField] private PhobiaController phobiaController;
        [SerializeField] private SanityCriticalDeathBridge deathBridge;

        private void Awake()
        {
            if (sanityController == null)
            {
                sanityController = GetComponentInParent<SanityController>();
            }

            if (phobiaController == null)
            {
                phobiaController = GetComponentInParent<PhobiaController>();
            }

            if (deathBridge == null)
            {
                deathBridge =
                    GetComponentInParent<SanityCriticalDeathBridge>();
            }
        }

        private void OnGUI()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (sanityController == null)
            {
                return;
            }

            string text =
                "Sanity: " +
                sanityController.CurrentSanity.ToString("0.0") +
                " / " +
                sanityController.Config.MaxSanity.ToString("0.0") +
                "\nLevel: " +
                sanityController.CurrentLevel +
                "\nDrain Paused: " +
                sanityController.IsContinuousDrainPaused;

            if (phobiaController != null)
            {
                text +=
                    "\nPhobia: " +
                    phobiaController.CurrentState +
                    " (" +
                    (phobiaController.BuildUpProgress * 100f).ToString("0") +
                    "%)";
            }

            if (deathBridge != null)
            {
                text +=
                    "\nCritical Death: " +
                    (deathBridge.CriticalProgress * 100f).ToString("0") +
                    "%";
            }

            GUI.Box(new Rect(20f, 20f, 280f, 135f), text);
#endif
        }
    }
}
