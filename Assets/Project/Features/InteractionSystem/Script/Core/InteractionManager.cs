using UnityEngine;

namespace Project.Features.InteractionSystem
{
    [RequireComponent(typeof(InteractionInput))]
    [RequireComponent(typeof(InteractionLock))]
    public class InteractionManager : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField, Min(0f)]
        private float interactionDistance = 3f;

        [SerializeField]
        private LayerMask interactionLayers;

        [Header("Scene Gizmos")]
        [Tooltip(
            "Draw the interaction ray in the Scene view " +
            "while this GameObject is selected."
        )]
        [SerializeField]
        private bool drawInteractionGizmo = true;

        [Tooltip(
            "Radius of the marker drawn at the maximum " +
            "interaction distance."
        )]
        [SerializeField, Min(0.001f)]
        private float gizmoEndRadius = 0.08f;

        private InteractionContext context;
        private InteractionStateMachine stateMachine;
        private InteractionInput input;

        private void Awake()
        {
            InitializeContext();
            InitializeInput();
            InitializeStateMachine();
        }

        private void Update()
        {
            UpdateContextInput();

            stateMachine?.Update();
        }

        private void OnValidate()
        {
            interactionDistance =
                Mathf.Max(
                    0f,
                    interactionDistance
                );

            gizmoEndRadius =
                Mathf.Max(
                    0.001f,
                    gizmoEndRadius
                );
        }

        private void InitializeContext()
        {
            context =
                new InteractionContext
                {
                    Player = gameObject,

                    PlayerCamera =
                        Camera.main,

                    InteractionLock =
                        GetComponent<IInteractionLock>(),

                    InteractionDistance =
                        interactionDistance,

                    InteractionLayers =
                        interactionLayers
                };
        }

        private void InitializeInput()
        {
            input =
                GetComponent<InteractionInput>();

            if (input == null)
            {
                Debug.LogError(
                    "InteractionManager requires InteractionInput.",
                    this
                );
            }
        }

        private void InitializeStateMachine()
        {
            stateMachine =
                new InteractionStateMachine();

            stateMachine.Initialize(
                new IdleState(
                    context,
                    stateMachine
                )
            );
        }

        private void UpdateContextInput()
        {
            if (input == null)
                return;

            context.MousePosition =
                input.MousePosition;

            context.MouseDelta =
                input.MouseDelta;

            context.IsInteractPressed =
                input.IsInteractPressed;

            context.WasInteractPressedThisFrame =
                input.WasInteractPressedThisFrame;

            context.WasInteractReleasedThisFrame =
                input.WasInteractReleasedThisFrame;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawInteractionGizmo)
                return;

            Camera playerCamera =
                Camera.main;

            if (playerCamera == null)
                return;

            float distance =
                Mathf.Max(
                    0f,
                    interactionDistance
                );

            Vector3 start =
                playerCamera.transform.position;

            Vector3 direction =
                playerCamera.transform.forward;

            Vector3 end =
                start +
                direction *
                distance;

            Gizmos.color =
                Color.cyan;

            Gizmos.DrawLine(
                start,
                end
            );

            Gizmos.DrawWireSphere(
                end,
                gizmoEndRadius
            );
        }
    }
}