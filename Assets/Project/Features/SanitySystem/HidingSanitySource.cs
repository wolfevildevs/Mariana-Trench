using UnityEngine;

namespace Game.Sanity
{
    public sealed class HidingSanitySource : SanityInfluenceSource
    {
        private bool _isHiding;

        public override SanityInfluenceType InfluenceType
        {
            get { return SanityInfluenceType.Recovery; }
        }

        public override SanityReason Reason
        {
            get { return SanityReason.Hiding; }
        }

        public override float RatePerSecond
        {
            get
            {
                return controller != null && controller.Config != null
                    ? controller.Config.HidingRecoveryPerSecond
                    : 0f;
            }
        }

        public void SetHiding(bool isHiding)
        {
            _isHiding = isHiding;
        }

        protected override bool EvaluateCondition()
        {
            return _isHiding;
        }

        public override void ResetRuntimeState()
        {
            base.ResetRuntimeState();
            _isHiding = false;
        }
    }
}
