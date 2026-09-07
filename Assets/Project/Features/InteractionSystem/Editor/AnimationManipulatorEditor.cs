#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Project.Features.InteractionSystem.Editor
{
    [CustomEditor(typeof(AnimationManipulator))]
    public class AnimationManipulatorEditor : UnityEditor.Editor
    {
        private SerializedProperty allowReinteractionAfterComplete;

        private SerializedProperty animator;
        private SerializedProperty layerIndex;

        private SerializedProperty partCount;
        private SerializedProperty parts;

        private SerializedProperty mouseInputMode;
        private SerializedProperty sensitivity;
        private SerializedProperty inputPerPart;
        private SerializedProperty invertDirection;

        private SerializedProperty partCooldown;

        private SerializedProperty enableCancelOnRelease;
        private SerializedProperty cancelTransitionDuration;

        private void OnEnable()
        {
            allowReinteractionAfterComplete =
                serializedObject.FindProperty(
                    "allowReinteractionAfterComplete"
                );

            animator = serializedObject.FindProperty("animator");
            layerIndex = serializedObject.FindProperty("layerIndex");

            partCount = serializedObject.FindProperty("partCount");
            parts = serializedObject.FindProperty("parts");

            mouseInputMode = serializedObject.FindProperty("mouseInputMode");
            sensitivity = serializedObject.FindProperty("sensitivity");
            inputPerPart = serializedObject.FindProperty("inputPerPart");
            invertDirection = serializedObject.FindProperty("invertDirection");

            partCooldown = serializedObject.FindProperty("partCooldown");

            enableCancelOnRelease =
                serializedObject.FindProperty("enableCancelOnRelease");

            cancelTransitionDuration =
                serializedObject.FindProperty("cancelTransitionDuration");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField(
                "Completion",
                EditorStyles.boldLabel
            );

            if (allowReinteractionAfterComplete != null)
            {
                EditorGUILayout.PropertyField(
                    allowReinteractionAfterComplete,
                    new GUIContent(
                        "Allow Reinteraction After Complete"
                    )
                );
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(
                "Animator",
                EditorStyles.boldLabel
            );

            EditorGUILayout.PropertyField(animator);
            EditorGUILayout.PropertyField(layerIndex);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(
                "Cancel On Release",
                EditorStyles.boldLabel
            );

            EditorGUILayout.PropertyField(
                enableCancelOnRelease,
                new GUIContent("Enable Cancel On Release")
            );

            if (enableCancelOnRelease.boolValue)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(
                    cancelTransitionDuration,
                    new GUIContent("Transition Duration")
                );

                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(
                "Animation Sequence",
                EditorStyles.boldLabel
            );

            int requestedCount = Mathf.Max(1, partCount.intValue);

            EditorGUI.BeginChangeCheck();

            requestedCount = EditorGUILayout.IntField(
                new GUIContent("Part Count"),
                requestedCount
            );

            if (EditorGUI.EndChangeCheck())
            {
                requestedCount = Mathf.Max(1, requestedCount);
                partCount.intValue = requestedCount;
                ResizeParts(requestedCount);
            }

            // Keep the serialized array synchronized even if the count
            // was changed by an external serialization/validation pass.
            if (parts.arraySize != requestedCount)
                ResizeParts(requestedCount);

            for (int i = 0; i < parts.arraySize; i++)
            {
                SerializedProperty part =
                    parts.GetArrayElementAtIndex(i);

                SerializedProperty animationName =
                    part.FindPropertyRelative("animationName");

                SerializedProperty cancelAnimationName =
                    part.FindPropertyRelative("cancelAnimationName");

                EditorGUILayout.BeginVertical(
                    EditorStyles.helpBox
                );

                EditorGUILayout.LabelField(
                    $"Part {i + 1}",
                    EditorStyles.boldLabel
                );

                EditorGUILayout.PropertyField(
                    animationName,
                    new GUIContent("Progress Animation")
                );

                using (new EditorGUI.DisabledScope(
                    !enableCancelOnRelease.boolValue))
                {
                    EditorGUILayout.PropertyField(
                        cancelAnimationName,
                        new GUIContent("Cancel Animation")
                    );
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(3);
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(
                "Mouse Control",
                EditorStyles.boldLabel
            );

            EditorGUILayout.PropertyField(mouseInputMode);
            EditorGUILayout.PropertyField(sensitivity);
            EditorGUILayout.PropertyField(inputPerPart);
            EditorGUILayout.PropertyField(invertDirection);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(
                "Part Cooldown",
                EditorStyles.boldLabel
            );

            EditorGUILayout.PropertyField(partCooldown);

            serializedObject.ApplyModifiedProperties();
        }

        private void ResizeParts(int count)
        {
            count = Mathf.Max(1, count);

            int oldSize = parts.arraySize;

            parts.arraySize = count;

            for (int i = oldSize; i < count; i++)
            {
                SerializedProperty part =
                    parts.GetArrayElementAtIndex(i);

                SerializedProperty animationName =
                    part.FindPropertyRelative("animationName");

                SerializedProperty cancelAnimationName =
                    part.FindPropertyRelative("cancelAnimationName");

                if (animationName != null)
                    animationName.stringValue = string.Empty;

                if (cancelAnimationName != null)
                    cancelAnimationName.stringValue = string.Empty;
            }
        }
    }
}
#endif
