using System;

namespace Game.Sanity
{
    public enum SanityLevel
    {
        Stable,
        Distorted,
        Panic,
        Critical
    }

    public enum PhobiaState
    {
        None,
        BuildingUp,
        Active,
        Recovering
    }

    public enum SanityInfluenceType
    {
        Drain,
        Recovery
    }

    public enum SanityReason
    {
        None,
        Darkness,
        MonsterGaze,
        HorrorEvent,
        SafeLight,
        Hiding,
        TalkToDon,
        StoryMilestone,
        Custom
    }
}
