using UnityEngine;

namespace Game.Sanity
{
    /// <summary>
    /// Public API / facade for the rest of the game.
    /// Other systems should prefer talking to this component instead of
    /// reaching into the internal sanity components directly.
    /// </summary>
    public sealed class SanitySystem : MonoBehaviour
    {
        [SerializeField] private SanityController controller;
        [SerializeField] private SanityZoneReceiver zoneReceiver;
        [SerializeField] private PhobiaController phobiaController;
        [SerializeField] private SanityCriticalDeathBridge deathBridge;
        [SerializeField] private HidingSanitySource hidingSource;
        [SerializeField] private MonsterGazeSanitySource monsterGazeSource;

        public SanityController Controller
        {
            get { return controller; }
        }

        public PhobiaController Phobia
        {
            get { return phobiaController; }
        }

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<SanityController>();
            }

            if (zoneReceiver == null)
            {
                zoneReceiver = GetComponent<SanityZoneReceiver>();
            }

            if (phobiaController == null)
            {
                phobiaController = GetComponent<PhobiaController>();
            }

            if (deathBridge == null)
            {
                deathBridge = GetComponent<SanityCriticalDeathBridge>();
            }

            if (hidingSource == null)
            {
                hidingSource = GetComponent<HidingSanitySource>();
            }

            if (monsterGazeSource == null)
            {
                monsterGazeSource = GetComponent<MonsterGazeSanitySource>();
            }

            if (controller == null)
            {
                Debug.LogError(
                    "SanitySystem: Missing SanityController.",
                    this);
            }

            if (zoneReceiver == null)
            {
                Debug.LogError(
                    "SanitySystem: Missing SanityZoneReceiver.",
                    this);
            }
        }

        public void SetBreathHolding(bool isHoldingBreath)
        {
            if (controller != null)
            {
                controller.SetContinuousDrainPaused(isHoldingBreath);
            }
        }

        public void SetFlashlightSafeLight(bool flashlightIsSafe)
        {
            if (zoneReceiver != null)
            {
                zoneReceiver.SetFlashlightSafe(flashlightIsSafe);
            }
        }

        public void SetHiding(bool isHiding)
        {
            if (hidingSource != null)
            {
                hidingSource.SetHiding(isHiding);
            }
        }

        public void SetMonsterGaze(bool isLookingAtMonster)
        {
            if (monsterGazeSource != null)
            {
                monsterGazeSource.SetExternalGazeState(isLookingAtMonster);
            }
        }

        public void ApplyHorrorEvent()
        {
            if (controller == null || controller.Config == null)
            {
                return;
            }

            controller.ApplyInstantDrain(
                controller.Config.HorrorEventDrain,
                SanityReason.HorrorEvent);
        }

        public void ApplyHorrorEventAmount(float amount)
        {
            if (controller != null)
            {
                controller.ApplyInstantDrain(
                    amount,
                    SanityReason.HorrorEvent);
            }
        }

        public void RecoverFromDonRadio()
        {
            if (controller == null || controller.Config == null)
            {
                return;
            }

            controller.ApplyInstantRecovery(
                controller.Config.TalkToDonRecovery,
                SanityReason.TalkToDon);
        }

        public void ApplyStoryMilestoneRecovery()
        {
            if (controller == null || controller.Config == null)
            {
                return;
            }

            controller.ApplyInstantRecovery(
                controller.Config.StoryMilestoneRecovery,
                SanityReason.StoryMilestone);
        }

        public void ApplyCustomRecovery(float amount)
        {
            if (controller != null)
            {
                controller.ApplyInstantRecovery(
                    amount,
                    SanityReason.Custom);
            }
        }

        public void ApplyCustomDrain(float amount)
        {
            if (controller != null)
            {
                controller.ApplyInstantDrain(
                    amount,
                    SanityReason.Custom);
            }
        }

        /// <summary>
        /// Call this after the real checkpoint/death system respawns the player.
        /// Sanity returns to full and all temporary runtime states are cleared.
        /// </summary>
        public void ResetAfterCheckpointRespawn()
        {
            if (zoneReceiver != null)
            {
                zoneReceiver.ClearRuntimeState();
            }

            if (hidingSource != null)
            {
                hidingSource.SetHiding(false);
            }

            if (phobiaController != null)
            {
                phobiaController.ResetPhobia();
            }

            if (deathBridge != null)
            {
                deathBridge.ResetDeathTimer();
            }

            if (controller != null)
            {
                controller.ResetToFull();
            }
        }
    }
}
