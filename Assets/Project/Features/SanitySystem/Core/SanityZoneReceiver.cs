using System.Collections.Generic;
using UnityEngine;

namespace Game.Sanity
{
    public sealed class SanityZoneReceiver : MonoBehaviour
    {
        private readonly Dictionary<SanityZoneBase, int> _zoneContacts =
            new Dictionary<SanityZoneBase, int>();

        private bool _flashlightSafe;

        public bool FlashlightCountsAsSafeLight
        {
            get { return _flashlightSafe; }
        }

        public bool IsInsideSafeLightZone
        {
            get { return HasZoneOfType<SafeLightZone>(); }
        }

        public bool IsInsideDarknessZone
        {
            get { return HasZoneOfType<DarknessZone>(); }
        }

        public bool IsInEffectiveSafeLight
        {
            get { return _flashlightSafe || IsInsideSafeLightZone; }
        }

        public bool IsInEffectiveDarkness
        {
            get { return IsInsideDarknessZone && !IsInEffectiveSafeLight; }
        }

        internal void EnterZone(SanityZoneBase zone)
        {
            if (zone == null)
            {
                return;
            }

            int count;

            if (_zoneContacts.TryGetValue(zone, out count))
            {
                _zoneContacts[zone] = count + 1;
            }
            else
            {
                _zoneContacts.Add(zone, 1);
            }
        }

        internal void ExitZone(SanityZoneBase zone)
        {
            if (zone == null)
            {
                return;
            }

            int count;

            if (!_zoneContacts.TryGetValue(zone, out count))
            {
                return;
            }

            count--;

            if (count <= 0)
            {
                _zoneContacts.Remove(zone);
            }
            else
            {
                _zoneContacts[zone] = count;
            }
        }

        public void SetFlashlightSafe(bool isSafe)
        {
            _flashlightSafe = isSafe;
        }

        public void ClearRuntimeState()
        {
            _zoneContacts.Clear();
            _flashlightSafe = false;
        }

        private bool HasZoneOfType<T>() where T : SanityZoneBase
        {
            if (_zoneContacts.Count == 0)
            {
                return false;
            }

            List<SanityZoneBase> invalidZones = null;

            foreach (KeyValuePair<SanityZoneBase, int> pair in _zoneContacts)
            {
                if (pair.Key == null)
                {
                    if (invalidZones == null)
                    {
                        invalidZones = new List<SanityZoneBase>();
                    }

                    invalidZones.Add(pair.Key);
                    continue;
                }

                if (pair.Value > 0 && pair.Key is T)
                {
                    return true;
                }
            }

            if (invalidZones != null)
            {
                for (int i = 0; i < invalidZones.Count; i++)
                {
                    _zoneContacts.Remove(invalidZones[i]);
                }
            }

            return false;
        }
    }
}
