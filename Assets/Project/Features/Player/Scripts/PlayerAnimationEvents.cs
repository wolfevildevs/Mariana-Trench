using UnityEngine;

/// <summary>
/// Receives Animation Events from animation clips and forwards them to PlayerMotor.
/// Keep this component on the same GameObject as the Animator when possible.
/// </summary>
public class PlayerAnimationEvents : MonoBehaviour
{
    /// <summary>
    /// Motor that receives gameplay actions fired from animation events.
    /// </summary>
    private PlayerMotor motor;

    /// <summary>
    /// Finds the PlayerMotor on the current object or one of its parents.
    /// </summary>
    private void Awake()
    {
        motor = GetComponentInParent<PlayerMotor>();
    }

    /// <summary>
    /// Animation Event entry point that applies the queued jump impulse at the chosen animation frame.
    /// </summary>
    public void JumpImpulse()
    {
        motor.ApplyJumpImpulseFromAnimation();
    }
}