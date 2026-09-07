using System;
using UnityEngine;

namespace Project.Features.InteractionSystem
{
    /// <summary>
    /// Fake / animation-driven manipulation.
    /// Mouse input controls an ordered animation sequence.
    /// Each part plays once, then waits for the configured cooldown.
    ///
    /// Optional Cancel On Release:
    /// every part can define its own cancel animation. If the player
    /// explicitly releases the interaction button before completion,
    /// CancellingState plays the cancel animation that belongs to the
    /// current sequence part.
    /// </summary>
    public class AnimationManipulator :
        Manipulator,
        IInteractionCancelable
    {
        public enum MouseInputMode
        {
            Horizontal,
            Vertical,
            Magnitude
        }

        [Serializable]
        public class AnimationPart
        {
            [Tooltip("Animator state played to progress this part.")]
            public string animationName;

            [Tooltip("Animator state played when E is released while this is the current part. Leave empty to use the normal Release/Reset path.")]
            public string cancelAnimationName;
        }

        [Header("Animator")]
        [SerializeField] private Animator animator;
        [SerializeField] private int layerIndex;

        [Header("Animation Sequence")]
        [SerializeField, Min(1)] private int partCount = 1;
        [SerializeField] private AnimationPart[] parts =
            new AnimationPart[1];

        [Header("Mouse Control")]
        [SerializeField] private MouseInputMode mouseInputMode =
            MouseInputMode.Magnitude;

        [Tooltip("Mouse input multiplier.")]
        [SerializeField, Min(0.0001f)] private float sensitivity = 0.01f;

        [Tooltip("Input required to trigger one animation part.")]
        [SerializeField, Min(0.0001f)] private float inputPerPart = 1f;

        [SerializeField] private bool invertDirection;

        [Header("Part Cooldown")]
        [Tooltip("Delay after a part finishes before the next part can accept input.")]
        [SerializeField, Min(0f)] private float partCooldown = 1f;

        [Header("Cancel On Release")]
        [Tooltip("Allow the current part's dedicated cancel animation to play when the player explicitly releases E before completion.")]
        [SerializeField] private bool enableCancelOnRelease;

        [Tooltip("Optional fixed-time blend into the current part's cancel state. Set to 0 for an immediate Animator.Play.")]
        [SerializeField, Min(0f)] private float cancelTransitionDuration = 0f;

        // Legacy field kept intentionally so existing scenes/prefabs that used
        // the old single global cancel animation do not silently lose behaviour.
        // New setups should use AnimationPart.cancelAnimationName instead.
        [SerializeField, HideInInspector] private string cancelAnimationName;

        private int currentPartIndex;
        private float accumulatedInput;
        private float cooldownTimer;

        private bool partPlaying;
        private bool waitingForFreshInput;

        private int currentStateHash;

        private bool cancelPlaying;
        private bool cancelComplete;
        private int cancelStateHash;
        private int cancelPartIndex = -1;

        private float originalAnimatorSpeed = 1f;
        private bool animatorSpeedCaptured;

        public bool CanCancelOnRelease =>
            enableCancelOnRelease &&
            TryGetCancelAnimationName(
                currentPartIndex,
                out _
            );

        public bool IsCancelComplete => cancelComplete;

        private void Awake()
        {
            CaptureAnimatorSpeed();
            EnsurePartArray();

            partCount = Mathf.Max(1, partCount);
            sensitivity = Mathf.Max(0.0001f, sensitivity);
            inputPerPart = Mathf.Max(0.0001f, inputPerPart);
            partCooldown = Mathf.Max(0f, partCooldown);
            cancelTransitionDuration = Mathf.Max(
                0f,
                cancelTransitionDuration
            );
        }

        private void OnValidate()
        {
            partCount = Mathf.Max(1, partCount);
            sensitivity = Mathf.Max(0.0001f, sensitivity);
            inputPerPart = Mathf.Max(0.0001f, inputPerPart);
            partCooldown = Mathf.Max(0f, partCooldown);
            cancelTransitionDuration = Mathf.Max(
                0f,
                cancelTransitionDuration
            );

            EnsurePartArray();
        }

        public override void Begin()
        {
            base.Begin();

            CaptureAnimatorSpeed();

            currentPartIndex = 0;
            accumulatedInput = 0f;
            cooldownTimer = 0f;

            partPlaying = false;
            waitingForFreshInput = false;

            cancelPlaying = false;
            cancelComplete = false;
            cancelPartIndex = -1;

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
                IsComplete = true;
                return;
            }

            // Wait until the currently playing animation part finishes.
            if (partPlaying)
            {
                UpdateCurrentPart();
                return;
            }

            // Wait for the cooldown between parts.
            if (cooldownTimer > 0f)
            {
                cooldownTimer -= Time.deltaTime;

                if (cooldownTimer <= 0f)
                {
                    cooldownTimer = 0f;

                    // Require a new mouse movement after cooldown.
                    waitingForFreshInput = true;
                    accumulatedInput = 0f;
                }

                return;
            }

            // Prevent the same drag from immediately triggering
            // the next animation part after cooldown.
            if (waitingForFreshInput)
            {
                if (mouseDelta.sqrMagnitude <= 0.000001f)
                    return;

                waitingForFreshInput = false;
                accumulatedInput = 0f;
            }

            float input = GetMouseInput(mouseDelta);

            if (mouseInputMode != MouseInputMode.Magnitude)
            {
                if (invertDirection)
                    input = -input;

                if (input <= 0f)
                    return;
            }
            else
            {
                // Magnitude has no direction, so Invert Direction
                // intentionally has no effect here.
                input = Mathf.Abs(input);
            }

            accumulatedInput += input * sensitivity;

            if (accumulatedInput < inputPerPart)
                return;

            accumulatedInput = 0f;
            PlayCurrentPart();
        }

        public override void ResetManipulation()
        {
            currentPartIndex = 0;
            accumulatedInput = 0f;
            cooldownTimer = 0f;

            partPlaying = false;
            waitingForFreshInput = false;

            cancelPlaying = false;
            cancelComplete = false;
            cancelPartIndex = -1;

            IsComplete = false;

            PauseAtCurrentPartStart();
        }

        public override void End()
        {
            partPlaying = false;

            // Freeze the pose at the moment the active manipulation ends.
            if (animator != null)
                animator.speed = 0f;
        }

        public void BeginCancel()
        {
            cancelPlaying = false;
            cancelComplete = false;
            cancelPartIndex = -1;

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

            if (!TryGetCancelAnimationName(
                    currentPartIndex,
                    out string currentCancelAnimation))
            {
                cancelComplete = true;
                return;
            }

            CaptureAnimatorSpeed();

            cancelPartIndex = currentPartIndex;
            cancelStateHash =
                Animator.StringToHash(currentCancelAnimation);

            if (!animator.HasState(
                    layerIndex,
                    cancelStateHash))
            {
                Debug.LogError(
                    $"AnimationManipulator on '{gameObject.name}' " +
                    $"could not find Cancel Animator State " +
                    $"'{currentCancelAnimation}' for Part " +
                    $"{cancelPartIndex + 1} on layer {layerIndex}.",
                    this
                );

                cancelComplete = true;
                return;
            }

            if (cancelTransitionDuration > 0f)
            {
                animator.CrossFadeInFixedTime(
                    currentCancelAnimation,
                    cancelTransitionDuration,
                    layerIndex,
                    0f
                );
            }
            else
            {
                animator.Play(
                    currentCancelAnimation,
                    layerIndex,
                    0f
                );
            }

            animator.speed = animatorSpeedCaptured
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
                animator.GetCurrentAnimatorStateInfo(layerIndex);

            bool correctState =
                stateInfo.shortNameHash == cancelStateHash ||
                stateInfo.fullPathHash == cancelStateHash;

            if (!correctState)
                return;

            if (stateInfo.loop)
            {
                Debug.LogWarning(
                    $"Cancel animation for Part {cancelPartIndex + 1} " +
                    $"must be Non-Looping.",
                    this
                );

                return;
            }

            if (stateInfo.normalizedTime < 1f)
                return;

            animator.speed = 0f;
            cancelPlaying = false;
            cancelComplete = true;
        }

        private float GetMouseInput(Vector2 mouseDelta)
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

        private void PlayCurrentPart()
        {
            if (!IsValidPart(currentPartIndex))
            {
                IsComplete = true;
                return;
            }

            string animationName =
                parts[currentPartIndex].animationName;

            currentStateHash =
                Animator.StringToHash(animationName);

            if (!animator.HasState(
                    layerIndex,
                    currentStateHash))
            {
                Debug.LogError(
                    $"AnimationManipulator on '{gameObject.name}' " +
                    $"could not find Animator State '{animationName}' " +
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

            animator.speed = animatorSpeedCaptured
                ? originalAnimatorSpeed
                : 1f;

            animator.Update(0f);
            partPlaying = true;
        }

        private void UpdateCurrentPart()
        {
            AnimatorStateInfo stateInfo =
                animator.GetCurrentAnimatorStateInfo(layerIndex);

            bool correctState =
                stateInfo.shortNameHash == currentStateHash ||
                stateInfo.fullPathHash == currentStateHash;

            if (!correctState)
                return;

            if (stateInfo.loop)
            {
                Debug.LogWarning(
                    $"Animation part " +
                    $"'{parts[currentPartIndex].animationName}' " +
                    $"must be Non-Looping.",
                    this
                );

                return;
            }

            if (stateInfo.normalizedTime < 1f)
                return;

            animator.speed = 0f;
            partPlaying = false;

            currentPartIndex++;

            if (currentPartIndex >= partCount)
            {
                IsComplete = true;
                return;
            }

            accumulatedInput = 0f;
            cooldownTimer = partCooldown;
            waitingForFreshInput = true;
        }

        private void PauseAtCurrentPartStart()
        {
            if (!HasValidAnimator())
                return;

            if (!IsValidPart(currentPartIndex))
            {
                IsComplete = true;
                return;
            }

            string animationName =
                parts[currentPartIndex].animationName;

            int stateHash =
                Animator.StringToHash(animationName);

            if (!animator.HasState(
                    layerIndex,
                    stateHash))
            {
                Debug.LogError(
                    $"AnimationManipulator on '{gameObject.name}' " +
                    $"could not find Animator State '{animationName}' " +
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

        private bool TryGetCancelAnimationName(
            int partIndex,
            out string animationName)
        {
            animationName = null;

            if (parts != null &&
                partIndex >= 0 &&
                partIndex < partCount &&
                partIndex < parts.Length &&
                parts[partIndex] != null &&
                !string.IsNullOrWhiteSpace(
                    parts[partIndex].cancelAnimationName
                ))
            {
                animationName =
                    parts[partIndex].cancelAnimationName;

                return true;
            }

            // Backward-compatible fallback for prefabs/scenes that still
            // contain the old single global cancelAnimationName value.
            if (!string.IsNullOrWhiteSpace(cancelAnimationName))
            {
                animationName = cancelAnimationName;
                return true;
            }

            return false;
        }

        private bool HasValidAnimator()
        {
            return animator != null &&
                   animator.isActiveAndEnabled;
        }

        private bool IsValidPart(int index)
        {
            return index >= 0 &&
                   index < partCount &&
                   parts != null &&
                   index < parts.Length &&
                   parts[index] != null &&
                   !string.IsNullOrWhiteSpace(
                       parts[index].animationName
                   );
        }

        private void EnsurePartArray()
        {
            partCount = Mathf.Max(1, partCount);

            if (parts == null)
                parts = Array.Empty<AnimationPart>();

            if (parts.Length != partCount)
            {
                Array.Resize(
                    ref parts,
                    partCount
                );
            }

            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null)
                    parts[i] = new AnimationPart();
            }
        }

        private void CaptureAnimatorSpeed()
        {
            if (animator == null)
                return;

            if (!animatorSpeedCaptured)
            {
                originalAnimatorSpeed = animator.speed;
                animatorSpeedCaptured = true;
            }
        }

        private void OnDisable()
        {
            if (animator != null &&
                animatorSpeedCaptured)
            {
                animator.speed = originalAnimatorSpeed;
            }
        }
    }
}
