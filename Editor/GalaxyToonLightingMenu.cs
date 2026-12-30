using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GalaxyToon.Editor
{
    /// <summary>ライトの JSON(GalaxyToonLighting)から、開いているシーンにライトの組みを作る。いまのシーンのライトを JSON に書き出す。</summary>
    internal static class GalaxyToonLightingMenu
    {
        [MenuItem("Tools/GalaxyToon/ライトの JSON からライトを組み立てる…", false, 70)]
        private static void BuildFromFile()
        {
            var path = EditorUtility.OpenFilePanel("ライトの JSON を選ぶ", "", "json");
            if (!string.IsNullOrEmpty(path)) Build(File.ReadAllText(path), Path.GetFileNameWithoutExtension(path));
        }

        [MenuItem("Assets/GalaxyToon/選んだライトの JSON からライトを組み立てる", false, 302)]
        private static void BuildFromSelection()
        {
            var asset = Selection.activeObject as TextAsset;
            if (asset != null) Build(asset.text, asset.name);
        }

        [MenuItem("Assets/GalaxyToon/選んだライトの JSON からライトを組み立てる", true)]
        private static bool CanBuildFromSelection() =>
            Selection.activeObject is TextAsset asset && asset.text.Contains(GalaxyToonLighting.KindName);

        [MenuItem("Tools/GalaxyToon/いまのシーンのライトを JSON に書き出す…", false, 71)]
        private static void ExportCurrent()
        {
            var path = EditorUtility.SaveFilePanel("ライトの JSON を書き出す", "", "lighting.json", "json");
            if (string.IsNullOrEmpty(path)) return;
            File.WriteAllText(path, GalaxyToonLighting.Capture(Path.GetFileNameWithoutExtension(path)).ToJson());
            Debug.Log("ライトの JSON を書き出しました：" + path);
        }

        private static void Build(string json, string fallbackName)
        {
            var lighting = GalaxyToonLighting.FromJson(json);
            if (lighting == null)
            {
                EditorUtility.DisplayDialog("GalaxyToon", "ライトの JSON ではありません。", "OK");
                return;
            }

            if (string.IsNullOrEmpty(lighting.name)) lighting.name = fallbackName;
            var existing = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional && l.isActiveAndEnabled).ToList();
            if (existing.Count > 0)
            {
                var answer = EditorUtility.DisplayDialogComplex("GalaxyToon",
                    $"シーンに平行光源が {existing.Count} 個あります。重なると明るくなりすぎます。いまの平行光源をオフにしますか？", "オフにする", "やめる", "そのまま足す");
                if (answer == 1) return;
                if (answer == 0)
                    foreach (var light in existing)
                    {
                        Undo.RecordObject(light.gameObject, "ライトをオフにする");
                        light.gameObject.SetActive(false);
                    }
            }

            var root = lighting.Build();
            Undo.RegisterCreatedObjectUndo(root, "ライトの組みを作る");
            Selection.activeGameObject = root;
            if (!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log($"ライトの組みを作りました：{root.name}（平行光源 {lighting.scene.lights.Count}）");
        }
    }
}
