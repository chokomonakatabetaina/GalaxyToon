using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static GalaxyToon.Editor.GalaxyToonText;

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

        private static string[] KindNames => new[] { L("顔", "Face"), L("体", "Body"), L("髪", "Hair") };
        private static string[] AxisNames => new[] { L("自動 (キャラのルートの正面)", "Auto (front of the character root)"), L("メッシュの +Z", "Mesh +Z"), L("メッシュの -Z", "Mesh -Z"), L("メッシュの +X", "Mesh +X"), L("メッシュの -X", "Mesh -X") };
        private static readonly int[] Resolutions = { 256, 512, 1024, 2048 };

        [MenuItem("Tools/GalaxyToon/SDF 影マップを作る", false, 40)]
        public static void Open() => GetWindow<GalaxyToonSdfBaker>(L("SDF 影マップ", "SDF Shadow Map"));

        private void OnSelectionChange()
        {
            if (Selection.activeGameObject != null && Selection.activeGameObject.TryGetComponent(out Renderer r) && r != target) { target = r; materialIndex = 0; savePath = ""; Repaint(); }
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(L("顔・体・髪のメッシュから SDF 影マップ(R=光が右から G=光が左から)を作ります。\nヒエラルキーで Renderer を選ぶか、下に入れてください。", "Creates an SDF shadow map (R = light from the right, G = light from the left) from a face, body, or hair mesh.\nSelect a Renderer in the Hierarchy or set it below."), MessageType.Info);
            EditorGUI.BeginChangeCheck();
            target = (Renderer)EditorGUILayout.ObjectField(new GUIContent(L("対象の Renderer", "Target Renderer"), L("SkinnedMeshRenderer か MeshRenderer。スキンメッシュは基本の姿勢(バインドポーズ)で作ります。", "A SkinnedMeshRenderer or MeshRenderer. Skinned meshes are baked in the bind pose.")), target, typeof(Renderer), true);
            if (EditorGUI.EndChangeCheck()) { materialIndex = 0; savePath = ""; }
            if (target == null) return;

            Material[] mats = target.sharedMaterials;
            var names = new string[mats.Length];
            for (int i = 0; i < mats.Length; i++) names[i] = $"{i}: {(mats[i] != null ? mats[i].name : L("(なし)", "(None)"))}";
            int newIndex = EditorGUILayout.Popup(new GUIContent(L("マテリアル(サブメッシュ)", "Material (Submesh)"), L("このマテリアルが使う部分だけで作ります。", "Only the part that uses this material is baked.")), Mathf.Clamp(materialIndex, 0, Mathf.Max(0, mats.Length - 1)), names);
            if (newIndex != materialIndex) { materialIndex = newIndex; savePath = ""; }

            EditorGUI.BeginChangeCheck();
            kind = (Kind)EditorGUILayout.Popup(new GUIContent(L("種類", "Kind"), L("顔: 頭の楕円体へ強く寄せ、鼻・口の影を消す。\n体: なめらかにした体の形のまま。\n髪: 頭の球へ寄せ、髪の束ごとの細かい影を消す。", "Face: pulled strongly toward a head ellipsoid; removes nose and mouth shadows.\nBody: keeps the smoothed body shape.\nHair: pulled toward a head sphere; removes fine shadows of each strand.")), (int)kind, KindNames);
            if (EditorGUI.EndChangeCheck()) { smoothness = kind == Kind.Body ? 0.8f : 0.6f; shapeBlend = kind == Kind.Face ? 0.7f : kind == Kind.Hair ? 0.5f : 0f; }
            if (kind == Kind.Body)
                EditorGUILayout.HelpBox(L("SDF は焼いたときの姿勢(T ポーズ)が前提です。腕・脚のように曲がる部位に使うと、影が肌に張り付いて関節でガタガタになります。胴体だけの固いメッシュ以外には使わないでください。", "An SDF assumes the pose it was baked in (T-pose). On parts that bend, such as arms and legs, the shadow sticks to the skin and breaks up at the joints. Use it only for rigid meshes such as a torso."), MessageType.Warning);
            resolution = EditorGUILayout.IntPopup(new GUIContent(L("解像度", "Resolution")), resolution, System.Array.ConvertAll(Resolutions, r => new GUIContent(r.ToString())), Resolutions);
            forwardAxis = (Axis)EditorGUILayout.Popup(new GUIContent(L("キャラの正面", "Character Front"), L("顔が向いている向き。自動: キャラのいちばん上の親の正面(+Z)を使う。FBX の軸の違い(作ったソフトの Z 上など)も自動で合わせる。", "The direction the face points. Auto: uses the forward (+Z) of the topmost parent of the character. Axis differences in the FBX (such as Z-up authoring tools) are also handled automatically.")), (int)forwardAxis, AxisNames);
            smoothness = EditorGUILayout.Slider(new GUIContent(L("なめらかさ", "Smoothness"), L("法線をなめらかにする強さ。上げるほど影の形が大きく単純になる。", "How much the normals are smoothed. Higher values make the shadow shape larger and simpler.")), smoothness, 0f, 1f);
            using (new EditorGUI.DisabledScope(kind == Kind.Body))
                shapeBlend = EditorGUILayout.Slider(new GUIContent(L("頭の形へ寄せる", "Pull to Head Shape"), L("顔・髪で、頭を楕円体とみなした形へ寄せる強さ。1 で完全に楕円体の影。", "For face and hair: how strongly the shape is pulled toward a head ellipsoid. At 1 the shadow is that of a pure ellipsoid.")), shapeBlend, 0f, 1f);
            using (new EditorGUI.DisabledScope(kind != Kind.Face))
                cheekHighlight = EditorGUILayout.Slider(new GUIContent(L("頬の三角ハイライト", "Cheek Triangle Light"), L("斜めから光が当たったとき、影側の頬の高い位置にアニメ特有の三角形の光(レンブラント光)を残す強さ。", "How strongly the anime-style triangle of light (Rembrandt light) is kept high on the shadowed cheek when lit from an angle.")), cheekHighlight, 0f, 1f);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (string.IsNullOrEmpty(savePath)) savePath = DefaultPath(mats, materialIndex);
                savePath = EditorGUILayout.TextField(new GUIContent(L("保存先", "Save Path"), L("Assets からのパス(.png)。", "Path from Assets (.png).")), savePath);
                if (GUILayout.Button(L("選ぶ", "Pick"), GUILayout.Width(44f)))
                {
                    string dir = Path.GetDirectoryName(savePath);
                    string picked = EditorUtility.SaveFilePanelInProject(L("SDF 影マップの保存先", "Save SDF Shadow Map"), Path.GetFileNameWithoutExtension(savePath), "png", L("保存先を選んでください。", "Choose where to save."), dir);
                    if (!string.IsNullOrEmpty(picked)) savePath = picked;
                }
            }
            applyToMaterial = EditorGUILayout.Toggle(new GUIContent(L("マテリアルに反映", "Apply to Material"), L("作ったら、このマテリアルの「SDF 顔影」に入れて ON にする(GalaxyShader/Toon のとき)。", "Assigns the result to the SDF Face Shadow slot of this material and turns it on (GalaxyShader/Toon only).")), applyToMaterial);

            EditorGUILayout.Space(6f);
            if (GUILayout.Button(L("作成", "Create"), GUILayout.Height(28f))) Bake();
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
            if (mesh == null) { message = L("メッシュが見つかりません。", "No mesh found."); return; }
            if (materialIndex >= mesh.subMeshCount) { message = L("このマテリアルに対応するサブメッシュがありません。", "There is no submesh for this material."); return; }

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
                Undo.RecordObject(mat, L("SDF 影マップを反映", "Apply SDF Shadow Map"));
                mat.SetTexture("_FaceSdfTex", preview);
                mat.SetFloat("_UseFaceSdf", 1f);
                mat.EnableKeyword("_FACE_SDF");
                mat.SetFloat("_SdfFollowHead", kind == Kind.Body ? 0f : 1f); // 顔・髪は首の向きに、体は体の向きについてくる
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssets();
                message = L($"作りました: {savePath}\n「{mat.name}」に反映しました。", $"Created: {savePath}\nApplied to \"{mat.name}\".");
            }
            else message = L($"作りました: {savePath}", $"Created: {savePath}") + (applyToMaterial && mat != null ? L("\n(GalaxyShader/Toon ではないので、マテリアルには入れていません)", "\n(Not GalaxyShader/Toon, so it was not assigned to the material)") : "");
        }
    }
}
