using UnityEngine;
using UnityEngine.Animations.Rigging;
using System.Collections.Generic;

/// <summary>
/// Controls the weight of multiple Animation Rigs based on the player's current stance.
/// Smoothly transitions rig weights to 0 when in Prone stance, and back to 1 otherwise.
/// </summary>
public class PlayerRigController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("List of Animation Rigs to be controlled (e.g., Aim Rig, Head Rig).")]
    [SerializeField] private List<Rig> targetRigs = new List<Rig>();

    [Tooltip("Reference to the PlayerMotor script to read stance states.")]
    [SerializeField] private PlayerMotor motor;

    [Header("Rig Weight Settings")]
    [Tooltip("Smoothing speed for blending the rig weights between stances.")]
    [SerializeField] private float smoothSpeed = 10f;

    private void Awake()
    {
        ResolveReferences();
    }

    private void Update()
    {
        ResolveReferences();

        if (motor == null || targetRigs == null || targetRigs.Count == 0) return;

        // Target weight: 0 when fully prone, 1 for all other stances
        float targetWeight = (motor.Stance == PlayerStance.Prone) ? 0f : 1f;

        // Apply smooth interpolation to all assigned rigs
        foreach (var rig in targetRigs)
        {
            if (rig != null)
            {
                rig.weight = Mathf.Lerp(rig.weight, targetWeight, Time.deltaTime * smoothSpeed);
            }
        }
    }

    private void ResolveReferences()
    {
        if (motor == null)
            motor = GetComponentInParent<PlayerMotor>();
    }
}