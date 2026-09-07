using System;
using UnityEngine;

namespace Project.Features.InteractionSystem
{
    /// <summary>
    /// Bidirectional animation-driven manipulator for objects that have
    /// two stable states, such as doors, windows, drawers, cabinets, etc.
    ///
    /// Stable flow:
    ///
    /// Start/Closed
    ///     -> Forward sequence
    ///     -> End/Open
    ///
    /// End/Open
    ///     -> Backward sequence
    ///     -> Start/Closed
    ///
    /// If the player releases the interaction button before completion,
    /// the current part can play a direction-specific cancel animation
    /// that returns the object to the stable state from which the current
    /// interaction started.
    /// </summary>
    public class ToggleAnimationManipulator :
        Manipulator,
        IInteractionCancelable
    {
        public enum MouseInputMode
        {
            Horizontal,
            Vertical,
            Magnitude
        }

        public enum InitialState
        {
            Start,
            End
        }

        [Serializable]
        public class AnimationPart
        {
            [Header("Forward / Start -> End")]
            [Tooltip(
                "Animator state used for this part while moving " +
                "from Start/Closed toward End/Open."
            )]
            public string forwardAnimationName;

            [Tooltip(
                "Animator state played if E is released while this " +
                "forward part is current. It should return the object " +
                "to the Start/Closed stable state."
            )]
            public string forwardCancelAnimationName;

            [Header("Backward / End -> Start")]
            [Tooltip(
                "Animator state used for this part while moving " +
                "from End/Open toward Start/Closed."
            )]
            public string backwardAnimationName;

            [Tooltip(
                "Animator state played if E is released while this " +
                "backward part is current. It should return the object " +
                "to the End/Open stable state."
            )]
            public string backwardCancelAnimationName;
        }

        [Header("Animator")]
        [SerializeField] private Animator animator;
        [SerializeField] private int layerIndex;

        [Header("Stable State")]
        [Tooltip(
            "The stable state this object starts in when play begins."
        )]
        [SerializeField] private InitialState initialState =
            InitialState.Start;

        [Header("Animation Sequence")]
        [SerializeField, Min(1)] private int partCount = 1;

        [SerializeField] private AnimationPart[] parts =
            new AnimationPart[1];

        [Header("Mouse Control")]
        [SerializeField] private MouseInputMode mouseInputMode =
            MouseInputMode.Magnitude;

        [Tooltip("Mouse input multiplier.")]
        [SerializeField, Min(0.0001f)] private float sensitivity =
            0.01f;

        [Tooltip(
            "Input required to trigger one animation part."
        )]
        [SerializeField, Min(0.0001f)] private float inputPerPart =
            1f;

        [SerializeField] private bool invertDirection;

        [Tooltip(
            "When using Horizontal or Vertical input, require the " +
            "opposite mouse direction while moving from End/Open " +
            "back toward Start/Closed."
        )]
        [SerializeField] private bool reverseInputWhenMovingBackward =
            true;

        [Header("Part Cooldown")]
        [Tooltip(
            "Delay after a part finishes before the next part " +
            "can accept input."
        )]
        [SerializeField, Min(0f)] private float partCooldown =
            1f;

        [Header("Cancel On Release")]
        [Tooltip(
            "Play the direction-specific cancel animation for the " +
            "current part when the player explicitly releases E " +
            "before completion."
        )]
        [SerializeField] private bool enableCancelOnRelease = true;

        [Tooltip(
            "Optional fixed-time blend into the cancel state. " +
            "Set to 0 for an immediate Animator.Play."
        )]
        [SerializeField, Min(0f)]
        private float cancelTransitionDuration = 0f;

        // ---------------------------------------------------------
        // Sequence runtime
        // ---------------------------------------------------------

        private int currentPartIndex;

        private float accumulatedInput;
        private float cooldownTimer;

        private bool partPlaying;
        private bool waitingForFreshInput;

        private int currentStateHash;

        private bool progressLoopWarningShown;

        // ---------------------------------------------------------
        // Stable state / direction
        // ---------------------------------------------------------

        // False = Start/Closed.
        // True  = End/Open.
        private bool isAtEnd;

        // True  = Start -> End.
        // False = End -> Start.
        private bool movingForward = true;

        // Stable side from which this interaction started.
        // Reset/Cancel always returns to this side.
        private bool interactionStartAtEnd;

        // ---------------------------------------------------------
        // Cancel runtime
        // ---------------------------------------------------------

        private bool cancelPlaying;
        private bool cancelComplete;

        private int cancelStateHash;
        private int cancelPartIndex = -1;

        private bool cancelDirectionWasForward;
        private bool cancelLoopWarningShown;

        // ---------------------------------------------------------
        // Animator runtime
        // ---------------------------------------------------------

        private float originalAnimatorSpeed = 1f;
        private bool animatorSpeedCaptured;

        // ---------------------------------------------------------
        // Public state
        // ---------------------------------------------------------

        public bool IsAtEnd => isAtEnd;

        public bool IsAtStart => !isAtEnd;

        public bool IsMovingForward => movingForward;

        public bool CanCancelOnRelease =>
            enableCancelOnRelease &&
            TryGetCurrentCancelAnimationName(
                currentPartIndex,
                movingForward,
                out _
            );

        public bool IsCancelComplete => cancelComplete;

        // ---------------------------------------------------------
        // Unity lifecycle
        // ---------------------------------------------------------

        private void Awake()
        {
            CaptureAnimatorSpeed();
            EnsurePartArray();

            ValidateValues();

            isAtEnd =
                initialState == InitialState.End;
        }

        private void Start()
        {
            PauseAtStablePose();
        }

        private void OnValidate()
        {
            ValidateValues();
            EnsurePartArray();
        }

        private void OnDisable()
        {
            if (animator != null &&
                animatorSpeedCaptured)
            {
                animator.speed =
                    originalAnimatorSpeed;
            }
        }

        // ---------------------------------------------------------
        // Manipulator lifecycle
        // ---------------------------------------------------------

        public override void Begin()
        {
            base.Begin();

            CaptureAnimatorSpeed();

            interactionStartAtEnd = isAtEnd;

            // If currently at Start, move forward toward End.
            // If currently at End, move backward toward Start.
            movingForward = !isAtEnd;

            currentPartIndex =
                movingForward
                    ? 0
                    : partCount - 1;

            accumulatedInput = 0f;
            cooldownTimer = 0f;

            partPlaying = false;
            waitingForFreshInput = false;

            progressLoopWarningShown = false;

            cancelPlaying = false;
            cancelComplete = false;

            cancelPartIndex = -1;
            cancelLoopWarningShown = false;

            IsComplete = false;

            PauseAtCurrentPartStart();
        }

        public override void Manipulate(
            Vector2 mousePosition,
            Vector2 mouseDelta)
        {
            if (IsComplete)
                return;

            if (!HasValidAnimator())
            {
                Debug.LogError(
                    $"ToggleAnimationManipulator on " +
                    $"'{gameObject.name}' requires an active Animator.",
                    this
                );

                IsComplete = true;
                return;
            }

            // Wait for current part to finish.
            if (partPlaying)
            {
                UpdateCurrentPart();
                return;
            }

            // Cooldown between parts.
            if (cooldownTimer > 0f)
            {
                cooldownTimer -=
                    Time.deltaTime;

                if (cooldownTimer <= 0f)
                {
                    cooldownTimer = 0f;
                    waitingForFreshInput = true;
                    accumulatedInput = 0f;
                }

                return;
            }

            // Require genuinely fresh mouse input after cooldown.
            if (waitingForFreshInput)
            {
                if (mouseDelta.sqrMagnitude <=
                    0.000001f)
                {
                    return;
                }

                waitingForFreshInput = false;
                accumulatedInput = 0f;
            }

            float input =
                GetMouseInput(
                    mouseDelta
                );

            if (mouseInputMode !=
                MouseInputMode.Magnitude)
            {
                if (invertDirection)
                    input = -input;

                if (!movingForward &&
                    reverseInputWhenMovingBackward)
                {
                    input = -input;
                }

                if (input <= 0f)
                    return;
            }
            else
            {
                // Magnitude has no direction.
                input =
                    Mathf.Abs(
                        input
                    );
            }

            accumulatedInput +=
                input *
                sensitivity;

            if (accumulatedInput <
                inputPerPart)
            {
                return;
            }

            accumulatedInput = 0f;

            PlayCurrentPart();
        }

        public override void ResetManipulation()
        {
            accumulatedInput = 0f;
            cooldownTimer = 0f;

            partPlaying = false;
            waitingForFreshInput = false;

            progressLoopWarningShown = false;

            cancelPlaying = false;
            cancelComplete = false;

            cancelPartIndex = -1;
            cancelLoopWarningShown = false;

            IsComplete = false;

            // Restore the stable side from which the current
            // interaction began.
            isAtEnd = interactionStartAtEnd;

            movingForward = !isAtEnd;

            currentPartIndex =
                movingForward
                    ? 0
                    : partCount - 1;

            PauseAtStablePose();
        }

        public override void End()
        {
            partPlaying = false;

            if (animator != null)
            {
                animator.speed = 0f;
            }
        }

        // ---------------------------------------------------------
        // Cancel lifecycle
        // ---------------------------------------------------------

        public void BeginCancel()
        {
            cancelPlaying = false;
            cancelComplete = false;

            cancelPartIndex = -1;
            cancelLoopWarningShown = false;

            if (!enableCancelOnRelease)
            {
                cancelComplete = true;
                return;
            }

            if (!HasValidAnimator())
            {
                cancelComplete = true;
                return;
            }

            if (!TryGetCurrentCancelAnimationName(
                    currentPartIndex,
                    movingForward,
                    out string cancelAnimation))
            {
                // No dedicated cancel for this direction/part.
                // CancellingState will finish and ResetManipulation()
                // will restore the stable start side.
                cancelComplete = true;
                return;
            }

            CaptureAnimatorSpeed();

            cancelPartIndex =
                currentPartIndex;

            cancelDirectionWasForward =
                movingForward;

            cancelStateHash =
                Animator.StringToHash(
                    cancelAnimation
                );

            if (!animator.HasState(
                    layerIndex,
                    cancelStateHash))
            {
                Debug.LogError(
                    $"ToggleAnimationManipulator on " +
                    $"'{gameObject.name}' could not find " +
                    $"Cancel Animator State '{cancelAnimation}' " +
                    $"for Part {cancelPartIndex + 1} " +
                    $"({GetDirectionLabel(cancelDirectionWasForward)}) " +
                    $"on layer {layerIndex}.",
                    this
                );

                cancelComplete = true;
                return;
            }

            if (cancelTransitionDuration > 0f)
            {
                animator.CrossFadeInFixedTime(
                    cancelAnimation,
                    cancelTransitionDuration,
                    layerIndex,
                    0f
                );
            }
            else
            {
                animator.Play(
                    cancelAnimation,
                    layerIndex,
                    0f
                );
            }

            animator.speed =
                animatorSpeedCaptured
                    ? originalAnimatorSpeed
                    : 1f;

            animator.Update(0f);

            cancelPlaying = true;
        }

        public void UpdateCancel()
        {
            if (cancelComplete)
                return;

            if (!cancelPlaying)
            {
                cancelComplete = true;
                return;
            }

            if (!HasValidAnimator())
            {
                cancelPlaying = false;
                cancelComplete = true;
                return;
            }

            AnimatorStateInfo stateInfo =
                animator.GetCurrentAnimatorStateInfo(
                    layerIndex
                );

            bool correctState =
                stateInfo.shortNameHash ==
                cancelStateHash ||
                stateInfo.fullPathHash ==
                cancelStateHash;

            // When CrossFade is used, the cancel state may not
            // become current immediately.
            if (!correctState)
                return;

            // A cancel clip should normally be Non-Looping.
            // If Loop Time was left on accidentally, warn once
            // but still finish after the first cycle.
            if (stateInfo.loop &&
                !cancelLoopWarningShown)
            {
                cancelLoopWarningShown = true;

                Debug.LogWarning(
                    $"Cancel animation for Part " +
                    $"{cancelPartIndex + 1} " +
                    $"({GetDirectionLabel(cancelDirectionWasForward)}) " +
                    $"is Looping. It will be stopped after " +
                    $"the first cycle.",
                    this
                );
            }

            if (stateInfo.normalizedTime < 1f)
                return;

            animator.speed = 0f;

            cancelPlaying = false;
            cancelComplete = true;
        }

        // ---------------------------------------------------------
        // Progress sequence
        // ---------------------------------------------------------

        private void PlayCurrentPart()
        {
            if (!TryGetCurrentProgressAnimationName(
                    currentPartIndex,
                    movingForward,
                    out string animationName))
            {
                LogMissingProgressAnimation(
                    currentPartIndex,
                    movingForward
                );

                return;
            }

            currentStateHash =
                Animator.StringToHash(
                    animationName
                );

            if (!animator.HasState(
                    layerIndex,
                    currentStateHash))
            {
                Debug.LogError(
                    $"ToggleAnimationManipulator on " +
                    $"'{gameObject.name}' could not find " +
                    $"Animator State '{animationName}' " +
                    $"for Part {currentPartIndex + 1} " +
                    $"({GetDirectionLabel(movingForward)}) " +
                    $"on layer {layerIndex}.",
                    this
                );

                return;
            }

            animator.Play(
                animationName,
                layerIndex,
                0f
            );

            animator.speed =
                animatorSpeedCaptured
                    ? originalAnimatorSpeed
                    : 1f;

            animator.Update(0f);

            progressLoopWarningShown = false;
            partPlaying = true;
        }

        private void UpdateCurrentPart()
        {
            AnimatorStateInfo stateInfo =
                animator.GetCurrentAnimatorStateInfo(
                    layerIndex
                );

            bool correctState =
                stateInfo.shortNameHash ==
                currentStateHash ||
                stateInfo.fullPathHash ==
                currentStateHash;

            if (!correctState)
                return;

            // Progress clips should also be Non-Looping.
            // Do not trap the interaction if one was configured
            // as looping by mistake.
            if (stateInfo.loop &&
                !progressLoopWarningShown)
            {
                progressLoopWarningShown = true;

                Debug.LogWarning(
                    $"Progress animation for Part " +
                    $"{currentPartIndex + 1} " +
                    $"({GetDirectionLabel(movingForward)}) " +
                    $"is Looping. It will be treated as complete " +
                    $"after the first cycle.",
                    this
                );
            }

            if (stateInfo.normalizedTime < 1f)
                return;

            animator.speed = 0f;

            partPlaying = false;

            currentPartIndex +=
                movingForward
                    ? 1
                    : -1;

            bool sequenceFinished =
                movingForward
                    ? currentPartIndex >= partCount
                    : currentPartIndex < 0;

            if (sequenceFinished)
            {
                // Commit the new stable state only after the entire
                // directional sequence completed successfully.
                isAtEnd = movingForward;

                IsComplete = true;
                return;
            }

            accumulatedInput = 0f;

            cooldownTimer =
                partCooldown;

            waitingForFreshInput = true;
        }

        // ---------------------------------------------------------
        // Stable / start poses
        // ---------------------------------------------------------

        private void PauseAtCurrentPartStart()
        {
            if (!HasValidAnimator())
                return;

            if (!TryGetCurrentProgressAnimationName(
                    currentPartIndex,
                    movingForward,
                    out string animationName))
            {
                LogMissingProgressAnimation(
                    currentPartIndex,
                    movingForward
                );

                return;
            }

            PlayAndPauseAtStart(
                animationName,
                currentPartIndex,
                movingForward
            );
        }

        private void PauseAtStablePose()
        {
            if (!HasValidAnimator())
                return;

            bool stableDirection =
                !isAtEnd;

            int stablePartIndex =
                isAtEnd
                    ? partCount - 1
                    : 0;

            if (!TryGetCurrentProgressAnimationName(
                    stablePartIndex,
                    stableDirection,
                    out string animationName))
            {
                // Do not log on Start/Reset for a missing opposite
                // direction unless that direction is actually needed.
                return;
            }

            PlayAndPauseAtStart(
                animationName,
                stablePartIndex,
                stableDirection
            );
        }

        private void PlayAndPauseAtStart(
            string animationName,
            int partIndex,
            bool forward)
        {
            int stateHash =
                Animator.StringToHash(
                    animationName
                );

            if (!animator.HasState(
                    layerIndex,
                    stateHash))
            {
                Debug.LogError(
                    $"ToggleAnimationManipulator on " +
                    $"'{gameObject.name}' could not find " +
                    $"Animator State '{animationName}' " +
                    $"for Part {partIndex + 1} " +
                    $"({GetDirectionLabel(forward)}) " +
                    $"on layer {layerIndex}.",
                    this
                );

                return;
            }

            animator.Play(
                animationName,
                layerIndex,
                0f
            );

            animator.speed = 0f;

            animator.Update(0f);
        }

        // ---------------------------------------------------------
        // Animation selection
        // ---------------------------------------------------------

        private bool TryGetCurrentProgressAnimationName(
            int partIndex,
            bool forward,
            out string animationName)
        {
            animationName = null;

            if (!IsPartIndexValid(partIndex))
                return false;

            AnimationPart part =
                parts[partIndex];

            string configuredName =
                forward
                    ? part.forwardAnimationName
                    : part.backwardAnimationName;

            if (string.IsNullOrWhiteSpace(
                    configuredName))
            {
                return false;
            }

            animationName =
                configuredName;

            return true;
        }

        private bool TryGetCurrentCancelAnimationName(
            int partIndex,
            bool forward,
            out string animationName)
        {
            animationName = null;

            if (!IsPartIndexValid(partIndex))
                return false;

            AnimationPart part =
                parts[partIndex];

            string configuredName =
                forward
                    ? part.forwardCancelAnimationName
                    : part.backwardCancelAnimationName;

            if (string.IsNullOrWhiteSpace(
                    configuredName))
            {
                return false;
            }

            animationName =
                configuredName;

            return true;
        }

        // ---------------------------------------------------------
        // Mouse input
        // ---------------------------------------------------------

        private float GetMouseInput(
            Vector2 mouseDelta)
        {
            switch (mouseInputMode)
            {
                case MouseInputMode.Horizontal:
                    return mouseDelta.x;

                case MouseInputMode.Vertical:
                    return mouseDelta.y;

                case MouseInputMode.Magnitude:
                    return mouseDelta.magnitude;

                default:
                    return mouseDelta.magnitude;
            }
        }

        // ---------------------------------------------------------
        // Validation / helpers
        // ---------------------------------------------------------

        private bool HasValidAnimator()
        {
            return
                animator != null &&
                animator.isActiveAndEnabled;
        }

        private bool IsPartIndexValid(
            int index)
        {
            return
                index >= 0 &&
                index < partCount &&
                parts != null &&
                index < parts.Length &&
                parts[index] != null;
        }

        private void EnsurePartArray()
        {
            partCount =
                Mathf.Max(
                    1,
                    partCount
                );

            if (parts == null)
            {
                parts =
                    Array.Empty<AnimationPart>();
            }

            if (parts.Length !=
                partCount)
            {
                Array.Resize(
                    ref parts,
                    partCount
                );
            }

            for (int i = 0;
                 i < parts.Length;
                 i++)
            {
                if (parts[i] == null)
                {
                    parts[i] =
                        new AnimationPart();
                }
            }
        }

        private void ValidateValues()
        {
            partCount =
                Mathf.Max(
                    1,
                    partCount
                );

            sensitivity =
                Mathf.Max(
                    0.0001f,
                    sensitivity
                );

            inputPerPart =
                Mathf.Max(
                    0.0001f,
                    inputPerPart
                );

            partCooldown =
                Mathf.Max(
                    0f,
                    partCooldown
                );

            cancelTransitionDuration =
                Mathf.Max(
                    0f,
                    cancelTransitionDuration
                );
        }

        private void CaptureAnimatorSpeed()
        {
            if (animator == null)
                return;

            if (animatorSpeedCaptured)
                return;

            originalAnimatorSpeed =
                animator.speed;

            animatorSpeedCaptured = true;
        }

        private void LogMissingProgressAnimation(
            int partIndex,
            bool forward)
        {
            if (!IsPartIndexValid(
                    partIndex))
            {
                Debug.LogError(
                    $"ToggleAnimationManipulator on " +
                    $"'{gameObject.name}' has an invalid " +
                    $"Part index: {partIndex}.",
                    this
                );

                return;
            }

            string fieldLabel =
                forward
                    ? "Forward Animation"
                    : "Backward Animation";

            Debug.LogError(
                $"ToggleAnimationManipulator on " +
                $"'{gameObject.name}' requires a " +
                $"{fieldLabel} for Part " +
                $"{partIndex + 1}.",
                this
            );
        }

        private static string GetDirectionLabel(
            bool forward)
        {
            return
                forward
                    ? "Forward / Start -> End"
                    : "Backward / End -> Start";
        }
    }
}
