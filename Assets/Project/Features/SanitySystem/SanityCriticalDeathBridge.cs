using UnityEngine;
using UnityEngine.Events;

namespace Game.Sanity
{
    public sealed class SanityCriticalDeathBridge : MonoBehaviour
    {
        [SerializeField] private SanityController sanityController;

        [Header("Death System Hook")]
        [Tooltip("Connect this to your real Death/Retry system in the Inspector.")]
        [SerializeField] private UnityEvent onDeathRequested;

        private float _criticalTimer;
        private bool _deathRequested;

        public float CriticalTime
        {
            get { return _criticalTimer; }
        }

        public bool DeathWasRequested
        {
            get { return _deathRequested; }
        }

        public float CriticalProgress
        {
            get
            {
                if (sanityController == null ||
                    sanityController.Config == null)
                {
                    return 0f;
                }

                float delay =
                    sanityController.Config.CriticalDeathDelaySeconds;

                if (delay <= 0f)
                {
                    return sanityController.CurrentLevel ==
                           SanityLevel.Critical ? 1f : 0f;
                }

                return Mathf.Clamp01(_criticalTimer / delay);
            }
        }

        private void Awake()
        {
            if (sanityController == null)
            {
                sanityController = GetComponentInParent<SanityController>();
            }

            if (sanityController == null)
            {
                Debug.LogError(
                    "SanityCriticalDeathBridge: Missing SanityController.",
                    this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (sanityController == null ||
                sanityController.Config == null ||
                _deathRequested)
            {
                return;
            }

            if (sanityController.CurrentLevel != SanityLevel.Critical)
            {
                _criticalTimer = 0f;
                return;
            }

            _criticalTimer += Time.deltaTime;

            if (_criticalTimer >=
                sanityController.Config.CriticalDeathDelaySeconds)
            {
                _deathRequested = true;
                onDeathRequested?.Invoke();
            }
        }

        public void ResetDeathTimer()
        {
            _criticalTimer = 0f;
            _deathRequested = false;
        }
    }
}
