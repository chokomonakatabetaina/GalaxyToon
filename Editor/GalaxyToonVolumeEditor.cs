using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

namespace GalaxyToon.Editor
{
    [CustomEditor(typeof(GalaxyToonVolume))]
    public sealed class GalaxyToonVolumeEditor : VolumeComponentEditor
    {
        private static readonly (GalaxyToonTimeOfDay preset, string ja, string en)[] Presets =
        {
            (GalaxyToonTimeOfDay.Default, "標準", "Default"),
            (GalaxyToonTimeOfDay.Sunrise, "朝", "Sunrise"),
            (GalaxyToonTimeOfDay.Day, "昼", "Day"),
            (GalaxyToonTimeOfDay.Sunset, "夕方", "Sunset"),
            (GalaxyToonTimeOfDay.Night, "夜", "Night"),
            (GalaxyToonTimeOfDay.Rainy, "雨", "Rainy"),
        };

        public override void OnInspectorGUI()
        {
            EditorGUILayout.LabelField(GalaxyToonText.L("時間帯のプリセット", "Time-of-Day Presets"), EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (var (preset, ja, en) in Presets)
                {
                    if (!GUILayout.Button(GalaxyToonText.L(ja, en))) continue;
                    var volume = (GalaxyToonVolume)target;
                    Undo.RecordObject(volume, "GalaxyToon Volume Preset");
                    volume.ApplyPreset(preset);
                    EditorUtility.SetDirty(volume);
                }
            }
            EditorGUILayout.Space();
            base.OnInspectorGUI();
        }
    }
}
