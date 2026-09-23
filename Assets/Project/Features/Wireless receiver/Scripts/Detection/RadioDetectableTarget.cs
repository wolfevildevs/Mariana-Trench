using System;
using UnityEngine;

namespace HorrorGame.RadioSystem.Detection
{
    /// <summary>
    /// Marks a monster/entity as detectable by the radio.
    /// Keep TargetId unique and stable so a future save system can restore the registry correctly.
    /// </summary>
    public sealed class RadioDetectableTarget : MonoBehaviour
    {
        [SerializeField] private string targetId;

        public string TargetId => targetId;

        private void Awake()
        {
            if (!string.IsNullOrWhiteSpace(targetId))
                return;

            targetId = $"runtime_{gameObject.scene.name}_{gameObject.GetInstanceID()}";
            Debug.LogWarning(
                $"[RadioDetectableTarget] '{name}' has no persistent TargetId. " +
                "A runtime-only ID was generated. Assign a persistent ID before relying on future save/load restoration.",
                this);
        }

        [ContextMenu("Generate New Persistent ID")]
        private void GenerateNewId()
        {
            targetId = Guid.NewGuid().ToString("N");
        }
    }
}
