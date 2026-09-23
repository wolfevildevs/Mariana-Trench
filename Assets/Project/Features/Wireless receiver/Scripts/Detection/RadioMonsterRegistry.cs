using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.RadioSystem.Detection
{
    /// <summary>
    /// Owns only the set of monster IDs already registered by the radio.
    /// It deliberately has no save-system dependency.
    /// A future global save system can use GetRegisteredIdsSnapshot() and RestoreRegisteredIds().
    /// </summary>
    public sealed class RadioMonsterRegistry : MonoBehaviour
    {
        [Header("Inspector Debug")]
        [Tooltip("Shows the runtime registered IDs in the custom Inspector. Disable this after debugging if you want a cleaner Inspector.")]
        [SerializeField] private bool showRuntimeDebug = true;

        [Header("Events")]
        [SerializeField] private UnityEvent onRegistryChanged;

        private readonly HashSet<string> _registered = new HashSet<string>(StringComparer.Ordinal);

        public bool ShowRuntimeDebug => showRuntimeDebug;
        public int Count => _registered.Count;
        public IReadOnlyCollection<string> RegisteredIds => _registered;

        public event Action RegistryChanged;

        public bool IsRegistered(RadioDetectableTarget target)
        {
            return target != null && IsRegistered(target.TargetId);
        }

        public bool IsRegistered(string targetId)
        {
            return !string.IsNullOrWhiteSpace(targetId) && _registered.Contains(targetId);
        }

        public bool Register(RadioDetectableTarget target)
        {
            return target != null && Register(target.TargetId);
        }

        public bool Register(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId))
                return false;

            if (!_registered.Add(targetId))
                return false;

            NotifyChanged();
            return true;
        }

        public bool Unregister(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId) || !_registered.Remove(targetId))
                return false;

            NotifyChanged();
            return true;
        }

        public void ClearRegistry()
        {
            if (_registered.Count == 0)
                return;

            _registered.Clear();
            NotifyChanged();
        }

        /// <summary>
        /// Returns a detached snapshot suitable for a future save system or debug tooling.
        /// The caller cannot mutate the live registry through this array.
        /// </summary>
        public string[] GetRegisteredIdsSnapshot()
        {
            string[] snapshot = new string[_registered.Count];
            _registered.CopyTo(snapshot);
            Array.Sort(snapshot, StringComparer.Ordinal);
            return snapshot;
        }

        /// <summary>
        /// Generic restore hook for a future global save system.
        /// This class does not know or care where the IDs came from.
        /// </summary>
        public void RestoreRegisteredIds(IEnumerable<string> ids)
        {
            _registered.Clear();

            if (ids != null)
            {
                foreach (string id in ids)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        _registered.Add(id);
                }
            }

            NotifyChanged();
        }

        private void NotifyChanged()
        {
            RegistryChanged?.Invoke();
            onRegistryChanged?.Invoke();
        }
    }
}
