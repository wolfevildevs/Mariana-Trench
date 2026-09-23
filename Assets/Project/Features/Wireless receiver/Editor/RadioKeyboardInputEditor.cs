#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using HorrorGame.RadioSystem.Input;

namespace HorrorGame.RadioSystem.Editor
{
    [CustomEditor(typeof(RadioKeyboardInput))]
    public sealed class RadioKeyboardInputEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "The project is using the New Input System only. Direct KeyCode polling is unavailable. " +
                "Bind your Input Action / PlayerInput UnityEvent to RadioKeyboardInput.ToggleRadio().",
                MessageType.Info);
#elif ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Active Input Handling is set to Both. Direct keyboard polling works, and you can also bind " +
                "a New Input System action to ToggleRadio().",
                MessageType.None);
#endif
        }
    }
}
#endif
