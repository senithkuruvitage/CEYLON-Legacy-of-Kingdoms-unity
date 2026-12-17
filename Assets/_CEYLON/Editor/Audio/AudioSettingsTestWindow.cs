using UnityEditor;
using UnityEngine;
using Ceylon.Core;

namespace Ceylon.EditorTools
{
    public sealed class AudioSettingsTestWindow : EditorWindow
    {
        [MenuItem("CEYLON/Testing/Audio Settings")]
        public static void Open()
        {
            GetWindow<AudioSettingsTestWindow>(
                "CEYLON Audio"
            );
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);

            EditorGUILayout.LabelField(
                "CEYLON — Audio Settings",
                EditorStyles.boldLabel
            );

            EditorGUILayout.Space(10);

            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox(
                    "Enter Play Mode to test audio settings.",
                    MessageType.Info
                );

                return;
            }

            SettingsManager manager =
                SettingsManager.Instance;

            if (manager == null)
            {
                EditorGUILayout.HelpBox(
                    "SettingsManager is not initialized.",
                    MessageType.Warning
                );

                return;
            }

            GameSettings settings = manager.Settings;

            EditorGUI.BeginChangeCheck();

            float master = EditorGUILayout.Slider(
                "Master Volume",
                settings.masterVolume,
                0f, 1f
            );

            float music = EditorGUILayout.Slider(
                "Music Volume",
                settings.musicVolume,
                0f, 1f
            );

            float ambience = EditorGUILayout.Slider(
                "Ambience Volume",
                settings.ambienceVolume,
                0f, 1f
            );

            float effects = EditorGUILayout.Slider(
                "Effects Volume",
                settings.effectsVolume,
                0f, 1f
            );

            if (EditorGUI.EndChangeCheck())
            {
                manager.SetAudioVolumes(
                    master,
                    music,
                    ambience,
                    effects
                );
            }

            EditorGUILayout.Space(15);

            if (GUILayout.Button(
                manager.IsMuted()
                    ? "Unmute Audio"
                    : "Mute Audio",
                GUILayout.Height(32)))
            {
                manager.SetMuted(
                    !manager.IsMuted()
                );
            }

            if (GUILayout.Button(
                "Reset Audio Settings",
                GUILayout.Height(32)))
            {
                manager.ResetAudioSettings();
            }

            EditorGUILayout.Space(10);

            EditorGUILayout.HelpBox(
                "Volume settings are saved automatically. " +
                "Mute is saved.",
                MessageType.Info
            );
        }
    }
}
