using UnityEngine;

namespace Game.Sanity
{
    public sealed class MonsterGazeSanitySource : SanityInfluenceSource
    {
        [Header("Detection")]
        [SerializeField] private bool useRaycastDetection = true;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private LayerMask gazeBlockingMask = ~0;
        [SerializeField, Min(0.1f)] private float maxDistance = 40f;

        private bool _externalGazeState;

        public override SanityInfluenceType InfluenceType
        {
            get { return SanityInfluenceType.Drain; }
        }

        public override SanityReason Reason
        {
            get { return SanityReason.MonsterGaze; }
        }

        public override float RatePerSecond
        {
            get
            {
                return controller != null && controller.Config != null
                    ? controller.Config.MonsterGazeDrainPerSecond
                    : 0f;
            }
        }

        protected override float GraceDuration
        {
            get
            {
                return controller != null && controller.Config != null
                    ? controller.Config.MonsterGazeGraceSeconds
                    : 0f;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }

            if (useRaycastDetection && viewCamera == null)
            {
                LogMissingReference("viewCamera");
            }
        }

        protected override bool EvaluateCondition()
        {
            if (!useRaycastDetection)
            {
                return _externalGazeState;
            }

            if (viewCamera == null)
            {
                return false;
            }

            Ray ray = new Ray(
                viewCamera.transform.position,
                viewCamera.transform.forward);

            RaycastHit hit;

            if (!Physics.Raycast(
                    ray,
                    out hit,
                    maxDistance,
                    gazeBlockingMask,
                    QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            return hit.collider.GetComponentInParent<SanityMonsterTarget>() != null;
        }

        public void SetExternalGazeState(bool isLookingAtMonster)
        {
            _externalGazeState = isLookingAtMonster;
        }

        public void SetUseRaycastDetection(bool useRaycast)
        {
            useRaycastDetection = useRaycast;
        }
    }
}
