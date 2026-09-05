using UnityEngine;

namespace Project.Features.InteractionSystem
{
    public class AnimatorInteractionAnimation :
        MonoBehaviour,
        IInteractionAnimation
    {
        [SerializeField] private Animator animator;
        [SerializeField] private string stateName;
        [SerializeField] private int layerIndex;

        private bool playing;
        private bool complete;
        private int stateHash;

        private void Awake()
        {
            if (animator == null)
                animator = GetComponent<Animator>();

            if (!string.IsNullOrWhiteSpace(stateName))
                stateHash = Animator.StringToHash(stateName);
        }

        public bool IsComplete
        {
            get
            {
                if (!playing)
                    return complete;

                if (animator == null ||
                    !animator.isActiveAndEnabled ||
                    string.IsNullOrWhiteSpace(stateName))
                {
                    complete = true;
                    playing = false;
                    return true;
                }

                AnimatorStateInfo stateInfo =
                    animator.GetCurrentAnimatorStateInfo(layerIndex);

                bool correctState =
                    stateInfo.shortNameHash == stateHash ||
                    stateInfo.fullPathHash == stateHash;

                if (correctState &&
                    !stateInfo.loop &&
                    stateInfo.normalizedTime >= 1f)
                {
                    complete = true;
                    playing = false;
                }

                return complete;
            }
        }

        public void Begin()
        {
            complete = false;
            playing = true;

            if (animator == null ||
                string.IsNullOrWhiteSpace(stateName))
            {
                complete = true;
                playing = false;
                return;
            }

            animator.Play(
                stateName,
                layerIndex,
                0f
            );

            animator.Update(0f);
        }

        public void Cancel()
        {
            playing = false;
            complete = false;
        }
    }
}
