using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static GalaxyToon.Editor.GalaxyToonText;

namespace GalaxyToon.Editor
{
    /// <summary>
    /// SSS(表面下散乱・逆光透け)用の「厚みマップ(_ThicknessMap)」をメッシュから自動で作る。
    /// 各頂点から法線の内側(-Normal)へ複数の光線(コーン状のレイ)を飛ばして反対側の面までの距離(肉厚)を測り、
    /// 耳たぶ・鼻先・指先・薄い布などの「薄い所 = 白(1)」、胴体・頭の中心などの「厚い所 = 黒/暗め」として UV 空間へ焼く。
    /// </summary>
    public sealed class GalaxyToonThicknessBaker : EditorWindow
    {
        private Renderer _target;
        private int _materialIndex;
        private int _resolution = 512;
        private float _maxThicknessCm = 4.5f;   // これ以上の厚みは「厚い(基本透け値)」とみなす距離(cm)
        private float _baseSkinValue = 0.25f;   // 厚い肌でも明暗境界の血色がうっすら乗る最低値(0 で完全に薄い部位だけ)
        private float _smoothness = 0.35f;      // 頂点ごとの厚みを隣の頂点となめらかに平均する強さ
        private string _savePath = "";
        private bool _applyToMaterial = true;
        private Texture2D _preview;
        private string _message;

        private static readonly int[] Resolutions = { 256, 512, 1024, 2048 };

        [MenuItem("Tools/GalaxyToon/厚みマップを作る (SSS・肌透け用)", false, 42)]
        public static void Open()
        {
            GetWindow<GalaxyToonThicknessBaker>(L("厚みマップ (SSS)", "Thickness Map (SSS)"));
        }

        private void OnSelectionChange()
        {
            if (Selection.activeGameObject != null
                && Selection.activeGameObject.TryGetComponent(out Renderer renderer)
                && renderer != _target)
            {
                _target = renderer;
                _materialIndex = 0;
                _savePath = "";
                Repaint();
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                L("メッシュの肉厚を測り、SSS 用の厚みマップ(白い所 = 耳・鼻先・指先など薄く透ける部位)を作ります。\nヒエラルキーで Renderer を選ぶか、下に入れてください。", "Measures the thickness of the mesh and creates a thickness map for SSS (white = thin, translucent parts such as ears, nose tip, and fingertips).\nSelect a Renderer in the Hierarchy or set it below."),
                MessageType.Info);
            EditorGUI.BeginChangeCheck();
            _target = (Renderer)EditorGUILayout.ObjectField(new GUIContent(L("対象の Renderer", "Target Renderer")), _target, typeof(Renderer), true);
            if (EditorGUI.EndChangeCheck())
            {
                _materialIndex = 0;
                _savePath = "";
            }
            if (_target == null)
            {
                return;
            }

            Material[] mats = _target.sharedMaterials;
            var names = new string[mats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                names[i] = $"{i}: {(mats[i] != null ? mats[i].name : L("(なし)", "(None)"))}";
            }
            int newIndex = EditorGUILayout.Popup(
                new GUIContent(L("マテリアル(サブメッシュ)", "Material (Submesh)"), L("このマテリアルが使う部分だけで作ります。", "Only the part that uses this material is baked.")),
                Mathf.Clamp(_materialIndex, 0, Mathf.Max(0, mats.Length - 1)),
                names);
            if (newIndex != _materialIndex)
            {
                _materialIndex = newIndex;
                _savePath = "";
            }

            _resolution = EditorGUILayout.IntPopup(
                new GUIContent(L("解像度", "Resolution")),
                _resolution,
                System.Array.ConvertAll(Resolutions, r => new GUIContent(r.ToString())),
                Resolutions);
            _maxThicknessCm = EditorGUILayout.Slider(
                new GUIContent(L("薄い部位とみなす厚み (cm)", "Thin Threshold (cm)"), L("表面から反対側の面までの厚みがこれより薄い場所(耳・指先・鼻先)が白くなります。", "Places thinner than this, measured from the surface to the opposite side (ears, fingertips, nose tip), become white.")),
                _maxThicknessCm, 0.5f, 15f);
            _baseSkinValue = EditorGUILayout.Slider(
                new GUIContent(L("厚い部分の最低値", "Thick Area Minimum"), L("頬や胴体など厚い部分にも「影の境目の血色」を残す強さ。逆光の耳透けだけにするなら 0〜0.1。", "How much of the reddish shadow border is kept on thick parts such as cheeks and torso. Use 0 to 0.1 for backlit ears only.")),
                _baseSkinValue, 0f, 0.8f);
            _smoothness = EditorGUILayout.Slider(
                new GUIContent(L("なめらかさ", "Smoothness"), L("頂点どうしで厚みをぼかして、ポリゴンの角を目立たなくします。", "Blurs the thickness between vertices so polygon edges are less visible.")),
                _smoothness, 0f, 1f);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (string.IsNullOrEmpty(_savePath))
                {
                    _savePath = DefaultPath(mats, _materialIndex);
                }
                _savePath = EditorGUILayout.TextField(new GUIContent(L("保存先", "Save Path")), _savePath);
                if (GUILayout.Button(L("選ぶ", "Pick"), GUILayout.Width(44f)))
                {
                    string dir = Path.GetDirectoryName(_savePath);
                    string picked = EditorUtility.SaveFilePanelInProject(
                        L("厚みマップの保存先", "Save Thickness Map"),
                        Path.GetFileNameWithoutExtension(_savePath),
                        "png",
                        L("保存先を選んでください。", "Choose where to save."),
                        dir);
                    if (!string.IsNullOrEmpty(picked))
                    {
                        _savePath = picked;
                    }
                }
            }
            _applyToMaterial = EditorGUILayout.Toggle(
                new GUIContent(L("マテリアルに反映", "Apply to Material"), L("作ったら、このマテリアルの「厚み・SSSマスク」に入れて SSS を ON にします。", "Assigns the result to the Thickness / SSS Mask slot of this material and turns SSS on.")),
                _applyToMaterial);

            EditorGUILayout.Space(6f);
            if (GUILayout.Button(L("作成", "Create"), GUILayout.Height(28f)))
            {
                Bake();
            }
            if (!string.IsNullOrEmpty(_message))
            {
                EditorGUILayout.HelpBox(_message, MessageType.None);
            }
            if (_preview != null)
            {
                Rect rect = GUILayoutUtility.GetAspectRect(1f, GUILayout.MaxWidth(320f));
                EditorGUI.DrawPreviewTexture(rect, _preview, null, ScaleMode.ScaleToFit);
            }
        }

        private static string DefaultPath(Material[] mats, int index)
        {
            Material m = index < mats.Length ? mats[index] : null;
            string matPath = m != null ? AssetDatabase.GetAssetPath(m) : "";
            string dir = string.IsNullOrEmpty(matPath) ? "Assets" : Path.GetDirectoryName(matPath).Replace('\\', '/');
            return $"{dir}/{(m != null ? m.name : "Mesh")}_Thickness.png";
        }

        private Mesh SourceMesh()
        {
            return _target is SkinnedMeshRenderer smr ? smr.sharedMesh : _target.GetComponent<MeshFilter>()?.sharedMesh;
        }

        private void Bake()
        {
            Mesh mesh = SourceMesh();
            if (mesh == null)
            {
                _message = L("メッシュが見つかりません。", "No mesh found.");
                return;
            }
            if (_materialIndex >= mesh.subMeshCount)
            {
                _message = L("このマテリアルに対応するサブメッシュがありません。", "There is no submesh for this material.");
                return;
            }

            float scale = _target.transform.lossyScale.magnitude / Mathf.Sqrt(3f);
            float maxDistInMesh = (_maxThicknessCm * 0.01f) / Mathf.Max(scale, 1e-4f);
            Color[] pixels;
            try { pixels = GalaxyToonThickness.Bake(mesh, _materialIndex, _resolution, maxDistInMesh, _baseSkinValue, _smoothness); }
            catch (System.ArgumentException e) { _message = e.Message; return; }

            var tex = new Texture2D(_resolution, _resolution, TextureFormat.RGBA32, false, true);
            tex.SetPixels(pixels);
            tex.Apply();

            string full = Path.GetFullPath(_savePath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, tex.EncodeToPNG());
            DestroyImmediate(tex);
            AssetDatabase.ImportAsset(_savePath);
            if (AssetImporter.GetAtPath(_savePath) is TextureImporter importer)
            {
                importer.sRGBTexture = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            _preview = AssetDatabase.LoadAssetAtPath<Texture2D>(_savePath);

            Material mat = _materialIndex < _target.sharedMaterials.Length ? _target.sharedMaterials[_materialIndex] : null;
            if (_applyToMaterial && mat != null && mat.HasProperty("_ThicknessMap"))
            {
                Undo.RecordObject(mat, L("厚みマップを反映", "Apply Thickness Map"));
                mat.SetTexture("_ThicknessMap", _preview);
                mat.SetFloat("_UseSss", 1f);
                GalaxyToonGUI.Apply(mat);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssets();
                _message = L($"作りました: {_savePath}\n「{mat.name}」の SSS に反映しました。", $"Created: {_savePath}\nApplied to the SSS of \"{mat.name}\".");
            }
            else
            {
                _message = L($"作りました: {_savePath}", $"Created: {_savePath}");
            }
        }
    }
}
