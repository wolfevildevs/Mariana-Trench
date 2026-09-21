#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace Game.Sanity.Effects.Editor
{
    [CustomEditor(typeof(SanityEffectsProfile))]
    public sealed class SanityEffectsProfileEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField("Sanity Effects Profile", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("profileKind"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("enabled"));

            if (!serializedObject.FindProperty("enabled").boolValue)
            {
                EditorGUILayout.HelpBox("This profile is disabled. Nothing inside it will run.", MessageType.Info);
                serializedObject.ApplyModifiedProperties();
                return;
            }

            EditorGUILayout.Space(8f);
            DrawProfileAddons();

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Effects", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Only effects and options that you explicitly add are active. Hidden settings are ignored by runtime.",
                MessageType.Info);

            DrawVisionEffect();
            DrawAudioEffects();
            DrawHallucinationEffects();

            EditorGUILayout.Space(8f);
            if (GUILayout.Button("+ Add Effect", GUILayout.Height(26f)))
            {
                ShowAddEffectMenu();
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawProfileAddons()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Profile Options", EditorStyles.boldLabel);

            SerializedProperty flags = serializedObject.FindProperty("profileAddons");
            SanityProfileAddon value = (SanityProfileAddon)flags.intValue;

            if (value == SanityProfileAddon.None)
            {
                EditorGUILayout.LabelField("No optional profile behaviour added.", EditorStyles.miniLabel);
            }

            if (Has(flags, SanityProfileAddon.AutoStopDuration))
            {
                DrawAddonBox("Auto Stop Duration", () =>
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("profileDuration"));
                }, () => RemoveFlag(flags, SanityProfileAddon.AutoStopDuration));
            }

            if (Has(flags, SanityProfileAddon.OnEnterEvents))
            {
                DrawAddonBox("On Enter Events", () =>
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("onEnterEvents"), true);
                }, () => RemoveFlag(flags, SanityProfileAddon.OnEnterEvents));
            }

            if (Has(flags, SanityProfileAddon.OnExitEvents))
            {
                DrawAddonBox("On Exit Events", () =>
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("onExitEvents"), true);
                }, () => RemoveFlag(flags, SanityProfileAddon.OnExitEvents));
            }

            if (Has(flags, SanityProfileAddon.FullyActiveEvents))
            {
                DrawAddonBox("Fully Active Events", () =>
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("fullyActiveDelay"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("onFullyActiveEvents"), true);
                }, () => RemoveFlag(flags, SanityProfileAddon.FullyActiveEvents));
            }

            if (GUILayout.Button("+ Add Profile Option"))
            {
                GenericMenu menu = new GenericMenu();
                AddMenuItemIfMissing(menu, flags, SanityProfileAddon.AutoStopDuration, "Auto Stop Duration");
                AddMenuItemIfMissing(menu, flags, SanityProfileAddon.OnEnterEvents, "On Enter Events");
                AddMenuItemIfMissing(menu, flags, SanityProfileAddon.OnExitEvents, "On Exit Events");
                AddMenuItemIfMissing(menu, flags, SanityProfileAddon.FullyActiveEvents, "Fully Active Events");
                ShowOrDisabled(menu);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawVisionEffect()
        {
            SerializedProperty volume = serializedObject.FindProperty("volume");
            SerializedProperty enabled = volume.FindPropertyRelative("enabled");
            if (!enabled.boolValue) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            DrawEffectHeader("Vision / Post Processing", () =>
            {
                enabled.boolValue = false;
                volume.FindPropertyRelative("volumeAddons").intValue = 0;
            });

            EditorGUILayout.PropertyField(volume.FindPropertyRelative("volumeProfile"), new GUIContent("Volume Profile"));
            EditorGUILayout.PropertyField(volume.FindPropertyRelative("targetWeight"), new GUIContent("Target Weight"));

            DrawCommonAddons(volume, EffectKind.Volume);
            DrawVolumeAddons(volume);
            DrawAddOptionButton(volume, EffectKind.Volume);
            EditorGUILayout.EndVertical();
        }

        private void DrawAudioEffects()
        {
            SerializedProperty section = serializedObject.FindProperty("audio");
            SerializedProperty list = section.FindPropertyRelative("effects");
            if (list.arraySize <= 0) return;

            section.FindPropertyRelative("enabled").boolValue = true;

            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty effect = list.GetArrayElementAtIndex(i);
                effect.FindPropertyRelative("enabled").boolValue = true;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                string name = effect.FindPropertyRelative("displayName").stringValue;
                if (string.IsNullOrWhiteSpace(name)) name = "Audio " + (i + 1);

                int captured = i;
                DrawEffectHeader("Audio: " + name, () =>
                {
                    list.DeleteArrayElementAtIndex(captured);
                    if (list.arraySize == 0) section.FindPropertyRelative("enabled").boolValue = false;
                    serializedObject.ApplyModifiedProperties();
                    GUIUtility.ExitGUI();
                });

                EditorGUILayout.PropertyField(effect.FindPropertyRelative("displayName"), new GUIContent("Name"));
                EditorGUILayout.PropertyField(effect.FindPropertyRelative("playbackMode"), new GUIContent("Playback"));
                EditorGUILayout.PropertyField(effect.FindPropertyRelative("clips"), true);
                EditorGUILayout.PropertyField(effect.FindPropertyRelative("volume"), new GUIContent("Volume"));

                DrawCommonAddons(effect, EffectKind.Audio);
                DrawAudioAddons(effect);
                DrawAddOptionButton(effect, EffectKind.Audio);
                EditorGUILayout.EndVertical();
            }
        }

        private void DrawHallucinationEffects()
        {
            SerializedProperty section = serializedObject.FindProperty("hallucinations");
            SerializedProperty list = section.FindPropertyRelative("effects");
            if (list.arraySize <= 0) return;

            section.FindPropertyRelative("enabled").boolValue = true;

            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty effect = list.GetArrayElementAtIndex(i);
                effect.FindPropertyRelative("enabled").boolValue = true;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                string name = effect.FindPropertyRelative("displayName").stringValue;
                if (string.IsNullOrWhiteSpace(name)) name = "Hallucination " + (i + 1);

                int captured = i;
                DrawEffectHeader("Hallucination: " + name, () =>
                {
                    list.DeleteArrayElementAtIndex(captured);
                    if (list.arraySize == 0) section.FindPropertyRelative("enabled").boolValue = false;
                    serializedObject.ApplyModifiedProperties();
                    GUIUtility.ExitGUI();
                });

                EditorGUILayout.PropertyField(effect.FindPropertyRelative("displayName"), new GUIContent("Name"));
                EditorGUILayout.PropertyField(effect.FindPropertyRelative("playbackMode"), new GUIContent("Playback"));
                EditorGUILayout.PropertyField(effect.FindPropertyRelative("prefabs"), true);
                EditorGUILayout.PropertyField(effect.FindPropertyRelative("spawnMode"), new GUIContent("Spawn Mode"));

                SanityHallucinationSpawnMode spawnMode =
                    (SanityHallucinationSpawnMode)effect.FindPropertyRelative("spawnMode").enumValueIndex;
                if (spawnMode == SanityHallucinationSpawnMode.AroundPlayer)
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("minRadius"), new GUIContent("Min Radius"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("maxRadius"), new GUIContent("Max Radius"));
                }

                EditorGUILayout.PropertyField(effect.FindPropertyRelative("instanceLifetime"), new GUIContent("Lifetime"));

                DrawCommonAddons(effect, EffectKind.Hallucination);
                DrawHallucinationAddons(effect);
                DrawAddOptionButton(effect, EffectKind.Hallucination);
                EditorGUILayout.EndVertical();
            }
        }

        private void DrawCommonAddons(SerializedProperty effect, EffectKind kind)
        {
            SerializedProperty flags = effect.FindPropertyRelative("addons");

            if (Has(flags, SanityEffectAddon.StartDelay))
            {
                DrawAddonBox("Start Delay", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("startDelay"));
                }, () => RemoveFlag(flags, SanityEffectAddon.StartDelay));
            }

            if (Has(flags, SanityEffectAddon.RandomStartDelay))
            {
                DrawAddonBox("Random Start Delay", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("minStartDelay"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("maxStartDelay"));
                }, () => RemoveFlag(flags, SanityEffectAddon.RandomStartDelay));
            }

            if (Has(flags, SanityEffectAddon.CustomDuration))
            {
                DrawAddonBox("Custom Duration", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("duration"));
                }, () => RemoveFlag(flags, SanityEffectAddon.CustomDuration));
            }

            if (Has(flags, SanityEffectAddon.RandomDuration))
            {
                DrawAddonBox("Random Duration", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("minDuration"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("maxDuration"));
                }, () => RemoveFlag(flags, SanityEffectAddon.RandomDuration));
            }

            if (Has(flags, SanityEffectAddon.Fade))
            {
                DrawAddonBox("Fade", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("fadeIn"), new GUIContent("Fade In"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("fadeOut"), new GUIContent("Fade Out"));
                }, () => RemoveFlag(flags, SanityEffectAddon.Fade));
            }

            if (Has(flags, SanityEffectAddon.Cooldown))
            {
                DrawAddonBox("Cooldown", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("cooldown"));
                }, () => RemoveFlag(flags, SanityEffectAddon.Cooldown));
            }

            if (Has(flags, SanityEffectAddon.RepeatInterval))
            {
                DrawAddonBox("Repeat Interval", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("repeatMinInterval"), new GUIContent("Min Interval"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("repeatMaxInterval"), new GUIContent("Max Interval"));
                }, () => RemoveFlag(flags, SanityEffectAddon.RepeatInterval));
            }

            if (Has(flags, SanityEffectAddon.PlayChance))
            {
                DrawAddonBox("Play Chance", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("playChance"));
                }, () => RemoveFlag(flags, SanityEffectAddon.PlayChance));
            }

            if (Has(flags, SanityEffectAddon.ExclusiveGroup))
            {
                DrawAddonBox("Exclusive Group / Priority", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("exclusiveGroup"), new GUIContent("Group"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("priority"));
                }, () => RemoveFlag(flags, SanityEffectAddon.ExclusiveGroup));
            }

            if (Has(flags, SanityEffectAddon.CompleteOneShotOnStateExit))
            {
                DrawAddonBox("Complete One Shot On State Exit", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("completeCurrentOneShotOnStateExit"), new GUIContent("Complete Current One Shot"));
                }, () => RemoveFlag(flags, SanityEffectAddon.CompleteOneShotOnStateExit));
            }

            if (Has(flags, SanityEffectAddon.Events))
            {
                DrawAddonBox("Effect Events", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("onStartEvents"), true);
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("onCompleteEvents"), true);
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("onStopEvents"), true);
                }, () => RemoveFlag(flags, SanityEffectAddon.Events));
            }
        }

        private void DrawVolumeAddons(SerializedProperty effect)
        {
            SerializedProperty flags = effect.FindPropertyRelative("volumeAddons");
            if (Has(flags, SanityVolumeAddon.WeightCurve))
            {
                DrawAddonBox("Weight Curve", () => DrawCurve(effect.FindPropertyRelative("weightCurve")),
                    () => RemoveFlag(flags, SanityVolumeAddon.WeightCurve));
            }
        }

        private void DrawAudioAddons(SerializedProperty effect)
        {
            SerializedProperty flags = effect.FindPropertyRelative("audioAddons");

            if (Has(flags, SanityAudioAddon.AudioSourceBinding))
            {
                DrawAddonBox("Audio Source Binding", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("audioSourceBindingId"), new GUIContent("Binding Id"));
                }, () => RemoveFlag(flags, SanityAudioAddon.AudioSourceBinding));
            }

            if (Has(flags, SanityAudioAddon.SpatialBlend))
            {
                DrawAddonBox("3D / Spatial Blend", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("spatialBlend"));
                }, () => RemoveFlag(flags, SanityAudioAddon.SpatialBlend));
            }

            if (Has(flags, SanityAudioAddon.RandomVolume))
            {
                DrawAddonBox("Random Volume", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("minVolume"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("maxVolume"));
                }, () => RemoveFlag(flags, SanityAudioAddon.RandomVolume));
            }

            if (Has(flags, SanityAudioAddon.Pitch))
            {
                DrawAddonBox("Pitch", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("pitch"));
                }, () => RemoveFlag(flags, SanityAudioAddon.Pitch));
            }

            if (Has(flags, SanityAudioAddon.RandomPitch))
            {
                DrawAddonBox("Random Pitch", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("minPitch"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("maxPitch"));
                }, () => RemoveFlag(flags, SanityAudioAddon.RandomPitch));
            }

            if (Has(flags, SanityAudioAddon.RandomPosition))
            {
                DrawAddonBox("Random Position Around Player", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("randomPositionRadius"), new GUIContent("Radius"));
                    EditorGUILayout.HelpBox("Uses a runtime AudioSource so PlayerRoot or another bound object is never moved.", MessageType.None);
                }, () => RemoveFlag(flags, SanityAudioAddon.RandomPosition));
            }

            if (Has(flags, SanityAudioAddon.LocalPositionOffset))
            {
                DrawAddonBox("Local Position Offset", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("localPositionOffset"));
                }, () => RemoveFlag(flags, SanityAudioAddon.LocalPositionOffset));
            }

            if (Has(flags, SanityAudioAddon.VolumeCurve))
            {
                DrawAddonBox("Volume Curve", () => DrawCurve(effect.FindPropertyRelative("volumeCurve")),
                    () => RemoveFlag(flags, SanityAudioAddon.VolumeCurve));
            }

            if (Has(flags, SanityAudioAddon.PitchCurve))
            {
                DrawAddonBox("Pitch Curve", () => DrawCurve(effect.FindPropertyRelative("pitchCurve")),
                    () => RemoveFlag(flags, SanityAudioAddon.PitchCurve));
            }
        }

        private void DrawHallucinationAddons(SerializedProperty effect)
        {
            SerializedProperty flags = effect.FindPropertyRelative("hallucinationAddons");

            if (Has(flags, SanityHallucinationAddon.AnchorGroup))
            {
                DrawAddonBox("Anchor Group", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("anchorGroupId"), new GUIContent("Group Id"));
                }, () => RemoveFlag(flags, SanityHallucinationAddon.AnchorGroup));
            }

            if (Has(flags, SanityHallucinationAddon.VerticalOffset))
            {
                DrawAddonBox("Vertical Offset", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("verticalOffset"));
                }, () => RemoveFlag(flags, SanityHallucinationAddon.VerticalOffset));
            }

            if (Has(flags, SanityHallucinationAddon.FacePlayer))
            {
                DrawAddonBox("Face Player", () =>
                {
                    EditorGUILayout.LabelField("The spawned hallucination rotates to face the player.", EditorStyles.wordWrappedMiniLabel);
                }, () => RemoveFlag(flags, SanityHallucinationAddon.FacePlayer));
            }

            if (Has(flags, SanityHallucinationAddon.AlignToGround))
            {
                DrawAddonBox("Align To Ground", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("groundMask"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("groundRayHeight"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("groundRayDistance"));
                }, () => RemoveFlag(flags, SanityHallucinationAddon.AlignToGround));
            }

            if (Has(flags, SanityHallucinationAddon.KeepAliveOnStateExit))
            {
                DrawAddonBox("Keep Alive On State Exit", () =>
                {
                    EditorGUILayout.LabelField("If the state ends first, the spawned object may finish its remaining lifetime.", EditorStyles.wordWrappedMiniLabel);
                }, () => RemoveFlag(flags, SanityHallucinationAddon.KeepAliveOnStateExit));
            }

            if (Has(flags, SanityHallucinationAddon.DisappearWhenLookedAt))
            {
                DrawAddonBox("Disappear When Looked At", () =>
                {
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("lookAngle"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("lookHoldSeconds"));
                    EditorGUILayout.PropertyField(effect.FindPropertyRelative("requireLineOfSight"));
                    if (effect.FindPropertyRelative("requireLineOfSight").boolValue)
                    {
                        EditorGUILayout.PropertyField(effect.FindPropertyRelative("lineOfSightMask"));
                    }
                }, () => RemoveFlag(flags, SanityHallucinationAddon.DisappearWhenLookedAt));
            }
        }

        private void DrawAddOptionButton(SerializedProperty effect, EffectKind kind)
        {
            if (GUILayout.Button("+ Add Option"))
            {
                GenericMenu menu = new GenericMenu();
                SerializedProperty common = effect.FindPropertyRelative("addons");
                SanityEffectPlaybackMode playback = (SanityEffectPlaybackMode)effect.FindPropertyRelative("playbackMode").enumValueIndex;

                AddCommonMenu(menu, common, playback, kind);

                if (kind == EffectKind.Volume)
                {
                    SerializedProperty flags = effect.FindPropertyRelative("volumeAddons");
                    AddMenuItemIfMissing(menu, flags, SanityVolumeAddon.WeightCurve, "Vision/Weight Curve", () => EnableCurve(effect.FindPropertyRelative("weightCurve")));
                }
                else if (kind == EffectKind.Audio)
                {
                    SerializedProperty flags = effect.FindPropertyRelative("audioAddons");
                    AddMenuItemIfMissing(menu, flags, SanityAudioAddon.AudioSourceBinding, "Audio/Audio Source Binding");
                    AddMenuItemIfMissing(menu, flags, SanityAudioAddon.SpatialBlend, "Audio/3D Spatial Blend");
                    AddMenuItemIfMissing(menu, flags, SanityAudioAddon.RandomVolume, "Audio/Random Volume");
                    AddMenuItemIfMissing(menu, flags, SanityAudioAddon.Pitch, "Audio/Pitch");
                    AddMenuItemIfMissing(menu, flags, SanityAudioAddon.RandomPitch, "Audio/Random Pitch");
                    AddMenuItemIfMissing(menu, flags, SanityAudioAddon.RandomPosition, "Audio/Random Position Around Player");
                    AddMenuItemIfMissing(menu, flags, SanityAudioAddon.LocalPositionOffset, "Audio/Local Position Offset");
                    AddMenuItemIfMissing(menu, flags, SanityAudioAddon.VolumeCurve, "Audio/Volume Curve", () => EnableCurve(effect.FindPropertyRelative("volumeCurve")));
                    AddMenuItemIfMissing(menu, flags, SanityAudioAddon.PitchCurve, "Audio/Pitch Curve", () => EnableCurve(effect.FindPropertyRelative("pitchCurve")));
                }
                else if (kind == EffectKind.Hallucination)
                {
                    SerializedProperty flags = effect.FindPropertyRelative("hallucinationAddons");
                    AddMenuItemIfMissing(menu, flags, SanityHallucinationAddon.AnchorGroup, "Hallucination/Anchor Group");
                    AddMenuItemIfMissing(menu, flags, SanityHallucinationAddon.VerticalOffset, "Hallucination/Vertical Offset");
                    AddMenuItemIfMissing(menu, flags, SanityHallucinationAddon.FacePlayer, "Hallucination/Face Player");
                    AddMenuItemIfMissing(menu, flags, SanityHallucinationAddon.AlignToGround, "Hallucination/Align To Ground");
                    AddMenuItemIfMissing(menu, flags, SanityHallucinationAddon.KeepAliveOnStateExit, "Hallucination/Keep Alive On State Exit");
                    AddMenuItemIfMissing(menu, flags, SanityHallucinationAddon.DisappearWhenLookedAt, "Hallucination/Disappear When Looked At");
                }

                ShowOrDisabled(menu);
            }
        }

        private void AddCommonMenu(GenericMenu menu, SerializedProperty flags, SanityEffectPlaybackMode playback, EffectKind kind)
        {
            AddMenuItemIfMissing(menu, flags, SanityEffectAddon.StartDelay, "Timing/Start Delay",
                () => RemoveFlag(flags, SanityEffectAddon.RandomStartDelay));
            AddMenuItemIfMissing(menu, flags, SanityEffectAddon.RandomStartDelay, "Timing/Random Start Delay",
                () => RemoveFlag(flags, SanityEffectAddon.StartDelay));

            if (kind != EffectKind.Volume && playback != SanityEffectPlaybackMode.Loop)
            {
                AddMenuItemIfMissing(menu, flags, SanityEffectAddon.CustomDuration, "Timing/Custom Duration",
                    () => RemoveFlag(flags, SanityEffectAddon.RandomDuration));
                AddMenuItemIfMissing(menu, flags, SanityEffectAddon.RandomDuration, "Timing/Random Duration",
                    () => RemoveFlag(flags, SanityEffectAddon.CustomDuration));
            }

            AddMenuItemIfMissing(menu, flags, SanityEffectAddon.Fade, "Timing/Fade In & Out");

            if (playback == SanityEffectPlaybackMode.RepeatRandomly)
            {
                AddMenuItemIfMissing(menu, flags, SanityEffectAddon.RepeatInterval, "Timing/Repeat Interval");
                AddMenuItemIfMissing(menu, flags, SanityEffectAddon.Cooldown, "Timing/Cooldown");
            }

            AddMenuItemIfMissing(menu, flags, SanityEffectAddon.PlayChance, "Randomization/Play Chance");

            if (kind != EffectKind.Volume)
            {
                AddMenuItemIfMissing(menu, flags, SanityEffectAddon.ExclusiveGroup, "Advanced/Exclusive Group & Priority");
            }

            if (playback == SanityEffectPlaybackMode.OneShot)
            {
                AddMenuItemIfMissing(menu, flags, SanityEffectAddon.CompleteOneShotOnStateExit, "State Exit/Complete One Shot On Exit");
            }

            AddMenuItemIfMissing(menu, flags, SanityEffectAddon.Events, "Events/On Start, Complete, Stop");
        }

        private void ShowAddEffectMenu()
        {
            GenericMenu menu = new GenericMenu();

            SerializedProperty volume = serializedObject.FindProperty("volume");
            if (!volume.FindPropertyRelative("enabled").boolValue)
            {
                menu.AddItem(new GUIContent("Vision / Post Processing"), false, () =>
                {
                    serializedObject.Update();
                    SerializedProperty v = serializedObject.FindProperty("volume");
                    v.FindPropertyRelative("enabled").boolValue = true;
                    v.FindPropertyRelative("playbackMode").enumValueIndex = (int)SanityEffectPlaybackMode.Loop;
                    serializedObject.ApplyModifiedProperties();
                    Repaint();
                });
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Vision / Post Processing (already added)"));
            }

            menu.AddItem(new GUIContent("Audio"), false, AddAudioEffect);
            menu.AddItem(new GUIContent("Hallucination"), false, AddHallucinationEffect);
            menu.ShowAsContext();
        }

        private void AddAudioEffect()
        {
            serializedObject.Update();
            SerializedProperty section = serializedObject.FindProperty("audio");
            SerializedProperty list = section.FindPropertyRelative("effects");
            int i = list.arraySize;
            list.InsertArrayElementAtIndex(i);
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            ResetAudioElement(e, i + 1);
            section.FindPropertyRelative("enabled").boolValue = true;
            serializedObject.ApplyModifiedProperties();
            Repaint();
        }

        private void AddHallucinationEffect()
        {
            serializedObject.Update();
            SerializedProperty section = serializedObject.FindProperty("hallucinations");
            SerializedProperty list = section.FindPropertyRelative("effects");
            int i = list.arraySize;
            list.InsertArrayElementAtIndex(i);
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            ResetHallucinationElement(e, i + 1);
            section.FindPropertyRelative("enabled").boolValue = true;
            serializedObject.ApplyModifiedProperties();
            Repaint();
        }

        private static void ResetAudioElement(SerializedProperty e, int number)
        {
            e.FindPropertyRelative("displayName").stringValue = "Audio " + number;
            e.FindPropertyRelative("enabled").boolValue = true;
            e.FindPropertyRelative("playbackMode").enumValueIndex = (int)SanityEffectPlaybackMode.OneShot;
            e.FindPropertyRelative("addons").intValue = 0;
            e.FindPropertyRelative("audioAddons").intValue = 0;
            e.FindPropertyRelative("clips").ClearArray();
            e.FindPropertyRelative("volume").floatValue = 1f;
            e.FindPropertyRelative("pitch").floatValue = 1f;
            e.FindPropertyRelative("volumeCurve").FindPropertyRelative("enabled").boolValue = false;
            e.FindPropertyRelative("pitchCurve").FindPropertyRelative("enabled").boolValue = false;
        }

        private static void ResetHallucinationElement(SerializedProperty e, int number)
        {
            e.FindPropertyRelative("displayName").stringValue = "Hallucination " + number;
            e.FindPropertyRelative("enabled").boolValue = true;
            e.FindPropertyRelative("playbackMode").enumValueIndex = (int)SanityEffectPlaybackMode.OneShot;
            e.FindPropertyRelative("addons").intValue = 0;
            e.FindPropertyRelative("hallucinationAddons").intValue = 0;
            e.FindPropertyRelative("prefabs").ClearArray();
            e.FindPropertyRelative("instanceLifetime").floatValue = 5f;
        }

        private void DrawCurve(SerializedProperty curve)
        {
            curve.FindPropertyRelative("enabled").boolValue = true;
            EditorGUILayout.PropertyField(curve.FindPropertyRelative("input"));
            EditorGUILayout.PropertyField(curve.FindPropertyRelative("blendMode"));
            EditorGUILayout.PropertyField(curve.FindPropertyRelative("wrapMode"));
            EditorGUILayout.PropertyField(curve.FindPropertyRelative("curveDuration"));
            EditorGUILayout.PropertyField(curve.FindPropertyRelative("curve"));
        }

        private static void EnableCurve(SerializedProperty curve)
        {
            if (curve != null) curve.FindPropertyRelative("enabled").boolValue = true;
        }

        private void DrawEffectHeader(string title, Action remove)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            if (GUILayout.Button("Remove", GUILayout.Width(70f))) remove();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawAddonBox(string title, Action drawBody, Action remove)
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(title, EditorStyles.miniBoldLabel);
            if (GUILayout.Button("×", GUILayout.Width(24f))) remove();
            EditorGUILayout.EndHorizontal();
            drawBody();
            EditorGUILayout.EndVertical();
        }

        private void ShowOrDisabled(GenericMenu menu)
        {
            menu.ShowAsContext();
        }

        private static bool Has<T>(SerializedProperty flags, T value) where T : Enum
        {
            int bit = Convert.ToInt32(value);
            return (flags.intValue & bit) != 0;
        }

        private void RemoveFlag<T>(SerializedProperty flags, T value) where T : Enum
        {
            flags.intValue &= ~Convert.ToInt32(value);

            // Curves have a legacy enabled flag; turn it off when the add-on is removed.
            string path = flags.propertyPath;
            if (typeof(T) == typeof(SanityVolumeAddon) && Convert.ToInt32(value) == (int)SanityVolumeAddon.WeightCurve)
            {
                SerializedProperty parent = serializedObject.FindProperty(path.Replace(".volumeAddons", ""));
                if (parent != null) parent.FindPropertyRelative("weightCurve").FindPropertyRelative("enabled").boolValue = false;
            }
            else if (typeof(T) == typeof(SanityAudioAddon))
            {
                SerializedProperty parent = serializedObject.FindProperty(path.Replace(".audioAddons", ""));
                int v = Convert.ToInt32(value);
                if (parent != null && v == (int)SanityAudioAddon.VolumeCurve)
                    parent.FindPropertyRelative("volumeCurve").FindPropertyRelative("enabled").boolValue = false;
                if (parent != null && v == (int)SanityAudioAddon.PitchCurve)
                    parent.FindPropertyRelative("pitchCurve").FindPropertyRelative("enabled").boolValue = false;
            }
        }

        private void AddMenuItemIfMissing<T>(GenericMenu menu, SerializedProperty flags, T value, string label, Action afterAdd = null) where T : Enum
        {
            if (Has(flags, value)) return;

            string path = flags.propertyPath;
            int bit = Convert.ToInt32(value);
            menu.AddItem(new GUIContent(label), false, () =>
            {
                serializedObject.Update();
                SerializedProperty current = serializedObject.FindProperty(path);
                current.intValue |= bit;
                if (afterAdd != null) afterAdd();
                serializedObject.ApplyModifiedProperties();
                Repaint();
            });
        }

        private enum EffectKind
        {
            Volume,
            Audio,
            Hallucination
        }
    }
}
#endif
