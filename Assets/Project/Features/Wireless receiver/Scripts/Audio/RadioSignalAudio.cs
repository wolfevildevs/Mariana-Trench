using System;
using UnityEngine;
using HorrorGame.RadioSystem.Core;
using HorrorGame.RadioSystem.Detection;
using HorrorGame.RadioSystem.Signal;

namespace HorrorGame.RadioSystem.Audio
{
    /// <summary>
    /// Owns only the monster-detection signal audio.
    /// Range logic stays in RadioMonsterDetector.
    /// Dialogue/call audio stays completely outside this radio core.
    /// </summary>
    [RequireComponent(typeof(RadioPower))]
    [RequireComponent(typeof(RadioMonsterDetector))]
    public sealed class RadioSignalAudio : MonoBehaviour
    {
        [Serializable]
        private sealed class ZoneAudioSettings
        {
            [Range(0f, 1f)] public float beepVolume = 0.25f;
            [Min(0.05f)] public float beepIntervalSeconds = 2f;
            [Range(0f, 1f)] public float staticVolume = 0f;

            public ZoneAudioSettings(float beepVolume, float beepIntervalSeconds, float staticVolume)
            {
                this.beepVolume = beepVolume;
                this.beepIntervalSeconds = beepIntervalSeconds;
                this.staticVolume = staticVolume;
            }
        }

        [Header("Required References")]
        [SerializeField] private RadioPower power;
        [SerializeField] private RadioMonsterDetector detector;

        [Header("Beep Audio")]
        [SerializeField] private AudioSource beepSource;
        [SerializeField] private AudioClip beepClip;
        [SerializeField, Range(0.5f, 2f)] private float beepPitch = 1f;

        [Header("Static Audio")]
        [SerializeField] private AudioSource staticSource;
        [SerializeField] private AudioClip staticLoop;
        [SerializeField, Range(0.5f, 2f)] private float staticPitch = 1f;
        [SerializeField, Min(0f)] private float staticFadeSeconds = 0.15f;

        [Header("Weak Zone Audio")]
        [SerializeField] private ZoneAudioSettings weak = new ZoneAudioSettings(0.15f, 3.0f, 0.00f);

        [Header("Medium Zone Audio")]
        [SerializeField] private ZoneAudioSettings medium = new ZoneAudioSettings(0.45f, 1.5f, 0.05f);

        [Header("Strong Zone Audio")]
        [SerializeField] private ZoneAudioSettings strong = new ZoneAudioSettings(0.85f, 0.55f, 0.15f);

        [Header("Behavior")]
        [SerializeField] private bool beepImmediatelyOnZoneChange = true;

        private RadioSignalZone _currentZone = RadioSignalZone.None;
        private float _nextBeepTime;
        private float _currentStaticVolume;
        private float _staticFadeVelocity;

        public RadioSignalZone CurrentZone => _currentZone;

        private void Awake()
        {
            AutoAssignReferences();
            PrepareAudioSources();
        }

        private void OnEnable()
        {
            AutoAssignReferences();

            if (detector != null)
            {
                detector.ZoneChanged += HandleZoneChanged;
                _currentZone = detector.CurrentZone;
            }

            if (power != null)
                power.PowerChanged += HandlePowerChanged;
        }

        private void OnDisable()
        {
            if (detector != null)
                detector.ZoneChanged -= HandleZoneChanged;
            if (power != null)
                power.PowerChanged -= HandlePowerChanged;

            StopSignalImmediately();
        }

        private void Update()
        {
            bool poweredOn = power != null && power.IsPoweredOn;
            UpdateBeeps(poweredOn);
            UpdateStatic(poweredOn);
        }

        private void UpdateBeeps(bool poweredOn)
        {
            ZoneAudioSettings settings = GetSettings(_currentZone);

            if (!poweredOn || settings == null || beepSource == null || beepClip == null)
            {
                _nextBeepTime = Time.unscaledTime;
                return;
            }

            if (Time.unscaledTime < _nextBeepTime)
                return;

            beepSource.pitch = beepPitch;
            beepSource.PlayOneShot(beepClip, settings.beepVolume);
            _nextBeepTime = Time.unscaledTime + Mathf.Max(0.05f, settings.beepIntervalSeconds);
        }

        private void UpdateStatic(bool poweredOn)
        {
            if (staticSource == null)
                return;

            ZoneAudioSettings settings = poweredOn ? GetSettings(_currentZone) : null;
            float targetVolume = settings != null ? settings.staticVolume : 0f;

            if (staticFadeSeconds <= 0f)
            {
                _currentStaticVolume = targetVolume;
            }
            else
            {
                _currentStaticVolume = Mathf.SmoothDamp(
                    _currentStaticVolume,
                    targetVolume,
                    ref _staticFadeVelocity,
                    staticFadeSeconds);
            }

            staticSource.pitch = staticPitch;
            staticSource.volume = Mathf.Clamp01(_currentStaticVolume);

            if (staticSource.volume > 0.001f)
            {
                if (!staticSource.isPlaying && staticSource.clip != null)
                    staticSource.Play();
            }
            else if (staticSource.isPlaying)
            {
                staticSource.Stop();
            }
        }

        private ZoneAudioSettings GetSettings(RadioSignalZone zone)
        {
            switch (zone)
            {
                case RadioSignalZone.Weak: return weak;
                case RadioSignalZone.Medium: return medium;
                case RadioSignalZone.Strong: return strong;
                default: return null;
            }
        }

        private void HandleZoneChanged(RadioSignalZone previous, RadioSignalZone current, float distance)
        {
            _currentZone = current;

            if (current == RadioSignalZone.None)
            {
                _nextBeepTime = Time.unscaledTime;
                return;
            }

            if (beepImmediatelyOnZoneChange)
                _nextBeepTime = Time.unscaledTime;
        }

        private void HandlePowerChanged(bool poweredOn)
        {
            if (!poweredOn)
            {
                _nextBeepTime = Time.unscaledTime;
                if (beepSource != null)
                    beepSource.Stop();
                return;
            }

            if (beepImmediatelyOnZoneChange && _currentZone != RadioSignalZone.None)
                _nextBeepTime = Time.unscaledTime;
        }

        private void PrepareAudioSources()
        {
            if (beepSource != null)
            {
                beepSource.playOnAwake = false;
                beepSource.loop = false;
                beepSource.pitch = beepPitch;
            }

            if (staticSource != null)
            {
                if (staticLoop != null)
                    staticSource.clip = staticLoop;

                staticSource.playOnAwake = false;
                staticSource.loop = true;
                staticSource.pitch = staticPitch;
            }
        }

        private void StopSignalImmediately()
        {
            _currentZone = RadioSignalZone.None;
            _nextBeepTime = 0f;
            _currentStaticVolume = 0f;
            _staticFadeVelocity = 0f;

            if (beepSource != null)
                beepSource.Stop();

            if (staticSource != null)
            {
                staticSource.volume = 0f;
                staticSource.Stop();
            }
        }

        private void AutoAssignReferences()
        {
            if (power == null)
                power = GetComponent<RadioPower>();
            if (detector == null)
                detector = GetComponent<RadioMonsterDetector>();
        }

        private void Reset()
        {
            AutoAssignReferences();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            AutoAssignReferences();
            beepPitch = Mathf.Clamp(beepPitch, 0.5f, 2f);
            staticPitch = Mathf.Clamp(staticPitch, 0.5f, 2f);
            staticFadeSeconds = Mathf.Max(0f, staticFadeSeconds);
            ValidateZone(weak);
            ValidateZone(medium);
            ValidateZone(strong);

            if (!Application.isPlaying)
                PrepareAudioSources();
        }

        private static void ValidateZone(ZoneAudioSettings settings)
        {
            if (settings == null)
                return;

            settings.beepVolume = Mathf.Clamp01(settings.beepVolume);
            settings.beepIntervalSeconds = Mathf.Max(0.05f, settings.beepIntervalSeconds);
            settings.staticVolume = Mathf.Clamp01(settings.staticVolume);
        }
#endif
    }
}
