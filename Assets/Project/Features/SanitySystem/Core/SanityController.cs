using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Sanity
{
    public sealed class SanityController : MonoBehaviour
    {
        [SerializeField] private SanityConfig config;

        private readonly List<SanityInfluenceSource> _sources =
            new List<SanityInfluenceSource>();

        private float _currentSanity;
        private SanityLevel _currentLevel;
        private bool _continuousDrainPaused;
        private bool _initialized;

        public event Action<float, float> SanityValueChanged;
        public event Action<SanityLevel, SanityLevel> LevelChanged;
        public event Action<SanityReason, float> InstantChangeApplied;
        public event Action<bool> ContinuousDrainPauseChanged;

        public SanityConfig Config
        {
            get { return config; }
        }

        public float CurrentSanity
        {
            get { return _currentSanity; }
        }

        public float NormalizedSanity
        {
            get
            {
                if (config == null || config.MaxSanity <= 0f)
                {
                    return 0f;
                }

                return _currentSanity / config.MaxSanity;
            }
        }

        public SanityLevel CurrentLevel
        {
            get { return _currentLevel; }
        }

        public bool IsContinuousDrainPaused
        {
            get { return _continuousDrainPaused; }
        }

        private void Awake()
        {
            if (config == null)
            {
                Debug.LogError(
                    "SanityController: SanityConfig is not assigned.",
                    this);
                enabled = false;
                return;
            }

            _currentSanity = config.MaxSanity;
            _currentLevel = CalculateLevel(_currentSanity);
            _initialized = true;
        }

        private void Start()
        {
            if (_initialized)
            {
                BroadcastCurrentState();
            }
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            TickInfluences(Time.deltaTime);
        }

        internal void RegisterSource(SanityInfluenceSource source)
        {
            if (source == null || _sources.Contains(source))
            {
                return;
            }

            _sources.Add(source);
        }

        internal void UnregisterSource(SanityInfluenceSource source)
        {
            if (source == null)
            {
                return;
            }

            _sources.Remove(source);
        }

        private void TickInfluences(float deltaTime)
        {
            SanityInfluenceSource strongestDrain = null;
            SanityInfluenceSource strongestRecovery = null;
            float strongestDrainRate = 0f;
            float strongestRecoveryRate = 0f;

            for (int i = _sources.Count - 1; i >= 0; i--)
            {
                SanityInfluenceSource source = _sources[i];

                if (source == null)
                {
                    _sources.RemoveAt(i);
                    continue;
                }

                bool pauseThisTimer =
                    _continuousDrainPaused &&
                    source.InfluenceType == SanityInfluenceType.Drain;

                source.TickSource(deltaTime, pauseThisTimer);

                if (!source.IsEffective)
                {
                    continue;
                }

                float rate = Mathf.Max(0f, source.RatePerSecond);

                if (source.InfluenceType == SanityInfluenceType.Drain)
                {
                    if (rate > strongestDrainRate)
                    {
                        strongestDrainRate = rate;
                        strongestDrain = source;
                    }
                }
                else
                {
                    if (rate > strongestRecoveryRate)
                    {
                        strongestRecoveryRate = rate;
                        strongestRecovery = source;
                    }
                }
            }

            // Drain always has priority over recovery.
            // If drain is paused (breath hold), we also block recovery while
            // an effective danger is active, so breath hold cannot become a heal exploit.
            if (strongestDrain != null)
            {
                if (!_continuousDrainPaused)
                {
                    ApplyContinuousDelta(
                        -strongestDrainRate * deltaTime,
                        strongestDrain.Reason);
                }

                return;
            }

            if (strongestRecovery != null)
            {
                ApplyContinuousDelta(
                    strongestRecoveryRate * deltaTime,
                    strongestRecovery.Reason);
            }
        }

        public void SetContinuousDrainPaused(bool paused)
        {
            if (_continuousDrainPaused == paused)
            {
                return;
            }

            _continuousDrainPaused = paused;
            ContinuousDrainPauseChanged?.Invoke(paused);
        }

        public void ApplyInstantDrain(float amount, SanityReason reason)
        {
            amount = Mathf.Max(0f, amount);

            if (amount <= 0f)
            {
                return;
            }

            ApplyInstantDelta(-amount, reason);
        }

        public void ApplyInstantRecovery(float amount, SanityReason reason)
        {
            amount = Mathf.Max(0f, amount);

            if (amount <= 0f)
            {
                return;
            }

            ApplyInstantDelta(amount, reason);
        }

        private void ApplyContinuousDelta(float delta, SanityReason reason)
        {
            if (Mathf.Approximately(delta, 0f))
            {
                return;
            }

            SetSanityInternal(_currentSanity + delta);
        }

        private void ApplyInstantDelta(float delta, SanityReason reason)
        {
            if (Mathf.Approximately(delta, 0f))
            {
                return;
            }

            float before = _currentSanity;
            SetSanityInternal(_currentSanity + delta);
            float appliedDelta = _currentSanity - before;

            if (!Mathf.Approximately(appliedDelta, 0f))
            {
                InstantChangeApplied?.Invoke(reason, appliedDelta);
            }
        }

        private void SetSanityInternal(float newValue)
        {
            float clamped = Mathf.Clamp(newValue, 0f, config.MaxSanity);

            if (Mathf.Approximately(clamped, _currentSanity))
            {
                return;
            }

            _currentSanity = clamped;
            SanityValueChanged?.Invoke(_currentSanity, NormalizedSanity);

            SanityLevel newLevel = CalculateLevel(_currentSanity);

            if (newLevel != _currentLevel)
            {
                SanityLevel previous = _currentLevel;
                _currentLevel = newLevel;
                LevelChanged?.Invoke(previous, _currentLevel);
            }
        }

        public void ResetToFull()
        {
            _continuousDrainPaused = false;

            for (int i = 0; i < _sources.Count; i++)
            {
                if (_sources[i] != null)
                {
                    _sources[i].ResetRuntimeState();
                }
            }

            SetSanityInternal(config.MaxSanity);
            ContinuousDrainPauseChanged?.Invoke(false);

            // SetSanityInternal won't fire if already full, so make sure listeners
            // can still refresh after a checkpoint respawn.
            BroadcastCurrentState();
        }

        public void SetSanityForDebug(float value)
        {
            SetSanityInternal(value);
        }

        private SanityLevel CalculateLevel(float value)
        {
            if (value <= config.CriticalThreshold)
            {
                return SanityLevel.Critical;
            }

            if (value <= config.PanicThreshold)
            {
                return SanityLevel.Panic;
            }

            if (value <= config.DistortedThreshold)
            {
                return SanityLevel.Distorted;
            }

            return SanityLevel.Stable;
        }

        private void BroadcastCurrentState()
        {
            SanityValueChanged?.Invoke(_currentSanity, NormalizedSanity);
            LevelChanged?.Invoke(_currentLevel, _currentLevel);
        }
    }
}
