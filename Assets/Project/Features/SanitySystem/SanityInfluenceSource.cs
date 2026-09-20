using UnityEngine;

namespace Game.Sanity
{
    public abstract class SanityInfluenceSource : MonoBehaviour
    {
        [SerializeField] protected SanityController controller;

        private float _activeTime;

        public abstract SanityInfluenceType InfluenceType { get; }
        public abstract SanityReason Reason { get; }
        public abstract float RatePerSecond { get; }

        protected virtual float GraceDuration
        {
            get { return 0f; }
        }

        public bool ConditionIsActive { get; private set; }

        public bool IsEffective
        {
            get
            {
                return ConditionIsActive &&
                       _activeTime >= Mathf.Max(0f, GraceDuration) &&
                       RatePerSecond > 0f;
            }
        }

        protected abstract bool EvaluateCondition();

        protected virtual void Awake()
        {
            if (controller == null)
            {
                controller = GetComponentInParent<SanityController>();
            }
        }

        protected virtual void OnEnable()
        {
            if (controller == null)
            {
                controller = GetComponentInParent<SanityController>();
            }

            if (controller != null)
            {
                controller.RegisterSource(this);
            }
        }

        protected virtual void OnDisable()
        {
            if (controller != null)
            {
                controller.UnregisterSource(this);
            }

            ResetRuntimeState();
        }

        internal void TickSource(float deltaTime, bool pauseTimer)
        {
            ConditionIsActive = EvaluateCondition();

            if (!ConditionIsActive)
            {
                _activeTime = 0f;
                return;
            }

            if (!pauseTimer)
            {
                _activeTime += deltaTime;
            }
        }

        public virtual void ResetRuntimeState()
        {
            _activeTime = 0f;
            ConditionIsActive = false;
        }

        protected void LogMissingReference(string fieldName)
        {
            Debug.LogError(
                name + ": Missing required reference '" + fieldName + "' on " +
                GetType().Name + ".",
                this);
        }
    }
}
