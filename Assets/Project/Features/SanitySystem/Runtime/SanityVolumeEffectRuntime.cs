using System.Reflection;
using UnityEngine;

namespace Game.Sanity.Effects
{
    internal sealed class SanityVolumeEffectRuntime : SanityEffectRuntimeBase
    {
        private readonly SanityVolumeEffectSettings _settings;
        private Component _volume;
        private Behaviour _behaviour;
        private bool _originalBehaviourEnabled;

        private FieldInfo _weightField;
        private PropertyInfo _weightProperty;
        private float _originalWeight;
        private bool _hasWeight;

        private FieldInfo _profileField;
        private PropertyInfo _profileProperty;
        private object _originalProfile;
        private bool _hasProfileMember;

        public SanityVolumeEffectRuntime(SanityEffectsDirector director, SanityVolumeEffectSettings settings)
            : base(director, settings)
        {
            _settings = settings;
        }

        protected override float OnBeginEffect()
        {
            _volume = director.VolumeComponent;
            ResolveMembers();

            if (_volume == null) return 0.01f;

            _behaviour = _volume as Behaviour;
            if (_behaviour != null)
            {
                _originalBehaviourEnabled = _behaviour.enabled;
                _behaviour.enabled = true;
            }

            if (_hasWeight) _originalWeight = ReadWeight();

            if (_hasProfileMember)
            {
                _originalProfile = ReadProfile();
                if (_settings.volumeProfile != null)
                {
                    WriteProfile(_settings.volumeProfile);
                }
            }

            return 0.01f;
        }

        protected override void OnTickEffect(float deltaTime, float fadeMultiplier)
        {
            if (!_hasWeight) return;

            float desired = _settings.HasVolumeAddon(SanityVolumeAddon.WeightCurve)
                ? EvaluateCurve(_settings.weightCurve, _settings.targetWeight)
                : _settings.targetWeight;

            float value = Mathf.Lerp(_originalWeight, desired, fadeMultiplier);
            WriteWeight(Mathf.Clamp01(value));
        }

        protected override void OnEndEffect(bool naturalCompletion)
        {
            // Safe core behaviour: vision state always restores what was present
            // before it started. These are intentionally not optional add-ons.
            if (_hasWeight) WriteWeight(_originalWeight);
            if (_hasProfileMember) WriteProfile(_originalProfile);

            if (_behaviour != null)
            {
                _behaviour.enabled = _originalBehaviourEnabled;
            }
        }

        private void ResolveMembers()
        {
            _hasWeight = false;
            _hasProfileMember = false;
            _weightField = null;
            _weightProperty = null;
            _profileField = null;
            _profileProperty = null;

            if (_volume == null) return;

            System.Type type = _volume.GetType();

            _weightField = type.GetField("weight", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (_weightField != null && _weightField.FieldType == typeof(float))
            {
                _hasWeight = true;
            }
            else
            {
                _weightProperty = type.GetProperty("weight", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                _hasWeight = _weightProperty != null && _weightProperty.PropertyType == typeof(float) &&
                             _weightProperty.CanRead && _weightProperty.CanWrite;
            }

            ResolveProfileMember(type, "sharedProfile");
            if (!_hasProfileMember) ResolveProfileMember(type, "profile");
        }

        private void ResolveProfileMember(System.Type type, string name)
        {
            _profileField = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (_profileField != null)
            {
                _hasProfileMember = typeof(UnityEngine.Object).IsAssignableFrom(_profileField.FieldType);
                if (_hasProfileMember) return;
                _profileField = null;
            }

            _profileProperty = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            _hasProfileMember = _profileProperty != null && _profileProperty.CanRead && _profileProperty.CanWrite &&
                                typeof(UnityEngine.Object).IsAssignableFrom(_profileProperty.PropertyType);
            if (!_hasProfileMember) _profileProperty = null;
        }

        private float ReadWeight()
        {
            if (_weightField != null) return (float)_weightField.GetValue(_volume);
            return _weightProperty != null ? (float)_weightProperty.GetValue(_volume, null) : 0f;
        }

        private void WriteWeight(float value)
        {
            if (_volume == null) return;

            if (_weightField != null) _weightField.SetValue(_volume, value);
            else if (_weightProperty != null) _weightProperty.SetValue(_volume, value, null);
        }

        private object ReadProfile()
        {
            if (_profileField != null) return _profileField.GetValue(_volume);
            return _profileProperty != null ? _profileProperty.GetValue(_volume, null) : null;
        }

        private void WriteProfile(object value)
        {
            if (_volume == null) return;

            if (_profileField != null)
            {
                if (value == null || _profileField.FieldType.IsInstanceOfType(value))
                {
                    _profileField.SetValue(_volume, value);
                }
            }
            else if (_profileProperty != null)
            {
                if (value == null || _profileProperty.PropertyType.IsInstanceOfType(value))
                {
                    _profileProperty.SetValue(_volume, value, null);
                }
            }
        }
    }
}
