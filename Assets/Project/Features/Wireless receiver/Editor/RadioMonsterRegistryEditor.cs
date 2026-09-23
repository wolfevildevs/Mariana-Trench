#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HorrorGame.RadioSystem.Detection;

namespace HorrorGame.RadioSystem.Editor
{
    /// <summary>
    /// Adds an optional, read-only runtime view of the monster IDs stored by
    /// RadioMonsterRegistry. The registry itself remains a HashSet at runtime;
    /// this editor does not duplicate or own gameplay data.
    /// </summary>
    [CustomEditor(typeof(RadioMonsterRegistry))]
    public sealed class RadioMonsterRegistryEditor : UnityEditor.Editor
    {
        private RadioMonsterRegistry _registry;

        private void OnEnable()
        {
            _registry = target as RadioMonsterRegistry;
            if (_registry != null)
                _registry.RegistryChanged += Repaint;
        }

        private void OnDisable()
        {
            if (_registry != null)
                _registry.RegistryChanged -= Repaint;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();

            if (_registry == null || !_registry.ShowRuntimeDebug)
                return;

            EditorGUILayout.Space(8f);
            DrawRuntimeDebug();
        }

        private void DrawRuntimeDebug()
        {
            EditorGUILayout.LabelField("Runtime Registry Debug", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.IntField("Registered Count", _registry.Count);
            }

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox(
                    "Registered monster IDs are runtime data. Enter Play Mode to inspect them here.",
                    MessageType.Info);
                return;
            }

            if (_registry.Count == 0)
            {
                EditorGUILayout.HelpBox("No monsters are registered yet.", MessageType.None);
                return;
            }

            List<string> ids = new List<string>(_registry.RegisteredIds);
            ids.Sort(StringComparer.Ordinal);

            EditorGUILayout.LabelField("Registered Monster IDs", EditorStyles.miniBoldLabel);
            using (new EditorGUI.IndentLevelScope())
            using (new EditorGUI.DisabledScope(true))
            {
                for (int i = 0; i < ids.Count; i++)
                    EditorGUILayout.TextField($"Element {i}", ids[i]);
            }
        }
    }
}
#endif
