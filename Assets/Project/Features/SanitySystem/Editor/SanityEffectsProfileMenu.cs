#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Game.Sanity.Effects.Editor
{
    public static class SanityEffectsProfileMenu
    {
        private const string RootFolder = "Assets/Data/Sanity/Effects";

        [MenuItem("Tools/Sanity Effects/Create & Assign Default Profiles")]
        public static void CreateAndAssignDefaultProfilesFromMenu()
        {
            SanityEffectsDirector director = null;
            if (Selection.activeGameObject != null)
            {
                director = Selection.activeGameObject.GetComponent<SanityEffectsDirector>();
            }

            CreateAndAssignDefaultProfiles(director);
        }

        public static void CreateAndAssignDefaultProfiles(SanityEffectsDirector director)
        {
            EnsureFolders();

            SanityEffectsProfile stable = CreateOrLoad("StableEffects.asset", SanityEffectsProfileKind.Stable, false);
            SanityEffectsProfile distorted = CreateOrLoad("DistortedEffects.asset", SanityEffectsProfileKind.Distorted, true);
            SanityEffectsProfile panic = CreateOrLoad("PanicEffects.asset", SanityEffectsProfileKind.Panic, true);
            SanityEffectsProfile critical = CreateOrLoad("CriticalEffects.asset", SanityEffectsProfileKind.Critical, true);
            SanityEffectsProfile instantDrain = CreateOrLoad("InstantDrainEffects.asset", SanityEffectsProfileKind.InstantDrain, true);
            SanityEffectsProfile instantRecovery = CreateOrLoad("InstantRecoveryEffects.asset", SanityEffectsProfileKind.InstantRecovery, true);
            SanityEffectsProfile phobiaAttack = CreateOrLoad("PhobiaAttackEffects.asset", SanityEffectsProfileKind.PhobiaAttack, true);
            SanityEffectsProfile phobiaRecovery = CreateOrLoad("PhobiaRecoveryEffects.asset", SanityEffectsProfileKind.PhobiaRecovery, true);

            if (director != null)
            {
                SerializedObject so = new SerializedObject(director);
                so.FindProperty("stableProfile").objectReferenceValue = stable;
                so.FindProperty("distortedProfile").objectReferenceValue = distorted;
                so.FindProperty("panicProfile").objectReferenceValue = panic;
                so.FindProperty("criticalProfile").objectReferenceValue = critical;
                so.FindProperty("instantDrainProfile").objectReferenceValue = instantDrain;
                so.FindProperty("instantRecoveryProfile").objectReferenceValue = instantRecovery;
                so.FindProperty("phobiaAttackProfile").objectReferenceValue = phobiaAttack;
                so.FindProperty("phobiaRecoveryProfile").objectReferenceValue = phobiaRecovery;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(director);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = panic;

            Debug.Log(director == null
                ? "Sanity Effects: Clean profile assets created in " + RootFolder + ". Add only the effects/options you want."
                : "Sanity Effects: Clean modular profiles created and assigned to " + director.name + ".");
        }

        private static SanityEffectsProfile CreateOrLoad(string fileName, SanityEffectsProfileKind kind, bool enabled)
        {
            string path = RootFolder + "/" + fileName;
            SanityEffectsProfile existing = AssetDatabase.LoadAssetAtPath<SanityEffectsProfile>(path);
            if (existing != null) return existing;

            SanityEffectsProfile profile = ScriptableObject.CreateInstance<SanityEffectsProfile>();
            profile.profileKind = kind;
            profile.enabled = enabled;
            profile.name = System.IO.Path.GetFileNameWithoutExtension(fileName);
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets/Data", "Sanity");
            EnsureFolder("Assets/Data/Sanity", "Effects");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
#endif
