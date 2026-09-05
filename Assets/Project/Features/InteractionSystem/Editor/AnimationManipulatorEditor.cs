#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Project.Features.InteractionSystem.Editor
{
    [CustomEditor(typeof(AnimationManipulator))]
    public class AnimationManipulatorEditor : UnityEditor.Editor
    {
        private SerializedProperty animator;
        private SerializedProperty layerIndex;
        private SerializedProperty partCount;
        private SerializedProperty parts;
        private SerializedProperty mouseInputMode;
        private SerializedProperty sensitivity;
        private SerializedProperty inputPerPart;
        private SerializedProperty invertDirection;
        private SerializedProperty partCooldown;

        private void OnEnable()
        {
            animator = serializedObject.FindProperty("animator");
            layerIndex = serializedObject.FindProperty("layerIndex");
            partCount = serializedObject.FindProperty("partCount");
            parts = serializedObject.FindProperty("parts");
            mouseInputMode = serializedObject.FindProperty("mouseInputMode");
            sensitivity = serializedObject.FindProperty("sensitivity");
            inputPerPart = serializedObject.FindProperty("inputPerPart");
            invertDirection = serializedObject.FindProperty("invertDirection");
            partCooldown = serializedObject.FindProperty("partCooldown");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(animator);
            EditorGUILayout.PropertyField(layerIndex);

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

                EditorGUILayout.BeginVertical(
                    EditorStyles.helpBox
                );

                EditorGUILayout.LabelField(
                    $"Part {i + 1}",
                    EditorStyles.boldLabel
                );

                EditorGUILayout.PropertyField(
                    animationName,
                    new GUIContent("Animation Name")
                );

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

                if (animationName != null)
                    animationName.stringValue = string.Empty;
            }
        }
    }
}
#endif
