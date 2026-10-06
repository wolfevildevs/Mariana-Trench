using UnityEditor;
using MarianaTrench.Enemies;

[CustomEditor(typeof(EnemyPatrolController))]
public class EnemyPatrolControllerEditor : Editor
{
    private SerializedProperty movementMode;

    private SerializedProperty patrolPoints;

    private SerializedProperty randomPatrolOrder;
    private SerializedProperty routeMode;

    private SerializedProperty patrolMovement;

    private SerializedProperty waitMode;
    private SerializedProperty fixedWaitTime;
    private SerializedProperty minimumWaitTime;
    private SerializedProperty maximumWaitTime;


    private void OnEnable()
    {
        movementMode =
            serializedObject.FindProperty(
                "movementMode"
            );

        patrolPoints =
            serializedObject.FindProperty(
                "patrolPoints"
            );

        randomPatrolOrder =
            serializedObject.FindProperty(
                "randomPatrolOrder"
            );

        routeMode =
            serializedObject.FindProperty(
                "routeMode"
            );

        patrolMovement =
            serializedObject.FindProperty(
                "patrolMovement"
            );

        waitMode =
            serializedObject.FindProperty(
                "waitMode"
            );

        fixedWaitTime =
            serializedObject.FindProperty(
                "fixedWaitTime"
            );

        minimumWaitTime =
            serializedObject.FindProperty(
                "minimumWaitTime"
            );

        maximumWaitTime =
            serializedObject.FindProperty(
                "maximumWaitTime"
            );
    }


    public override void OnInspectorGUI()
    {
        serializedObject.Update();


        EditorGUILayout.PropertyField(
            movementMode
        );


        EnemyDefaultMovementMode mode =
            (EnemyDefaultMovementMode)
            movementMode.enumValueIndex;


        if (mode ==
            EnemyDefaultMovementMode.PatrolPoints)
        {
            EditorGUILayout.Space(8);

            EditorGUILayout.LabelField(
                "Patrol",
                EditorStyles.boldLabel
            );


            EditorGUILayout.PropertyField(
                patrolPoints,
                true
            );


            EditorGUILayout.Space(5);


            EditorGUILayout.PropertyField(
                randomPatrolOrder
            );


            // Route Mode غير مهم
            // أثناء الـRandom Patrol.
            if (!randomPatrolOrder.boolValue)
            {
                EditorGUILayout.PropertyField(
                    routeMode
                );
            }


            EditorGUILayout.PropertyField(
                patrolMovement
            );


            EditorGUILayout.Space(8);

            EditorGUILayout.LabelField(
                "Waiting",
                EditorStyles.boldLabel
            );


            EditorGUILayout.PropertyField(
                waitMode
            );


            PatrolWaitMode selectedWaitMode =
                (PatrolWaitMode)
                waitMode.enumValueIndex;


            if (selectedWaitMode ==
                PatrolWaitMode.Fixed)
            {
                EditorGUILayout.PropertyField(
                    fixedWaitTime
                );
            }
            else
            {
                EditorGUILayout.PropertyField(
                    minimumWaitTime
                );

                EditorGUILayout.PropertyField(
                    maximumWaitTime
                );
            }
        }


        serializedObject.ApplyModifiedProperties();
    }
}