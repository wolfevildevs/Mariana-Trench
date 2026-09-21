#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Game.Sanity.Effects.Editor
{
    [CustomEditor(typeof(SanityEffectsDirector))]
    public sealed class SanityEffectsDirectorEditor : UnityEditor.Editor
    {
        private bool _eventsOpen;
        private bool _hallucinationOpen;
        private bool _advancedAudioOpen;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.HelpBox(
                "Vision-only design: this system never changes camera position, rotation, FOV, shake, aim, or player-controller camera state. Visual effects are applied only through the scene Volume/Post Processing component.",
                MessageType.Info);

            EditorGUILayout.LabelField("1. Core", EditorStyles.boldLabel);
            Draw("sanityController");
            Draw("phobiaController");
            Draw("playerTransform");
            Draw("viewCamera");
            EditorGUILayout.HelpBox("View Camera is optional and READ-ONLY. It is used only by hallucinations that must know whether the player is looking at them.", MessageType.None);

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("2. Vision Layer", EditorStyles.boldLabel);
            Draw("volumeComponent");
            EditorGUILayout.HelpBox("Assign the scene Volume/PostProcessVolume component once. Each ScriptableObject profile chooses the actual Volume Profile and its weight curve.", MessageType.None);

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("3. State Profiles", EditorStyles.boldLabel);
            Draw("stableProfile");
            Draw("distortedProfile");
            Draw("panicProfile");
            Draw("criticalProfile");

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("4. Optional Overlay Profiles", EditorStyles.boldLabel);
            Draw("enableInstantChangeEffects");
            if (serializedObject.FindProperty("enableInstantChangeEffects").boolValue)
            {
                Draw("instantDrainProfile");
                Draw("instantRecoveryProfile");
            }
            Draw("enablePhobiaEffects");
            if (serializedObject.FindProperty("enablePhobiaEffects").boolValue)
            {
                Draw("phobiaAttackProfile");
                Draw("phobiaRecoveryProfile");
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Open Profile Builder"))
            {
                SanityEffectsProfileBuilder.Open();
            }
            if (GUILayout.Button("Create & Assign Default Profiles"))
            {
                serializedObject.ApplyModifiedProperties();
                SanityEffectsProfileMenu.CreateAndAssignDefaultProfiles((SanityEffectsDirector)target);
                serializedObject.Update();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8f);
            _eventsOpen = EditorGUILayout.Foldout(_eventsOpen, "5. Scene Event Bindings", true);
            if (_eventsOpen)
            {
                EditorGUI.indentLevel++;
                Draw("eventBindings");
                EditorGUI.indentLevel--;
            }

            _hallucinationOpen = EditorGUILayout.Foldout(_hallucinationOpen, "Hallucination Setup", true);
            if (_hallucinationOpen)
            {
                EditorGUI.indentLevel++;
                Draw("defaultHallucinationAnchors");
                Draw("transformGroupBindings");
                EditorGUI.indentLevel--;
            }

            _advancedAudioOpen = EditorGUILayout.Foldout(_advancedAudioOpen, "Advanced Audio Sources", true);
            if (_advancedAudioOpen)
            {
                EditorGUI.indentLevel++;
                Draw("audioSourceBindings");
                EditorGUI.indentLevel--;
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void Draw(string name)
        {
            SerializedProperty property = serializedObject.FindProperty(name);
            if (property != null) EditorGUILayout.PropertyField(property, true);
        }
    }
}
#endif
