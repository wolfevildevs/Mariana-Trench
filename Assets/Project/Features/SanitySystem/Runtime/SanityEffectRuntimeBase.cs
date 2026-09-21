using UnityEngine;

namespace Game.Sanity.Effects
{
    internal abstract class SanityEffectRuntimeBase
    {
        protected readonly SanityEffectsDirector director;
        protected readonly SanityEffectCommonSettings settings;

        private enum RuntimePhase
        {
            Delay,
            Active,
            RepeatWait,
            FadeOut,
            Finished
        }

        private RuntimePhase _phase;
        private float _phaseTime;
        private float _effectElapsed;
        private float _stateElapsed;
        private float _cycleDuration;
        private float _resolvedStartDelay;
        private float _repeatWaitDuration;
        private float _cooldownRemaining;
        private bool _stateIsActive = true;
        private bool _cycleStarted;
        private bool _naturalCompletionPending;

        public bool IsFinished { get { return _phase == RuntimePhase.Finished; } }
        internal int Priority { get { return settings != null ? settings.EffectivePriority : 0; } }
        protected float EffectElapsed { get { return _effectElapsed; } }
        protected float StateElapsed { get { return _stateElapsed; } }
        protected float NormalizedSanity { get { return director.NormalizedSanity; } }
        protected bool StateIsActive { get { return _stateIsActive; } }

        protected SanityEffectRuntimeBase(SanityEffectsDirector director, SanityEffectCommonSettings settings)
        {
            this.director = director;
            this.settings = settings;
            _phase = RuntimePhase.Delay;
            _phaseTime = 0f;
            _resolvedStartDelay = ResolveStartDelay();
        }

        public void Tick(float deltaTime)
        {
            if (IsFinished) return;

            _stateElapsed += deltaTime;

            if (_cooldownRemaining > 0f)
            {
                _cooldownRemaining -= deltaTime;
            }

            switch (_phase)
            {
                case RuntimePhase.Delay:
                    TickDelay(deltaTime);
                    break;
                case RuntimePhase.Active:
                    TickActive(deltaTime);
                    break;
                case RuntimePhase.RepeatWait:
                    TickRepeatWait(deltaTime);
                    break;
                case RuntimePhase.FadeOut:
                    TickFadeOut(deltaTime);
                    break;
            }
        }

        public void ForceStopImmediate()
        {
            if (IsFinished) return;

            _stateIsActive = false;
            director.ReleaseExclusiveGroup(this, settings);

            if (_cycleStarted)
            {
                OnEndEffect(false);
                InvokeStopEvents();
            }

            _cycleStarted = false;
            _phase = RuntimePhase.Finished;
        }

        public void NotifyStateExit()
        {
            if (!_stateIsActive || IsFinished) return;

            _stateIsActive = false;

            if (settings.playbackMode == SanityEffectPlaybackMode.OneShot &&
                settings.HasAddon(SanityEffectAddon.CompleteOneShotOnStateExit) &&
                settings.completeCurrentOneShotOnStateExit &&
                _phase == RuntimePhase.Active)
            {
                return;
            }

            if (_phase == RuntimePhase.Active)
            {
                BeginFadeOut(false);
            }
            else
            {
                FinishRuntime(false);
            }
        }

        protected void CompleteCurrentCycleEarly()
        {
            if (_phase == RuntimePhase.Active)
            {
                _naturalCompletionPending = true;
                BeginFadeOut(true);
            }
        }

        protected float GetFadeMultiplier()
        {
            if (!settings.HasAddon(SanityEffectAddon.Fade))
            {
                return _phase == RuntimePhase.FadeOut ? 0f : 1f;
            }

            if (_phase == RuntimePhase.FadeOut)
            {
                if (settings.fadeOut <= 0f) return 0f;
                return 1f - Mathf.Clamp01(_phaseTime / settings.fadeOut);
            }

            if (_phase == RuntimePhase.Active && settings.fadeIn > 0f)
            {
                return Mathf.Clamp01(_effectElapsed / settings.fadeIn);
            }

            return 1f;
        }

        protected float EvaluateCurve(SanityCurveSettings curve, float baseValue)
        {
            if (curve == null) return baseValue;
            return curve.Evaluate(baseValue, _effectElapsed, _stateElapsed, NormalizedSanity);
        }

        private void TickDelay(float deltaTime)
        {
            if (!_stateIsActive)
            {
                FinishRuntime(false);
                return;
            }

            _phaseTime += deltaTime;
            if (_phaseTime >= _resolvedStartDelay)
            {
                TryStartCycle();
            }
        }

        private void TickActive(float deltaTime)
        {
            _phaseTime += deltaTime;
            _effectElapsed += deltaTime;

            OnTickEffect(deltaTime, GetFadeMultiplier());

            if (settings.playbackMode == SanityEffectPlaybackMode.Loop)
            {
                if (!_stateIsActive)
                {
                    BeginFadeOut(false);
                }
                return;
            }

            if (_cycleDuration > 0f && _effectElapsed >= _cycleDuration)
            {
                _naturalCompletionPending = true;
                BeginFadeOut(true);
            }
        }

        private void TickRepeatWait(float deltaTime)
        {
            if (!_stateIsActive)
            {
                FinishRuntime(false);
                return;
            }

            _phaseTime += deltaTime;
            if (_phaseTime >= _repeatWaitDuration && _cooldownRemaining <= 0f)
            {
                TryStartCycle();
            }
        }

        private void TickFadeOut(float deltaTime)
        {
            if (!settings.HasAddon(SanityEffectAddon.Fade) || settings.fadeOut <= 0f)
            {
                EndCycle(_naturalCompletionPending);
                return;
            }

            _phaseTime += deltaTime;
            _effectElapsed += deltaTime;
            OnTickEffect(deltaTime, GetFadeMultiplier());

            if (_phaseTime >= settings.fadeOut)
            {
                EndCycle(_naturalCompletionPending);
            }
        }

        private void TryStartCycle()
        {
            if (!_stateIsActive)
            {
                FinishRuntime(false);
                return;
            }

            if (!director.TryAcquireExclusiveGroup(this, settings))
            {
                ScheduleNextAfterMiss();
                return;
            }

            float chance = settings.HasAddon(SanityEffectAddon.PlayChance)
                ? Mathf.Clamp01(settings.playChance)
                : 1f;

            if (Random.value > chance)
            {
                director.ReleaseExclusiveGroup(this, settings);
                ScheduleNextAfterMiss();
                return;
            }

            _effectElapsed = 0f;
            _phaseTime = 0f;
            _naturalCompletionPending = false;
            _cycleStarted = true;
            _phase = RuntimePhase.Active;

            _cycleDuration = ResolveDuration();
            float suggestedDuration = OnBeginEffect();

            if (_cycleDuration <= 0f)
            {
                _cycleDuration = Mathf.Max(0f, suggestedDuration);
            }

            if (settings.playbackMode != SanityEffectPlaybackMode.Loop && _cycleDuration <= 0f)
            {
                _cycleDuration = 0.01f;
            }

            InvokeStartEvents();
            OnTickEffect(0f, GetFadeMultiplier());
        }

        private void ScheduleNextAfterMiss()
        {
            if (settings.playbackMode == SanityEffectPlaybackMode.RepeatRandomly)
            {
                _phase = RuntimePhase.RepeatWait;
                _phaseTime = 0f;
                _repeatWaitDuration = GetRandomRepeatInterval();
            }
            else
            {
                FinishRuntime(false);
            }
        }

        private void BeginFadeOut(bool naturalCompletion)
        {
            _naturalCompletionPending = naturalCompletion;

            if (!_cycleStarted)
            {
                FinishRuntime(false);
                return;
            }

            if (!settings.HasAddon(SanityEffectAddon.Fade) || settings.fadeOut <= 0f)
            {
                EndCycle(naturalCompletion);
                return;
            }

            _phase = RuntimePhase.FadeOut;
            _phaseTime = 0f;
        }

        private void EndCycle(bool naturalCompletion)
        {
            OnEndEffect(naturalCompletion);
            director.ReleaseExclusiveGroup(this, settings);

            if (naturalCompletion) InvokeCompleteEvents();
            else InvokeStopEvents();

            _cycleStarted = false;
            _cooldownRemaining = settings.HasAddon(SanityEffectAddon.Cooldown)
                ? Mathf.Max(0f, settings.cooldown)
                : 0f;

            if (settings.playbackMode == SanityEffectPlaybackMode.RepeatRandomly && _stateIsActive)
            {
                _phase = RuntimePhase.RepeatWait;
                _phaseTime = 0f;
                _repeatWaitDuration = Mathf.Max(GetRandomRepeatInterval(), _cooldownRemaining);
                return;
            }

            FinishRuntime(naturalCompletion);
        }

        private float ResolveStartDelay()
        {
            if (settings.HasAddon(SanityEffectAddon.RandomStartDelay))
            {
                float min = Mathf.Max(0f, settings.minStartDelay);
                float max = Mathf.Max(min, settings.maxStartDelay);
                return Random.Range(min, max);
            }

            if (settings.HasAddon(SanityEffectAddon.StartDelay))
            {
                return Mathf.Max(0f, settings.startDelay);
            }

            return 0f;
        }

        private float ResolveDuration()
        {
            if (settings.HasAddon(SanityEffectAddon.RandomDuration))
            {
                float min = Mathf.Max(0f, settings.minDuration);
                float max = Mathf.Max(min, settings.maxDuration);
                return Random.Range(min, max);
            }

            if (settings.HasAddon(SanityEffectAddon.CustomDuration))
            {
                return Mathf.Max(0f, settings.duration);
            }

            return 0f;
        }

        private float GetRandomRepeatInterval()
        {
            if (!settings.HasAddon(SanityEffectAddon.RepeatInterval))
            {
                return 0f;
            }

            float min = Mathf.Max(0f, settings.repeatMinInterval);
            float max = Mathf.Max(min, settings.repeatMaxInterval);
            return Random.Range(min, max);
        }

        private void FinishRuntime(bool naturalCompletion)
        {
            director.ReleaseExclusiveGroup(this, settings);

            if (_cycleStarted)
            {
                OnEndEffect(naturalCompletion);
                if (naturalCompletion) InvokeCompleteEvents();
                else InvokeStopEvents();
            }

            _cycleStarted = false;
            _phase = RuntimePhase.Finished;
        }

        private void InvokeStartEvents()
        {
            if (settings.HasAddon(SanityEffectAddon.Events))
            {
                director.InvokeEventKeys(settings.onStartEvents);
            }
        }

        private void InvokeCompleteEvents()
        {
            if (settings.HasAddon(SanityEffectAddon.Events))
            {
                director.InvokeEventKeys(settings.onCompleteEvents);
            }
        }

        private void InvokeStopEvents()
        {
            if (settings.HasAddon(SanityEffectAddon.Events))
            {
                director.InvokeEventKeys(settings.onStopEvents);
            }
        }

        protected abstract float OnBeginEffect();
        protected abstract void OnTickEffect(float deltaTime, float fadeMultiplier);
        protected abstract void OnEndEffect(bool naturalCompletion);
    }
}
