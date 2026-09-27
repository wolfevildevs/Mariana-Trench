using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// Controls wearable glasses, dirt accumulation, dirt-layer progression,
/// keyboard equip/remove input, and the post-processing effect used while
/// the player is not wearing the glasses.
/// </summary>
[DisallowMultipleComponent]
public class GlassesSystem : MonoBehaviour
{
    // =========================================================
    // Types
    // =========================================================

    public enum DirtDistributionMode
    {
        Custom,
        Random
    }

    [Serializable]
    public class DirtLayer
    {
        [Tooltip("CanvasGroup that visually represents this dirt layer.")]
        public CanvasGroup canvasGroup;

        [Min(0f)]
        [Tooltip("Relative share of the total dirt progression used in Custom mode.")]
        public float customWeight = 1f;

        [Min(0f)]
        [Tooltip("Minimum random weight generated for this layer in Random mode.")]
        public float randomMinWeight = 0.5f;

        [Min(0f)]
        [Tooltip("Maximum random weight generated for this layer in Random mode.")]
        public float randomMaxWeight = 1.5f;
    }

    // =========================================================
    // References
    // =========================================================

    [Header("References")]

    [Tooltip("PlayerMotor used to read movement, sprint, stance, and speed state.")]
    [SerializeField]
    private PlayerMotor motor;

    [Tooltip("Top-level CanvasGroup for the entire glasses overlay. Keep the GameObject active; this system changes only its alpha.")]
    [SerializeField]
    private CanvasGroup glassesOverlayGroup;

    // =========================================================
    // Equip / Remove
    // =========================================================

    [Header("Glasses State")]

    [Tooltip("Whether the player starts the game wearing the glasses.")]
    [SerializeField]
    private bool startWithGlasses = true;

    [Tooltip("Keyboard key used to wear/remove the glasses. This appears as a selectable key list in the Inspector.")]
    [SerializeField]
    private Key toggleGlassesKey = Key.G;

    [Tooltip("Keyboard key used to clean the glasses completely. This appears as a selectable key list in the Inspector.")]
    [SerializeField]
    private Key cleanGlassesKey = Key.C;

    [Tooltip("If enabled, dirt continues accumulating even while the glasses are removed.")]
    [SerializeField]
    private bool accumulateDirtWhileRemoved = false;

    // =========================================================
    // Dirt Accumulation
    // =========================================================

    [Header("Dirt Accumulation")]

    [Min(0.01f)]
    [Tooltip("Seconds required to go from completely clean to completely dirty while standing still.")]
    [SerializeField]
    private float idleFullDirtTime = 240f;

    [Min(0.01f)]
    [Tooltip("Seconds required to go from completely clean to completely dirty while walking.")]
    [SerializeField]
    private float walkFullDirtTime = 160f;

    [Min(0.01f)]
    [Tooltip("Seconds required to go from completely clean to completely dirty while sprinting.")]
    [SerializeField]
    private float runFullDirtTime = 80f;

    [Min(0.01f)]
    [Tooltip("Seconds required to go from completely clean to completely dirty while crouching.")]
    [SerializeField]
    private float crouchFullDirtTime = 220f;

    [Min(0.01f)]
    [Tooltip("Seconds required to go from completely clean to completely dirty while prone.")]
    [SerializeField]
    private float proneFullDirtTime = 300f;

    [Min(0f)]
    [Tooltip("Minimum planar speed considered actual movement. Below this value the player is treated as idle.")]
    [SerializeField]
    private float movementThreshold = 0.08f;

    [Range(0f, 1f)]
    [Tooltip("Starting dirt amount. 0 = perfectly clean, 1 = fully dirty.")]
    [SerializeField]
    private float startingDirt = 0f;

    // =========================================================
    // Dirt Layers
    // =========================================================

    [Header("Dirt Layers")]

    [SerializeField]
    private DirtDistributionMode distributionMode = DirtDistributionMode.Custom;

    [Tooltip("When enabled, dirt layers appear in a shuffled order each time the distribution is rebuilt.")]
    [SerializeField]
    private bool randomizeLayerOrder = false;

    [Tooltip("Dirt layers that fade in progressively as total dirt increases.")]
    [SerializeField]
    private List<DirtLayer> dirtLayers = new List<DirtLayer>();

    // =========================================================
    // No-Glasses Post Processing
    // =========================================================

    [Header("No Glasses Post Processing")]

    [Tooltip("Volume whose weight becomes active while the glasses are removed.")]
    [SerializeField]
    private Volume noGlassesVolume;

    [Tooltip("Optional profile automatically assigned to the No Glasses Volume at runtime.")]
    [SerializeField]
    private VolumeProfile noGlassesProfile;

    [Range(0f, 1f)]
    [Tooltip("Target Volume weight while the glasses are removed.")]
    [SerializeField]
    private float noGlassesEffectWeight = 1f;

    [Min(0f)]
    [Tooltip("How quickly the Volume weight blends between 0 and the target effect weight.")]
    [SerializeField]
    private float postProcessBlendSpeed = 4f;

    // =========================================================
    // Runtime
    // =========================================================

    private bool isWearingGlasses;
    private float dirtAmount;

    private float[] normalizedWeights = Array.Empty<float>();
    private int[] layerOrder = Array.Empty<int>();

    /// <summary>True while the glasses are currently equipped.</summary>
    public bool IsWearingGlasses => isWearingGlasses;

    /// <summary>Current dirt amount from 0 (clean) to 1 (fully dirty).</summary>
    public float DirtAmount => dirtAmount;

    /// <summary>Raised whenever glasses are equipped or removed. True means equipped.</summary>
    public event Action<bool> GlassesStateChanged;

    // =========================================================
    // Unity
    // =========================================================

    private void Awake()
    {
        ResolveReferences();

        if (noGlassesVolume != null && noGlassesProfile != null)
            noGlassesVolume.sharedProfile = noGlassesProfile;

        dirtAmount = Mathf.Clamp01(startingDirt);
        BuildLayerDistribution();

        isWearingGlasses = startWithGlasses;
        ApplyGlassesVisualState(immediate: true);
        ApplyDirtLayers();
    }

    private void Reset()
    {
        ResolveReferences();
    }

    private void Update()
    {
        HandleToggleInput();
        UpdateDirt();
        UpdatePostProcessing();
    }

    // =========================================================
    // Input
    // =========================================================

    private void HandleToggleInput()
    {
        if (Keyboard.current == null)
            return;

        bool togglePressed =
            Keyboard.current[toggleGlassesKey].wasPressedThisFrame;

        bool cleanPressed =
            Keyboard.current[cleanGlassesKey].wasPressedThisFrame;

        // If both actions use the same key, toggling gets priority.
        if (togglePressed)
        {
            ToggleGlasses();
            return;
        }

        if (cleanPressed)
            CleanGlasses();
    }

    // =========================================================
    // Glasses State
    // =========================================================

    /// <summary>Equips the glasses.</summary>
    public void WearGlasses()
    {
        SetGlassesState(true);
    }

    /// <summary>Removes the glasses.</summary>
    public void RemoveGlasses()
    {
        SetGlassesState(false);
    }

    /// <summary>Toggles between equipped and removed.</summary>
    public void ToggleGlasses()
    {
        SetGlassesState(!isWearingGlasses);
    }

    /// <summary>Sets the glasses state directly.</summary>
    public void SetGlassesState(bool wearing)
    {
        if (isWearingGlasses == wearing)
            return;

        isWearingGlasses = wearing;
        ApplyGlassesVisualState(immediate: false);
        GlassesStateChanged?.Invoke(isWearingGlasses);
    }

    private void ApplyGlassesVisualState(bool immediate)
    {
        if (glassesOverlayGroup != null)
        {
            glassesOverlayGroup.alpha = isWearingGlasses ? 1f : 0f;
            glassesOverlayGroup.interactable = false;
            glassesOverlayGroup.blocksRaycasts = false;
        }

        if (immediate && noGlassesVolume != null)
        {
            noGlassesVolume.weight =
                isWearingGlasses
                    ? 0f
                    : noGlassesEffectWeight;
        }
    }

    // =========================================================
    // Dirt Accumulation
    // =========================================================

    private void UpdateDirt()
    {
        if (!isWearingGlasses && !accumulateDirtWhileRemoved)
            return;

        if (dirtAmount >= 1f)
            return;

        float fullDirtTime = GetCurrentFullDirtTime();

        if (fullDirtTime <= 0f)
            return;

        dirtAmount = Mathf.Clamp01(
            dirtAmount + Time.deltaTime / fullDirtTime
        );

        ApplyDirtLayers();
    }

    private float GetCurrentFullDirtTime()
    {
        if (motor == null)
            return idleFullDirtTime;

        if (motor.Stance == PlayerStance.Prone)
            return proneFullDirtTime;

        if (motor.Stance == PlayerStance.Crouching)
            return crouchFullDirtTime;

        if (motor.IsRunning)
            return runFullDirtTime;

        if (motor.PlanarSpeed > movementThreshold)
            return walkFullDirtTime;

        return idleFullDirtTime;
    }

    // =========================================================
    // Dirt Layers
    // =========================================================

    /// <summary>
    /// Rebuilds custom/random layer weights and optional random layer order.
    /// Call this after changing layer settings at runtime.
    /// </summary>
    public void BuildLayerDistribution()
    {
        int count = dirtLayers != null ? dirtLayers.Count : 0;

        normalizedWeights = new float[count];
        layerOrder = new int[count];

        if (count == 0)
            return;

        float totalWeight = 0f;

        for (int i = 0; i < count; i++)
        {
            layerOrder[i] = i;

            DirtLayer layer = dirtLayers[i];

            if (layer == null)
            {
                normalizedWeights[i] = 0f;
                continue;
            }

            float weight;

            if (distributionMode == DirtDistributionMode.Random)
            {
                float min = Mathf.Max(0f, layer.randomMinWeight);
                float max = Mathf.Max(min, layer.randomMaxWeight);
                weight = UnityEngine.Random.Range(min, max);
            }
            else
            {
                weight = Mathf.Max(0f, layer.customWeight);
            }

            normalizedWeights[i] = weight;
            totalWeight += weight;
        }

        if (totalWeight <= 0.0001f)
        {
            float equal = 1f / count;

            for (int i = 0; i < count; i++)
                normalizedWeights[i] = equal;
        }
        else
        {
            for (int i = 0; i < count; i++)
                normalizedWeights[i] /= totalWeight;
        }

        if (randomizeLayerOrder)
            ShuffleLayerOrder();

        ApplyDirtLayers();
    }

    private void ShuffleLayerOrder()
    {
        for (int i = layerOrder.Length - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);

            int temp = layerOrder[i];
            layerOrder[i] = layerOrder[swapIndex];
            layerOrder[swapIndex] = temp;
        }
    }

    private void ApplyDirtLayers()
    {
        int count = dirtLayers != null ? dirtLayers.Count : 0;

        if (count == 0 ||
            normalizedWeights.Length != count ||
            layerOrder.Length != count)
        {
            return;
        }

        // Clear all alphas first.
        for (int i = 0; i < count; i++)
        {
            DirtLayer layer = dirtLayers[i];

            if (layer?.canvasGroup != null)
                layer.canvasGroup.alpha = 0f;
        }

        float segmentStart = 0f;

        for (int orderPosition = 0; orderPosition < count; orderPosition++)
        {
            int layerIndex = layerOrder[orderPosition];

            if (layerIndex < 0 || layerIndex >= count)
                continue;

            float segmentSize = Mathf.Max(0f, normalizedWeights[layerIndex]);
            float segmentEnd = segmentStart + segmentSize;

            DirtLayer layer = dirtLayers[layerIndex];

            if (layer?.canvasGroup != null)
            {
                float alpha;

                if (segmentSize <= 0.0001f)
                {
                    alpha = dirtAmount >= segmentEnd ? 1f : 0f;
                }
                else
                {
                    alpha = Mathf.InverseLerp(
                        segmentStart,
                        segmentEnd,
                        dirtAmount
                    );
                }

                layer.canvasGroup.alpha = Mathf.Clamp01(alpha);
                layer.canvasGroup.interactable = false;
                layer.canvasGroup.blocksRaycasts = false;
            }

            segmentStart = segmentEnd;
        }
    }

    // =========================================================
    // No-Glasses Post Processing
    // =========================================================

    private void UpdatePostProcessing()
    {
        if (noGlassesVolume == null)
            return;

        float targetWeight =
            isWearingGlasses
                ? 0f
                : noGlassesEffectWeight;

        if (postProcessBlendSpeed <= 0f)
        {
            noGlassesVolume.weight = targetWeight;
            return;
        }

        noGlassesVolume.weight = Mathf.MoveTowards(
            noGlassesVolume.weight,
            targetWeight,
            postProcessBlendSpeed * Time.deltaTime
        );
    }

    // =========================================================
    // Public Dirt API
    // =========================================================

    /// <summary>Sets dirt directly using a normalized 0..1 value.</summary>
    public void SetDirt(float normalizedAmount)
    {
        dirtAmount = Mathf.Clamp01(normalizedAmount);
        ApplyDirtLayers();
    }

    /// <summary>Adds normalized dirt to the current amount.</summary>
    public void AddDirt(float normalizedAmount)
    {
        dirtAmount = Mathf.Clamp01(dirtAmount + normalizedAmount);
        ApplyDirtLayers();
    }

    /// <summary>Resets the glasses to completely clean.</summary>
    public void CleanGlasses()
    {
        SetDirt(0f);
    }

    /// <summary>Forces the glasses to become fully dirty.</summary>
    public void FullyDirtyGlasses()
    {
        SetDirt(1f);
    }

    /// <summary>Generates a new random layer distribution/order when desired.</summary>
    public void RandomizeDirtPattern()
    {
        BuildLayerDistribution();
    }

    // =========================================================
    // References
    // =========================================================

    private void ResolveReferences()
    {
        if (motor == null)
            motor = GetComponent<PlayerMotor>();
    }
}
