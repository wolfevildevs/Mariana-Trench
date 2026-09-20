using UnityEngine;

namespace Game.Sanity
{
    [CreateAssetMenu(
        fileName = "SanityConfig",
        menuName = "Game/Sanity/Sanity Config")]
    public sealed class SanityConfig : ScriptableObject
    {
        [Header("Sanity Value")]
        [Min(1f)] public float MaxSanity = 100f;

        [Header("Level Thresholds")]
        [Tooltip("At or below this value, the player enters Distorted.")]
        public float DistortedThreshold = 70f;

        [Tooltip("At or below this value, the player enters Panic.")]
        public float PanicThreshold = 35f;

        [Tooltip("At or below this value, the player enters Critical.")]
        public float CriticalThreshold = 10f;

        [Header("Continuous Drain")]
        [Min(0f)] public float DarknessDrainPerSecond = 4f;
        [Min(0f)] public float MonsterGazeDrainPerSecond = 10f;

        [Header("Continuous Recovery")]
        [Min(0f)] public float SafeLightRecoveryPerSecond = 7f;
        [Min(0f)] public float HidingRecoveryPerSecond = 4f;

        [Header("Instant Changes")]
        [Min(0f)] public float HorrorEventDrain = 15f;
        [Min(0f)] public float TalkToDonRecovery = 20f;
        [Min(0f)] public float StoryMilestoneRecovery = 25f;

        [Header("Grace Periods")]
        [Min(0f)] public float DarknessGraceSeconds = 2f;
        [Min(0f)] public float MonsterGazeGraceSeconds = 0.25f;

        [Header("Phobia Attack")]
        [Min(0.1f)] public float PhobiaBuildUpSeconds = 20f;

        [Tooltip("Once the attack starts, entering light cannot cancel it before this duration.")]
        [Min(0f)] public float PhobiaMinimumActiveSeconds = 4f;

        [Tooltip("Safety cap so an attack never remains active forever.")]
        [Min(0.1f)] public float PhobiaMaximumActiveSeconds = 8f;

        [Min(0f)] public float PhobiaRecoverySeconds = 3f;

        [Header("Critical / Death Bridge")]
        [Tooltip("How long the player may remain Critical before the death bridge requests death.")]
        [Min(0f)] public float CriticalDeathDelaySeconds = 8f;

        private void OnValidate()
        {
            MaxSanity = Mathf.Max(1f, MaxSanity);

            CriticalThreshold = Mathf.Clamp(CriticalThreshold, 0f, MaxSanity);
            PanicThreshold = Mathf.Clamp(PanicThreshold, CriticalThreshold, MaxSanity);
            DistortedThreshold = Mathf.Clamp(DistortedThreshold, PanicThreshold, MaxSanity);

            DarknessDrainPerSecond = Mathf.Max(0f, DarknessDrainPerSecond);
            MonsterGazeDrainPerSecond = Mathf.Max(0f, MonsterGazeDrainPerSecond);
            SafeLightRecoveryPerSecond = Mathf.Max(0f, SafeLightRecoveryPerSecond);
            HidingRecoveryPerSecond = Mathf.Max(0f, HidingRecoveryPerSecond);

            HorrorEventDrain = Mathf.Max(0f, HorrorEventDrain);
            TalkToDonRecovery = Mathf.Max(0f, TalkToDonRecovery);
            StoryMilestoneRecovery = Mathf.Max(0f, StoryMilestoneRecovery);

            DarknessGraceSeconds = Mathf.Max(0f, DarknessGraceSeconds);
            MonsterGazeGraceSeconds = Mathf.Max(0f, MonsterGazeGraceSeconds);

            PhobiaBuildUpSeconds = Mathf.Max(0.1f, PhobiaBuildUpSeconds);
            PhobiaMinimumActiveSeconds = Mathf.Max(0f, PhobiaMinimumActiveSeconds);
            PhobiaMaximumActiveSeconds =
                Mathf.Max(PhobiaMinimumActiveSeconds, PhobiaMaximumActiveSeconds);
            PhobiaRecoverySeconds = Mathf.Max(0f, PhobiaRecoverySeconds);

            CriticalDeathDelaySeconds = Mathf.Max(0f, CriticalDeathDelaySeconds);
        }
    }
}
