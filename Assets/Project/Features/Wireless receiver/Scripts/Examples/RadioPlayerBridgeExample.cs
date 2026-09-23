using UnityEngine;
using HorrorGame.RadioSystem.Core;

namespace HorrorGame.RadioSystem.Examples
{
    /// <summary>
    /// Example only. Connect this to your existing Player/Input system.
    /// The radio package has no dependency on old/new Unity Input System.
    /// </summary>
    public sealed class RadioPlayerBridgeExample : MonoBehaviour
    {
        [SerializeField] private RadioController radio;

        public void OnRadioPowerPressed()
        {
            radio?.TogglePower();
        }
    }
}
