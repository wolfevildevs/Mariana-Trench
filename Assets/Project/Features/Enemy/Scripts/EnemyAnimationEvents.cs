using UnityEngine;

namespace MarianaTrench.Enemies
{
    [DisallowMultipleComponent]
    public sealed class EnemyAnimationEvents : MonoBehaviour
    {
        private EnemyAIController ai;


        private void Awake()
        {
            ai =
                GetComponentInParent<EnemyAIController>();
        }


        public void ScareFinished()
        {
            if (ai != null)
            {
                ai.NotifyScareAnimationFinished();
            }
        }


        public void AttackFinished()
        {
            if (ai != null)
            {
                ai.NotifyAttackAnimationFinished();
            }
        }
    }
}