using UnityEngine;

namespace Game.Sanity
{
    public sealed class SafeLightSanitySource : SanityInfluenceSource
    {
        [SerializeField] private SanityZoneReceiver zoneReceiver;

        public override SanityInfluenceType InfluenceType
        {
            get { return SanityInfluenceType.Recovery; }
        }

        public override SanityReason Reason
        {
            get { return SanityReason.SafeLight; }
        }

        public override float RatePerSecond
        {
            get
            {
                return controller != null && controller.Config != null
                    ? controller.Config.SafeLightRecoveryPerSecond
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
                   zoneReceiver.IsInEffectiveSafeLight;
        }
    }
}
