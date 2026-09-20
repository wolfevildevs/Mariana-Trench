using UnityEngine;
using MoreMountains.Feedbacks;

namespace Game.Sanity
{
    /// <summary>
    /// The ONLY script in the core package that depends on More Mountains FEEL.
    /// If FEEL is missing or its namespace/API changes, errors should be isolated here.
    /// </summary>
    public sealed class SanityFeelFeedbacks : MonoBehaviour
    {
        [SerializeField] private SanityController sanityController;
        [SerializeField] private PhobiaController phobiaController;

        [Header("Sanity Level Feedbacks")]
        [Tooltip("Usually a looping distortion/whisper feedback.")]
        [SerializeField] private MMF_Player distortedFeedback;

        [Tooltip("Usually stronger distortion, breathing, camera effects, etc.")]
        [SerializeField] private MMF_Player panicFeedback;

        [Tooltip("Usually the strongest looping state feedback.")]
        [SerializeField] private MMF_Player criticalFeedback;

        [Header("One Shot Feedbacks")]
        [SerializeField] private MMF_Player returnedToStableFeedback;
        [SerializeField] private MMF_Player instantDrainFeedback;
        [SerializeField] private MMF_Player instantRecoveryFeedback;

        [Header("Phobia")]
        [Tooltip("Can contain headache audio, camera shake, vignette, blur, etc.")]
        [SerializeField] private MMF_Player phobiaAttackFeedback;

        [Tooltip("Optional feedback when the phobia attack leaves Active state.")]
        [SerializeField] private MMF_Player phobiaRecoveryFeedback;

        private void Awake()
        {
            if (sanityController == null)
            {
                sanityController = GetComponentInParent<SanityController>();
            }

            if (phobiaController == null)
            {
                phobiaController = GetComponentInParent<PhobiaController>();
            }
        }

        private void OnEnable()
        {
            if (sanityController != null)
            {
                sanityController.LevelChanged += HandleLevelChanged;
                sanityController.InstantChangeApplied += HandleInstantChange;
            }

            if (phobiaController != null)
            {
                phobiaController.PhobiaAttackStarted += HandlePhobiaStarted;
                phobiaController.PhobiaAttackEnded += HandlePhobiaEnded;
            }
        }

        private void Start()
        {
            if (sanityController != null)
            {
                ApplyLevelFeedback(sanityController.CurrentLevel, false);
            }
        }

        private void OnDisable()
        {
            if (sanityController != null)
            {
                sanityController.LevelChanged -= HandleLevelChanged;
                sanityController.InstantChangeApplied -= HandleInstantChange;
            }

            if (phobiaController != null)
            {
                phobiaController.PhobiaAttackStarted -= HandlePhobiaStarted;
                phobiaController.PhobiaAttackEnded -= HandlePhobiaEnded;
            }

            StopAllLevelFeedbacks();
            StopPlayer(phobiaAttackFeedback);
        }

        private void HandleLevelChanged(
            SanityLevel previous,
            SanityLevel current)
        {
            if (previous == current)
            {
                ApplyLevelFeedback(current, false);
                return;
            }

            bool returnedToStable =
                current == SanityLevel.Stable &&
                previous != SanityLevel.Stable;

            ApplyLevelFeedback(current, returnedToStable);
        }

        private void ApplyLevelFeedback(
            SanityLevel level,
            bool playStableOneShot)
        {
            StopAllLevelFeedbacks();

            switch (level)
            {
                case SanityLevel.Stable:
                    if (playStableOneShot)
                    {
                        PlayPlayer(returnedToStableFeedback);
                    }
                    break;

                case SanityLevel.Distorted:
                    PlayPlayer(distortedFeedback);
                    break;

                case SanityLevel.Panic:
                    PlayPlayer(panicFeedback);
                    break;

                case SanityLevel.Critical:
                    PlayPlayer(criticalFeedback);
                    break;
            }
        }

        private void HandleInstantChange(
            SanityReason reason,
            float signedAmount)
        {
            if (signedAmount < 0f)
            {
                PlayPlayer(instantDrainFeedback);
            }
            else if (signedAmount > 0f)
            {
                PlayPlayer(instantRecoveryFeedback);
            }
        }

        private void HandlePhobiaStarted()
        {
            StopPlayer(phobiaRecoveryFeedback);
            PlayPlayer(phobiaAttackFeedback);
        }

        private void HandlePhobiaEnded()
        {
            StopPlayer(phobiaAttackFeedback);
            PlayPlayer(phobiaRecoveryFeedback);
        }

        private void StopAllLevelFeedbacks()
        {
            StopPlayer(distortedFeedback);
            StopPlayer(panicFeedback);
            StopPlayer(criticalFeedback);
        }

        private static void PlayPlayer(MMF_Player player)
        {
            if (player != null)
            {
                player.PlayFeedbacks();
            }
        }

        private static void StopPlayer(MMF_Player player)
        {
            if (player != null)
            {
                player.StopFeedbacks(true);
            }
        }
    }
}
