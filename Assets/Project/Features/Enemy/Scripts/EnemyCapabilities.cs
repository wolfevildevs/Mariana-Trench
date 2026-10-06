using UnityEngine;

namespace MarianaTrench.Enemies
{
    [DisallowMultipleComponent]
    public sealed class EnemyCapabilities : MonoBehaviour
    {
        [Header("Locomotion")]
        [field: SerializeField] public bool CanWalk { get; private set; } = true;
        [field: SerializeField] public bool CanRun { get; private set; } = true;
        [field: SerializeField] public bool CanJump { get; private set; } = false;

        [Header("Combat")]
        [field: SerializeField] public bool CanAttack { get; private set; } = true;
        [field: SerializeField] public bool CanPounce { get; private set; } = false;
        [field: SerializeField] public bool CanGrab { get; private set; } = false;
    }
}