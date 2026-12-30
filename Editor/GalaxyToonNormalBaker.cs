using System.IO;
using UnityEditor;
using UnityEngine;
using static GalaxyToon.Editor.GalaxyToonText;

namespace GalaxyToon.Editor
{
    /// <summary>
    /// テクスチャ(ふつうはメインテクスチャ)の明るさを高さとみなして、ノーマルマップ(立体感)を自動で作る。
    /// 「細かい模様だけ」を ON にすると、大きな色の変化(影や塗り分け)を除き、布目・毛束・しわなどの細かい凹凸だけを拾う。
    /// 読み込み設定が Read/Write OFF や圧縮済みのテクスチャでも、GPU で一度描き写してから読むので使える。
    /// </summary>
    public sealed class GalaxyToonNormalBaker : EditorWindow
    {
        private Renderer target;
        private int materialIndex;
        private Texture2D source;
        private float strength = 1f;
        private int blur = 1;
        private bool detailOnly = true;
        private int detailRadius = 8;
        private bool invert;
        private int maxTextureSize = 2048;
        private string savePath = "";
        private bool applyToMaterial = true;
        private float bumpScale = 0.6f;
        private Texture2D preview;
        private string message;

        private static readonly int[] Sizes = { 256, 512, 1024, 2048, 4096 };

        [MenuItem("Tools/GalaxyToon/ノーマルマップを作る (テクスチャから)", false, 41)]
        public static void Open() => GetWindow<GalaxyToonNormalBaker>(L("ノーマルマップ", "Normal Map"));

        private void OnSelectionChange()
        {
            if (Selection.activeGameObject != null && Selection.activeGameObject.TryGetComponent(out Renderer r) && r != target) { target = r; materialIndex = 0; source = null; savePath = ""; Repaint(); }
        }

        private Material CurrentMaterial()
        {
            if (target == null) return null;
            Material[] mats = target.sharedMaterials;
            return materialIndex < mats.Length ? mats[materialIndex] : null;
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(L("テクスチャの明るさから立体感(ノーマルマップ)を作ります。Renderer を選ぶとメインテクスチャが自動で入ります。", "Creates a normal map from the brightness of a texture. Select a Renderer to fill in its main texture automatically."), MessageType.Info);
            EditorGUI.BeginChangeCheck();
            target = (Renderer)EditorGUILayout.ObjectField(new GUIContent(L("対象の Renderer (任意)", "Target Renderer (optional)")), target, typeof(Renderer), true);
            if (EditorGUI.EndChangeCheck()) { materialIndex = 0; source = null; savePath = ""; }
            if (target != null)
            {
                Material[] mats = target.sharedMaterials;
                var names = new string[mats.Length];
                for (int i = 0; i < mats.Length; i++) names[i] = $"{i}: {(mats[i] != null ? mats[i].name : L("(なし)", "(None)"))}";
                int newIndex = EditorGUILayout.Popup(new GUIContent(L("マテリアル", "Material")), Mathf.Clamp(materialIndex, 0, Mathf.Max(0, mats.Length - 1)), names);
                if (newIndex != materialIndex) { materialIndex = newIndex; source = null; savePath = ""; }
                Material m = CurrentMaterial();
                if (source == null && m != null && m.HasProperty("_BaseMap")) source = m.GetTexture("_BaseMap") as Texture2D;
            }
            source = (Texture2D)EditorGUILayout.ObjectField(new GUIContent(L("元のテクスチャ", "Source Texture"), L("明るい所を高く、暗い所を低いとみなします。", "Bright areas are treated as high, dark areas as low.")), source, typeof(Texture2D), false);
            strength = EditorGUILayout.Slider(new GUIContent(L("強さ", "Strength"), L("凹凸の深さ。", "Depth of the bumps.")), strength, 0.1f, 5f);
            blur = EditorGUILayout.IntSlider(new GUIContent(L("なめらかさ (px)", "Smoothness (px)"), L("先にぼかしてノイズを消す。", "Blurs first to remove noise.")), blur, 0, 8);
            detailOnly = EditorGUILayout.Toggle(new GUIContent(L("細かい模様だけ", "Fine Detail Only"), L("大きな明暗(影・塗り分け)を除いて、布目や毛束などの細かい凹凸だけを拾う。キャラにはふつう ON。", "Ignores large light and dark areas (painted shadows, color blocks) and keeps only fine bumps such as weave and hair strands. Usually ON for characters.")), detailOnly);
            using (new EditorGUI.DisabledScope(!detailOnly))
                detailRadius = EditorGUILayout.IntSlider(new GUIContent(L("大きな明暗とみなす大きさ (px)", "Large Area Size (px)")), detailRadius, 2, 64);
            invert = EditorGUILayout.Toggle(new GUIContent(L("反転 (暗い所を高く)", "Invert (dark = high)")), invert);
            maxTextureSize = EditorGUILayout.IntPopup(new GUIContent(L("最大サイズ", "Max Size")), maxTextureSize, System.Array.ConvertAll(Sizes, s => new GUIContent(s.ToString())), Sizes);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (string.IsNullOrEmpty(savePath)) savePath = DefaultPath();
                savePath = EditorGUILayout.TextField(new GUIContent(L("保存先", "Save Path")), savePath);
                if (GUILayout.Button(L("選ぶ", "Pick"), GUILayout.Width(44f)))
                {
                    string picked = EditorUtility.SaveFilePanelInProject(L("ノーマルマップの保存先", "Save Normal Map"), Path.GetFileNameWithoutExtension(savePath), "png", L("保存先を選んでください。", "Choose where to save."), Path.GetDirectoryName(savePath));
                    if (!string.IsNullOrEmpty(picked)) savePath = picked;
                }
            }
            applyToMaterial = EditorGUILayout.Toggle(new GUIContent(L("マテリアルに反映", "Apply to Material"), L("作ったら「立体感 (ノーマルマップ)」に入れる(GalaxyShader/Toon のとき)。", "Assigns the result to the Normal Map slot (GalaxyShader/Toon only).")), applyToMaterial);
            using (new EditorGUI.DisabledScope(!applyToMaterial))
                bumpScale = EditorGUILayout.Slider(new GUIContent(L("反映時の立体感の強さ", "Normal Strength")), bumpScale, 0f, 2f);

            EditorGUILayout.Space(6f);
            using (new EditorGUI.DisabledScope(source == null))
                if (GUILayout.Button(L("作成", "Create"), GUILayout.Height(28f))) Bake();
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.None);
            if (preview != null)
            {
                Rect rect = GUILayoutUtility.GetAspectRect((float)preview.width / preview.height, GUILayout.MaxWidth(320f));
                EditorGUI.DrawPreviewTexture(rect, preview);
            }
        }

        private string DefaultPath()
        {
            Material m = CurrentMaterial();
            string basePath = m != null ? AssetDatabase.GetAssetPath(m) : source != null ? AssetDatabase.GetAssetPath(source) : "Assets/x";
            string dir = Path.GetDirectoryName(basePath).Replace('\\', '/');
            string name = m != null ? m.name : source != null ? source.name : "Texture";
            return $"{dir}/{name}_Normal.png";
        }

        private void Bake()
        {
            // この画面で作った物の作り直しは聞かない
            if (File.Exists(savePath) && (preview == null || AssetDatabase.LoadAssetAtPath<Texture2D>(savePath) != preview) && !EditorUtility.DisplayDialog(L("ノーマルマップ", "Normal Map"), L($"{savePath} はすでにあります。上書きしますか？", $"{savePath} already exists. Overwrite?"), L("上書き", "Overwrite"), L("やめる", "Cancel"))) return;
            string path = GalaxyToonNormal.Bake(source, savePath, strength, blur, detailOnly ? detailRadius : 0, invert, maxTextureSize);
            preview = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Material m = CurrentMaterial();
            if (applyToMaterial && m != null && m.HasProperty("_BumpMap"))
            {
                Undo.RecordObject(m, L("ノーマルマップを反映", "Apply Normal Map"));
                m.SetTexture("_BumpMap", preview);
                m.SetFloat("_BumpScale", bumpScale);
                GalaxyToonGUI.Apply(m);
                EditorUtility.SetDirty(m);
                AssetDatabase.SaveAssets();
                message = L($"作りました: {path}\n「{m.name}」に反映しました。", $"Created: {path}\nApplied to \"{m.name}\".");
            }
            else message = L($"作りました: {path}", $"Created: {path}");
        }
    }

    /// <summary>ノーマルマップの計算(エディタ外からも呼べるように分けてある)。</summary>
    public static class GalaxyToonNormal
    {
        /// <summary>テクスチャからノーマルマップを作って PNG に保存し、ノーマルマップとして読み込む。戻り値は保存先。</summary>
        public static string Bake(Texture2D source, string savePath, float strength, int blur, int detailRadius, bool invert, int maxTextureSize)
        {
            float shrink = Mathf.Min(1f, maxTextureSize / (float)Mathf.Max(source.width, source.height)); // 縦横を同じ比率で縮める(長方形のテクスチャがゆがまない)
            int w = Mathf.Max(1, Mathf.RoundToInt(source.width * shrink)), h = Mathf.Max(1, Mathf.RoundToInt(source.height * shrink));
            Color[] src = ReadPixels(source, w, h);

            // 高さ = 明るさ(0〜1)
            var height = new float[w * h];
            for (int i = 0; i < src.Length; i++) height[i] = src[i].r * 0.299f + src[i].g * 0.587f + src[i].b * 0.114f;
            if (blur > 0) height = BoxBlur(height, w, h, blur);
            if (detailRadius > 0)
            {
                // 細かい模様だけ: 大きくぼかしたものとの差を取る(影・塗り分けの大きな明暗を除く)
                float[] low = BoxBlur(height, w, h, detailRadius);
                for (int i = 0; i < height.Length; i++) height[i] = 0.5f + (height[i] - low[i]) * 2f;
            }
            if (invert) for (int i = 0; i < height.Length; i++) height[i] = 1f - height[i];

            // Sobel で傾きを取り、法線にする(繰り返しテクスチャとして端をつなぐ)
            var pixels = new Color[w * h];
            float H(int x, int y) => height[((y + h) % h) * w + (x + w) % w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (H(x + 1, y - 1) + 2f * H(x + 1, y) + H(x + 1, y + 1)) - (H(x - 1, y - 1) + 2f * H(x - 1, y) + H(x - 1, y + 1));
                    float dy = (H(x - 1, y + 1) + 2f * H(x, y + 1) + H(x + 1, y + 1)) - (H(x - 1, y - 1) + 2f * H(x, y - 1) + H(x + 1, y - 1));
                    Vector3 n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                    pixels[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            tex.SetPixels(pixels);
            tex.Apply();
            string full = Path.GetFullPath(savePath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(savePath);
            if (AssetImporter.GetAtPath(savePath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                importer.wrapMode = source.wrapMode;
                importer.SaveAndReimport();
            }
            return savePath;
        }

        /// <summary>Read/Write OFF や圧縮済みでも読めるよう、GPU で描き写してから読む。</summary>
        private static Color[] ReadPixels(Texture2D source, int w, int h)
        {
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Color[] pixels = copy.GetPixels();
            Object.DestroyImmediate(copy);
            return pixels;
        }

        /// <summary>繰り返しテクスチャとして端をつなぐ添字(ぼかしの半径がテクスチャより大きくても範囲外を読まない)。</summary>
        private static int Wrap(int i, int n) => ((i % n) + n) % n;

        private static float[] BoxBlur(float[] src, int w, int h, int radius)
        {
            var tmp = new float[src.Length];
            var dst = new float[src.Length];
            float inv = 1f / (radius * 2 + 1);
            for (int y = 0; y < h; y++)
            {
                float sum = 0f;
                for (int k = -radius; k <= radius; k++) sum += src[y * w + Wrap(k, w)];
                for (int x = 0; x < w; x++)
                {
                    tmp[y * w + x] = sum * inv;
                    sum += src[y * w + Wrap(x + radius + 1, w)] - src[y * w + Wrap(x - radius, w)];
                }
            }
            for (int x = 0; x < w; x++)
            {
                float sum = 0f;
                for (int k = -radius; k <= radius; k++) sum += tmp[Wrap(k, h) * w + x];
                for (int y = 0; y < h; y++)
                {
                    dst[y * w + x] = sum * inv;
                    sum += tmp[Wrap(y + radius + 1, h) * w + x] - tmp[Wrap(y - radius, h) * w + x];
                }
            }
            return dst;
        }
    }
}
