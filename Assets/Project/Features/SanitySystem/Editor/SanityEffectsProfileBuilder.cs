#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Sanity.Effects.Editor
{
    public sealed class SanityEffectsProfileBuilder : EditorWindow
    {
        private SanityEffectsProfile _draft;
        private UnityEditor.Editor _draftEditor;
        private Vector2 _scroll;
        private string _suggestedName = "NewSanityEffects";

        [MenuItem("Tools/Sanity Effects/Profile Builder")]
        public static void Open()
        {
            GetWindow<SanityEffectsProfileBuilder>("Sanity Profile Builder");
        }

        private void OnEnable()
        {
            CreateNewDraft();
        }

        private void OnDisable()
        {
            DestroyDraft();
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Build a clean Sanity Effects Profile here. Only the effects/options you add are active. Export creates the final ScriptableObject .asset data file.",
                MessageType.Info);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("New Draft"))
            {
                CreateNewDraft();
            }

            if (GUILayout.Button("Load Selected Profile As Draft"))
            {
                LoadSelectedAsDraft();
            }
            EditorGUILayout.EndHorizontal();

            _suggestedName = EditorGUILayout.TextField("Export Name", _suggestedName);

            EditorGUILayout.Space(6f);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (_draftEditor != null)
            {
                _draftEditor.OnInspectorGUI();
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(8f);
            GUI.backgroundColor = new Color(0.65f, 1f, 0.65f);
            if (GUILayout.Button("Export Profile Asset", GUILayout.Height(32f)))
            {
                ExportDraft();
            }
            GUI.backgroundColor = Color.white;
        }

        private void CreateNewDraft()
        {
            DestroyDraft();

            _draft = CreateInstance<SanityEffectsProfile>();
            _draft.hideFlags = HideFlags.HideAndDontSave;
            _draft.profileKind = SanityEffectsProfileKind.Custom;
            _draft.enabled = true;
            _draft.name = "SanityEffectsProfile_Draft";
            _suggestedName = "NewSanityEffects";
            _draftEditor = UnityEditor.Editor.CreateEditor(_draft);
            Repaint();
        }

        private void LoadSelectedAsDraft()
        {
            SanityEffectsProfile selected = Selection.activeObject as SanityEffectsProfile;
            if (selected == null)
            {
                EditorUtility.DisplayDialog("Sanity Profile Builder", "Select a SanityEffectsProfile asset in the Project window first.", "OK");
                return;
            }

            DestroyDraft();
            _draft = Instantiate(selected);
            _draft.hideFlags = HideFlags.HideAndDontSave;
            _draft.name = selected.name + "_Draft";
            _suggestedName = selected.name + "_Copy";
            _draftEditor = UnityEditor.Editor.CreateEditor(_draft);
            Repaint();
        }

        private void ExportDraft()
        {
            if (_draft == null) return;

            string defaultName = string.IsNullOrWhiteSpace(_suggestedName) ? "SanityEffectsProfile" : _suggestedName.Trim();
            string path = EditorUtility.SaveFilePanelInProject(
                "Export Sanity Effects Profile",
                defaultName,
                "asset",
                "Choose where to save the generated profile data asset.",
                "Assets/Data/Sanity/Effects");

            if (string.IsNullOrEmpty(path)) return;

            SanityEffectsProfile asset = Instantiate(_draft);
            asset.hideFlags = HideFlags.None;
            asset.name = Path.GetFileNameWithoutExtension(path);

            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorGUIUtility.PingObject(asset);
            Selection.activeObject = asset;
        }

        private void DestroyDraft()
        {
            if (_draftEditor != null)
            {
                DestroyImmediate(_draftEditor);
                _draftEditor = null;
            }

            if (_draft != null)
            {
                DestroyImmediate(_draft);
                _draft = null;
            }
        }
    }
}
#endif
