using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Sanity;

namespace Game.Sanity.Effects
{
    public enum SanityEffectsProfileKind
    {
        Stable,
        Distorted,
        Panic,
        Critical,
        InstantDrain,
        InstantRecovery,
        PhobiaAttack,
        PhobiaRecovery,
        Custom
    }

    public enum SanityEffectPlaybackMode
    {
        OneShot,
        Loop,
        RepeatRandomly
    }

    public enum SanityCurveInput
    {
        EffectLifetime,
        StateLifetime,
        NormalizedSanity,
        InverseNormalizedSanity,
        LoopTime
    }

    public enum SanityCurveBlendMode
    {
        Absolute,
        Multiplier,
        Additive
    }

    public enum SanityCurveWrapMode
    {
        Once,
        Loop,
        PingPong
    }

    public enum SanityHallucinationSpawnMode
    {
        AtRandomAnchor,
        AroundPlayer
    }

    [Flags]
    public enum SanityProfileAddon
    {
        None = 0,
        AutoStopDuration = 1 << 0,
        OnEnterEvents = 1 << 1,
        OnExitEvents = 1 << 2,
        FullyActiveEvents = 1 << 3
    }

    [Flags]
    public enum SanityEffectAddon
    {
        None = 0,
        StartDelay = 1 << 0,
        RandomStartDelay = 1 << 1,
        CustomDuration = 1 << 2,
        RandomDuration = 1 << 3,
        Fade = 1 << 4,
        Cooldown = 1 << 5,
        RepeatInterval = 1 << 6,
        PlayChance = 1 << 7,
        ExclusiveGroup = 1 << 8,
        CompleteOneShotOnStateExit = 1 << 9,
        Events = 1 << 10
    }

    [Flags]
    public enum SanityVolumeAddon
    {
        None = 0,
        WeightCurve = 1 << 0
    }

    [Flags]
    public enum SanityAudioAddon
    {
        None = 0,
        AudioSourceBinding = 1 << 0,
        SpatialBlend = 1 << 1,
        RandomVolume = 1 << 2,
        Pitch = 1 << 3,
        RandomPitch = 1 << 4,
        RandomPosition = 1 << 5,
        LocalPositionOffset = 1 << 6,
        VolumeCurve = 1 << 7,
        PitchCurve = 1 << 8
    }

    [Flags]
    public enum SanityHallucinationAddon
    {
        None = 0,
        AnchorGroup = 1 << 0,
        VerticalOffset = 1 << 1,
        FacePlayer = 1 << 2,
        AlignToGround = 1 << 3,
        KeepAliveOnStateExit = 1 << 4,
        DisappearWhenLookedAt = 1 << 5
    }

    [Serializable]
    public sealed class SanityCurveSettings
    {
        // Kept serialized for backwards compatibility. In the modular UI,
        // the parent add-on flag decides whether the curve is used.
        public bool enabled;
        public SanityCurveInput input = SanityCurveInput.EffectLifetime;
        public SanityCurveBlendMode blendMode = SanityCurveBlendMode.Multiplier;
        public SanityCurveWrapMode wrapMode = SanityCurveWrapMode.Once;
        [Min(0.01f)] public float curveDuration = 1f;
        public AnimationCurve curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        public float Evaluate(float baseValue, float effectElapsed, float stateElapsed, float normalizedSanity)
        {
            if (!enabled || curve == null)
            {
                return baseValue;
            }

            float inputValue;

            switch (input)
            {
                case SanityCurveInput.StateLifetime:
                    inputValue = NormalizeTime(stateElapsed);
                    break;
                case SanityCurveInput.NormalizedSanity:
                    inputValue = Mathf.Clamp01(normalizedSanity);
                    break;
                case SanityCurveInput.InverseNormalizedSanity:
                    inputValue = 1f - Mathf.Clamp01(normalizedSanity);
                    break;
                case SanityCurveInput.LoopTime:
                    inputValue = NormalizeTime(effectElapsed);
                    break;
                default:
                    inputValue = NormalizeTime(effectElapsed);
                    break;
            }

            float curveValue = curve.Evaluate(inputValue);
            switch (blendMode)
            {
                case SanityCurveBlendMode.Absolute:
                    return curveValue;
                case SanityCurveBlendMode.Additive:
                    return baseValue + curveValue;
                default:
                    return baseValue * curveValue;
            }
        }

        private float NormalizeTime(float elapsed)
        {
            float raw = elapsed / Mathf.Max(0.01f, curveDuration);
            switch (wrapMode)
            {
                case SanityCurveWrapMode.Loop:
                    return Mathf.Repeat(raw, 1f);
                case SanityCurveWrapMode.PingPong:
                    return Mathf.PingPong(raw, 1f);
                default:
                    return Mathf.Clamp01(raw);
            }
        }
    }

    [Serializable]
    public class SanityEffectCommonSettings
    {
        public string displayName = "Effect";
        public bool enabled = true;
        public SanityEffectPlaybackMode playbackMode = SanityEffectPlaybackMode.Loop;

        [HideInInspector] public SanityEffectAddon addons = SanityEffectAddon.None;

        [Min(0f)] public float startDelay;
        public bool randomizeStartDelay;
        [Min(0f)] public float minStartDelay;
        [Min(0f)] public float maxStartDelay = 2f;

        [Min(0f)] public float duration;
        public bool randomizeDuration;
        [Min(0f)] public float minDuration = 1f;
        [Min(0f)] public float maxDuration = 5f;

        [Min(0f)] public float fadeIn;
        [Min(0f)] public float fadeOut;
        [Min(0f)] public float cooldown;
        [Min(0f)] public float repeatMinInterval = 5f;
        [Min(0f)] public float repeatMaxInterval = 12f;

        [Range(0f, 1f)] public float playChance = 1f;

        public string exclusiveGroup;
        public int priority;
        public bool completeCurrentOneShotOnStateExit;

        public List<string> onStartEvents = new List<string>();
        public List<string> onCompleteEvents = new List<string>();
        public List<string> onStopEvents = new List<string>();

        public bool HasAddon(SanityEffectAddon addon)
        {
            return (addons & addon) != 0;
        }

        public virtual string EffectiveExclusiveGroup
        {
            get
            {
                return HasAddon(SanityEffectAddon.ExclusiveGroup) && !string.IsNullOrWhiteSpace(exclusiveGroup)
                    ? exclusiveGroup.Trim()
                    : string.Empty;
            }
        }

        public virtual int EffectivePriority
        {
            get { return HasAddon(SanityEffectAddon.ExclusiveGroup) ? priority : 0; }
        }
    }

    [Serializable]
    public sealed class SanityVolumeEffectSettings : SanityEffectCommonSettings
    {
        [HideInInspector] public SanityVolumeAddon volumeAddons = SanityVolumeAddon.None;

        public UnityEngine.Object volumeProfile;
        [Range(0f, 1f)] public float targetWeight = 1f;
        public SanityCurveSettings weightCurve = new SanityCurveSettings();

        public SanityVolumeEffectSettings()
        {
            displayName = "Vision / Post Processing";
            enabled = false;
            playbackMode = SanityEffectPlaybackMode.Loop;
        }

        public bool HasVolumeAddon(SanityVolumeAddon addon)
        {
            return (volumeAddons & addon) != 0;
        }

        // There is only one scene Volume target. Keep this internal exclusivity
        // always active so state transitions cannot fight over the same component.
        public override string EffectiveExclusiveGroup
        {
            get { return "__SanityVisionLayer"; }
        }

        public override int EffectivePriority
        {
            get { return 0; }
        }
    }

    [Serializable]
    public sealed class SanityAudioEffectSettings : SanityEffectCommonSettings
    {
        [HideInInspector] public SanityAudioAddon audioAddons = SanityAudioAddon.None;

        public string audioSourceBindingId;
        public List<AudioClip> clips = new List<AudioClip>();
        [Range(0f, 1f)] public float spatialBlend;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 1f)] public float minVolume = 0.6f;
        [Range(0f, 1f)] public float maxVolume = 1f;
        [Range(-3f, 3f)] public float pitch = 1f;
        [Range(-3f, 3f)] public float minPitch = 0.9f;
        [Range(-3f, 3f)] public float maxPitch = 1.1f;
        [Min(0f)] public float randomPositionRadius = 3f;
        public Vector3 localPositionOffset;
        public SanityCurveSettings volumeCurve = new SanityCurveSettings();
        public SanityCurveSettings pitchCurve = new SanityCurveSettings();

        public bool HasAudioAddon(SanityAudioAddon addon)
        {
            return (audioAddons & addon) != 0;
        }
    }

    [Serializable]
    public sealed class SanityHallucinationEffectSettings : SanityEffectCommonSettings
    {
        [HideInInspector] public SanityHallucinationAddon hallucinationAddons = SanityHallucinationAddon.None;

        public List<GameObject> prefabs = new List<GameObject>();
        public SanityHallucinationSpawnMode spawnMode = SanityHallucinationSpawnMode.AtRandomAnchor;
        public string anchorGroupId;
        [Min(0f)] public float minRadius = 3f;
        [Min(0f)] public float maxRadius = 8f;
        public float verticalOffset;
        public LayerMask groundMask = ~0;
        [Min(0.1f)] public float groundRayHeight = 5f;
        [Min(0.1f)] public float groundRayDistance = 15f;

        [Min(0.1f)] public float instanceLifetime = 5f;

        [Range(1f, 90f)] public float lookAngle = 12f;
        [Min(0f)] public float lookHoldSeconds = 0.1f;
        public bool requireLineOfSight = true;
        public LayerMask lineOfSightMask = ~0;

        public bool HasHallucinationAddon(SanityHallucinationAddon addon)
        {
            return (hallucinationAddons & addon) != 0;
        }
    }

    [Serializable]
    public sealed class SanityAudioSection
    {
        [HideInInspector] public bool enabled;
        public List<SanityAudioEffectSettings> effects = new List<SanityAudioEffectSettings>();
    }

    [Serializable]
    public sealed class SanityHallucinationSection
    {
        [HideInInspector] public bool enabled;
        public List<SanityHallucinationEffectSettings> effects = new List<SanityHallucinationEffectSettings>();
    }

    [CreateAssetMenu(fileName = "SanityEffectsProfile", menuName = "Game/Sanity/Effects/Effects Profile")]
    public sealed class SanityEffectsProfile : ScriptableObject
    {
        public SanityEffectsProfileKind profileKind = SanityEffectsProfileKind.Custom;
        public bool enabled = true;

        [HideInInspector] public SanityProfileAddon profileAddons = SanityProfileAddon.None;

        [Min(0.01f)] public float profileDuration = 5f;
        public List<string> onEnterEvents = new List<string>();
        public List<string> onExitEvents = new List<string>();
        [Min(0f)] public float fullyActiveDelay;
        public List<string> onFullyActiveEvents = new List<string>();

        public SanityVolumeEffectSettings volume = new SanityVolumeEffectSettings();
        public SanityAudioSection audio = new SanityAudioSection();
        public SanityHallucinationSection hallucinations = new SanityHallucinationSection();

        public bool HasProfileAddon(SanityProfileAddon addon)
        {
            return (profileAddons & addon) != 0;
        }
    }
}
