using System;
using UnityEngine;

namespace Project.Features.InteractionSystem
{
    /// <summary>
    /// Fake / animation-driven manipulation.
    /// Mouse input controls an ordered animation sequence.
    /// Each part plays once, then waits for the configured cooldown.
    /// </summary>
    public class AnimationManipulator : Manipulator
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
            [Tooltip("Animator state name for this part.")]
            public string animationName;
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

        private int currentPartIndex;
        private float accumulatedInput;
        private float cooldownTimer;

        private bool partPlaying;
        private bool waitingForFreshInput;

        private int currentStateHash;

        private float originalAnimatorSpeed = 1f;
        private bool animatorSpeedCaptured;

        private void Awake()
        {
            CaptureAnimatorSpeed();
            EnsurePartArray();

            partCount = Mathf.Max(1, partCount);
            sensitivity = Mathf.Max(0.0001f, sensitivity);
            inputPerPart = Mathf.Max(0.0001f, inputPerPart);
            partCooldown = Mathf.Max(0f, partCooldown);
        }

        private void OnValidate()
        {
            partCount = Mathf.Max(1, partCount);
            sensitivity = Mathf.Max(0.0001f, sensitivity);
            inputPerPart = Mathf.Max(0.0001f, inputPerPart);
            partCooldown = Mathf.Max(0f, partCooldown);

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
                // Direction-aware modes.
                //
                // Normal:
                //   Positive input = valid direction
                //   Negative input = ignored
                //
                // Inverted:
                //   Negative input becomes positive
                //   Positive input becomes ignored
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

            IsComplete = false;

            PauseAtCurrentPartStart();
        }

        public override void End()
        {
            partPlaying = false;

            // Keep the final animation pose frozen.
            if (animator != null)
                animator.speed = 0f;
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

            // Safety check before calling Animator.Play.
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

            // Animation parts are expected to be non-looping.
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

            // Freeze finished part.
            animator.speed = 0f;

            partPlaying = false;

            currentPartIndex++;

            // Sequence complete.
            if (currentPartIndex >= partCount)
            {
                IsComplete = true;
                return;
            }

            // Start cooldown before allowing the next part.
            accumulatedInput = 0f;
            cooldownTimer = partCooldown;

            // If cooldown is zero, still require new input.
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
                Array.Resize(
                    ref parts,
                    partCount
                );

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