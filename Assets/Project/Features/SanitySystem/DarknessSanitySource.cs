using UnityEngine;

namespace Game.Sanity
{
    public sealed class DarknessSanitySource : SanityInfluenceSource
    {
        [SerializeField] private SanityZoneReceiver zoneReceiver;

        public override SanityInfluenceType InfluenceType
        {
            get { return SanityInfluenceType.Drain; }
        }

        public override SanityReason Reason
        {
            get { return SanityReason.Darkness; }
        }

        public override float RatePerSecond
        {
            get
            {
                return controller != null && controller.Config != null
                    ? controller.Config.DarknessDrainPerSecond
                    : 0f;
            }
        }

        protected override float GraceDuration
        {
            get
            {
                return controller != null && controller.Config != null
                    ? controller.Config.DarknessGraceSeconds
                    : 0f;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            if (zoneReceiver == null)
            {
                zoneReceiver = GetComponentInParent<SanityZoneReceiver>();
            }

            if (zoneReceiver == null)
            {
                LogMissingReference("zoneReceiver");
            }
        }

        protected override bool EvaluateCondition()
        {
            return zoneReceiver != null &&
                   zoneReceiver.IsInEffectiveDarkness;
        }
    }
}
