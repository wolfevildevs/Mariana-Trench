using System;
using UnityEngine;

namespace Game.Sanity
{
    public sealed class PhobiaController : MonoBehaviour
    {
        [SerializeField] private SanityController sanityController;
        [SerializeField] private SanityZoneReceiver zoneReceiver;

        private PhobiaState _state = PhobiaState.None;
        private float _stateTimer;
        private float _buildUpTimer;

        public event Action<PhobiaState, PhobiaState> StateChanged;
        public event Action PhobiaAttackStarted;
        public event Action PhobiaAttackEnded;

        public PhobiaState CurrentState
        {
            get { return _state; }
        }

        public float BuildUpProgress
        {
            get
            {
                if (sanityController == null ||
                    sanityController.Config == null ||
                    sanityController.Config.PhobiaBuildUpSeconds <= 0f)
                {
                    return 0f;
                }

                return Mathf.Clamp01(
                    _buildUpTimer /
                    sanityController.Config.PhobiaBuildUpSeconds);
            }
        }

        private void Awake()
        {
            if (sanityController == null)
            {
                sanityController = GetComponentInParent<SanityController>();
            }

            if (zoneReceiver == null)
            {
                zoneReceiver = GetComponentInParent<SanityZoneReceiver>();
            }

            if (sanityController == null)
            {
                Debug.LogError(
                    "PhobiaController: Missing SanityController.",
                    this);
                enabled = false;
                return;
            }

            if (zoneReceiver == null)
            {
                Debug.LogError(
                    "PhobiaController: Missing SanityZoneReceiver.",
                    this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (sanityController == null ||
                sanityController.Config == null ||
                zoneReceiver == null)
            {
                return;
            }

            SanityConfig config = sanityController.Config;
            bool inDarkness = zoneReceiver.IsInEffectiveDarkness;
            bool buildUpPaused = sanityController.IsContinuousDrainPaused;

            switch (_state)
            {
                case PhobiaState.None:
                    if (inDarkness)
                    {
                        ChangeState(PhobiaState.BuildingUp);
                    }
                    break;

                case PhobiaState.BuildingUp:
                    if (!inDarkness)
                    {
                        _buildUpTimer = 0f;
                        ChangeState(PhobiaState.None);
                        break;
                    }

                    if (!buildUpPaused)
                    {
                        _buildUpTimer += Time.deltaTime;
                    }

                    if (_buildUpTimer >= config.PhobiaBuildUpSeconds)
                    {
                        _buildUpTimer = 0f;
                        ChangeState(PhobiaState.Active);
                    }
                    break;

                case PhobiaState.Active:
                    _stateTimer += Time.deltaTime;

                    bool minimumTimeReached =
                        _stateTimer >= config.PhobiaMinimumActiveSeconds;

                    bool maximumTimeReached =
                        _stateTimer >= config.PhobiaMaximumActiveSeconds;

                    if (maximumTimeReached ||
                        (minimumTimeReached && !inDarkness))
                    {
                        ChangeState(PhobiaState.Recovering);
                    }
                    break;

                case PhobiaState.Recovering:
                    _stateTimer += Time.deltaTime;

                    if (_stateTimer >= config.PhobiaRecoverySeconds)
                    {
                        ChangeState(PhobiaState.None);
                    }
                    break;
            }
        }

        public void ResetPhobia()
        {
            bool wasAttackActive =
                _state == PhobiaState.Active ||
                _state == PhobiaState.Recovering;

            PhobiaState previous = _state;

            _state = PhobiaState.None;
            _stateTimer = 0f;
            _buildUpTimer = 0f;

            if (previous != _state)
            {
                StateChanged?.Invoke(previous, _state);
            }

            if (wasAttackActive)
            {
                PhobiaAttackEnded?.Invoke();
            }
        }

        private void ChangeState(PhobiaState newState)
        {
            if (_state == newState)
            {
                return;
            }

            PhobiaState previous = _state;
            bool attackWasActive = previous == PhobiaState.Active;
            bool attackIsActive = newState == PhobiaState.Active;

            _state = newState;
            _stateTimer = 0f;

            StateChanged?.Invoke(previous, _state);

            if (!attackWasActive && attackIsActive)
            {
                PhobiaAttackStarted?.Invoke();
            }

            if (attackWasActive && !attackIsActive)
            {
                PhobiaAttackEnded?.Invoke();
            }
        }
    }
}
