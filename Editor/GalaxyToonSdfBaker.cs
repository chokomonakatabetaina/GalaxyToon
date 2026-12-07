using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GalaxyToon.Editor
{
    /// <summary>
    /// SDF 影マップ(GalaxyShader/Toon の「SDF 顔影」)をメッシュから自動で作る。
    /// 各テクセルについて「光が正面から横へ回っていくと、何度で影に入るか(0=正面 1=真後ろ)」を、光が右から(R)・左から(G)の2通り書き込む。
    /// 形はメッシュの法線をなめらかにしたもの(顔・髪は頭の楕円体へも寄せる)から作るので、鼻や髪の束の細かい影が出ない、すっきりした影の形になる。
    /// </summary>
    public sealed class GalaxyToonSdfBaker : EditorWindow
    {
        public enum Kind { Face, Body, Hair }
        public enum Axis { Auto, PlusZ, MinusZ, PlusX, MinusX }

        private Renderer target;
        private int materialIndex;
        private Kind kind = Kind.Face;
        private int resolution = 1024;
        private Axis forwardAxis = Axis.Auto;
        private float smoothness = 0.6f;      // 法線をなめらかにする強さ
        private float shapeBlend = 0.7f;      // 頭の楕円体へ寄せる強さ(顔・髪)
        private float cheekHighlight = 0.45f; // 顔: 斜めから光が当たったとき、影側の頬に三角形の光(レンブラント光)を残す強さ
        private string savePath = "";
        private bool applyToMaterial = true;
        private Texture2D preview;
        private string message;

        private static readonly string[] KindNames = { "顔", "体", "髪" };
        private static readonly string[] AxisNames = { "自動 (キャラのルートの正面)", "メッシュの +Z", "メッシュの -Z", "メッシュの +X", "メッシュの -X" };
        private static readonly int[] Resolutions = { 256, 512, 1024, 2048 };

        [MenuItem("Tools/GalaxyToon/SDF 影マップを作る", false, 40)]
        public static void Open() => GetWindow<GalaxyToonSdfBaker>("SDF 影マップ");

        private void OnSelectionChange()
        {
            if (Selection.activeGameObject != null && Selection.activeGameObject.TryGetComponent(out Renderer r) && r != target) { target = r; materialIndex = 0; savePath = ""; Repaint(); }
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("顔・体・髪のメッシュから SDF 影マップ(R=光が右から G=光が左から)を作ります。\nヒエラルキーで Renderer を選ぶか、下に入れてください。", MessageType.Info);
            target = (Renderer)EditorGUILayout.ObjectField(new GUIContent("対象の Renderer", "SkinnedMeshRenderer か MeshRenderer。スキンメッシュは基本の姿勢(バインドポーズ)で作ります。"), target, typeof(Renderer), true);
            if (target == null) return;

            Material[] mats = target.sharedMaterials;
            var names = new string[mats.Length];
            for (int i = 0; i < mats.Length; i++) names[i] = $"{i}: {(mats[i] != null ? mats[i].name : "(なし)")}";
            int newIndex = EditorGUILayout.Popup(new GUIContent("マテリアル(サブメッシュ)", "このマテリアルが使う部分だけで作ります。"), Mathf.Clamp(materialIndex, 0, Mathf.Max(0, mats.Length - 1)), names);
            if (newIndex != materialIndex) { materialIndex = newIndex; savePath = ""; }

            EditorGUI.BeginChangeCheck();
            kind = (Kind)EditorGUILayout.Popup(new GUIContent("種類", "顔: 頭の楕円体へ強く寄せ、鼻・口の影を消す。\n体: なめらかにした体の形のまま。\n髪: 頭の球へ寄せ、髪の束ごとの細かい影を消す。"), (int)kind, KindNames);
            if (EditorGUI.EndChangeCheck()) { smoothness = kind == Kind.Body ? 0.8f : 0.6f; shapeBlend = kind == Kind.Face ? 0.7f : kind == Kind.Hair ? 0.5f : 0f; }
            if (kind == Kind.Body)
                EditorGUILayout.HelpBox("SDF は焼いたときの姿勢(T ポーズ)が前提です。腕・脚のように曲がる部位に使うと、影が肌に張り付いて関節でガタガタになります。胴体だけの固いメッシュ以外には使わないでください。", MessageType.Warning);
            resolution = EditorGUILayout.IntPopup(new GUIContent("解像度"), resolution, System.Array.ConvertAll(Resolutions, r => new GUIContent(r.ToString())), Resolutions);
            forwardAxis = (Axis)EditorGUILayout.Popup(new GUIContent("キャラの正面", "顔が向いている向き。自動: キャラのいちばん上の親の正面(+Z)を使う。FBX の軸の違い(作ったソフトの Z 上など)も自動で合わせる。"), (int)forwardAxis, AxisNames);
            smoothness = EditorGUILayout.Slider(new GUIContent("なめらかさ", "法線をなめらかにする強さ。上げるほど影の形が大きく単純になる。"), smoothness, 0f, 1f);
            using (new EditorGUI.DisabledScope(kind == Kind.Body))
                shapeBlend = EditorGUILayout.Slider(new GUIContent("頭の形へ寄せる", "顔・髪で、頭を楕円体とみなした形へ寄せる強さ。1 で完全に楕円体の影。"), shapeBlend, 0f, 1f);
            using (new EditorGUI.DisabledScope(kind != Kind.Face))
                cheekHighlight = EditorGUILayout.Slider(new GUIContent("頬の三角ハイライト", "斜めから光が当たったとき、影側の頬の高い位置にアニメ特有の三角形の光(レンブラント光)を残す強さ。"), cheekHighlight, 0f, 1f);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (string.IsNullOrEmpty(savePath)) savePath = DefaultPath(mats, materialIndex);
                savePath = EditorGUILayout.TextField(new GUIContent("保存先", "Assets からのパス(.png)。"), savePath);
                if (GUILayout.Button("選ぶ", GUILayout.Width(44f)))
                {
                    string dir = Path.GetDirectoryName(savePath);
                    string picked = EditorUtility.SaveFilePanelInProject("SDF 影マップの保存先", Path.GetFileNameWithoutExtension(savePath), "png", "保存先を選んでください。", dir);
                    if (!string.IsNullOrEmpty(picked)) savePath = picked;
                }
            }
            applyToMaterial = EditorGUILayout.Toggle(new GUIContent("マテリアルに反映", "作ったら、このマテリアルの「SDF 顔影」に入れて ON にする(GalaxyShader/Toon のとき)。"), applyToMaterial);

            EditorGUILayout.Space(6f);
            if (GUILayout.Button("作成", GUILayout.Height(28f))) Bake();
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.None);
            if (preview != null)
            {
                Rect rect = GUILayoutUtility.GetAspectRect(1f, GUILayout.MaxWidth(320f));
                EditorGUI.DrawPreviewTexture(rect, preview, null, ScaleMode.ScaleToFit);
            }
        }

        private static string DefaultPath(Material[] mats, int index)
        {
            Material m = index < mats.Length ? mats[index] : null;
            string matPath = m != null ? AssetDatabase.GetAssetPath(m) : "";
            string dir = string.IsNullOrEmpty(matPath) ? "Assets" : Path.GetDirectoryName(matPath).Replace('\\', '/');
            return $"{dir}/{(m != null ? m.name : "Mesh")}_SDF.png";
        }

        private Mesh SourceMesh() => target is SkinnedMeshRenderer smr ? smr.sharedMesh : target.GetComponent<MeshFilter>()?.sharedMesh;

        private void Bake()
        {
            Mesh mesh = SourceMesh();
            if (mesh == null) { message = "メッシュが見つかりません。"; return; }
            if (materialIndex >= mesh.subMeshCount) { message = "このマテリアルに対応するサブメッシュがありません。"; return; }

            Vector3 forward, right;
            switch (forwardAxis)
            {
                case Axis.Auto:
                    // メッシュの空間 = Renderer の空間。キャラのルートの正面・右を、その空間へ写す
                    forward = target.transform.InverseTransformDirection(target.transform.root.forward).normalized;
                    right = target.transform.InverseTransformDirection(target.transform.root.right).normalized;
                    break;
                case Axis.MinusZ: forward = Vector3.back; right = Vector3.left; break;
                case Axis.PlusX: forward = Vector3.right; right = Vector3.back; break;
                case Axis.MinusX: forward = Vector3.left; right = Vector3.forward; break;
                default: forward = Vector3.forward; right = Vector3.right; break;
            }

            Color[] pixels;
            try { pixels = GalaxyToonSdf.Bake(mesh, materialIndex, resolution, forward, right, smoothness, kind == Kind.Body ? 0f : shapeBlend, kind == Kind.Hair, kind == Kind.Face ? cheekHighlight : 0f); }
            catch (System.ArgumentException e) { message = e.Message; return; }
            var tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false, true);
            tex.SetPixels(pixels);
            tex.Apply();

            string full = Path.GetFullPath(savePath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, tex.EncodeToPNG());
            DestroyImmediate(tex);
            AssetDatabase.ImportAsset(savePath);
            if (AssetImporter.GetAtPath(savePath) is TextureImporter importer)
            {
                // しきい値のデータなので、色空間の変換・圧縮・ミップをかけない
                importer.sRGBTexture = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            preview = AssetDatabase.LoadAssetAtPath<Texture2D>(savePath);

            Material mat = materialIndex < target.sharedMaterials.Length ? target.sharedMaterials[materialIndex] : null;
            if (applyToMaterial && mat != null && mat.HasProperty("_FaceSdfTex"))
            {
                Undo.RecordObject(mat, "SDF 影マップを反映");
                mat.SetTexture("_FaceSdfTex", preview);
                mat.SetFloat("_UseFaceSdf", 1f);
                mat.EnableKeyword("_FACE_SDF");
                mat.SetFloat("_SdfFollowHead", kind == Kind.Body ? 0f : 1f); // 顔・髪は首の向きに、体は体の向きについてくる
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssets();
                message = $"作りました: {savePath}\n「{mat.name}」に反映しました。";
            }
            else message = $"作りました: {savePath}" + (applyToMaterial && mat != null ? "\n(GalaxyShader/Toon ではないので、マテリアルには入れていません)" : "");
        }
    }
}
