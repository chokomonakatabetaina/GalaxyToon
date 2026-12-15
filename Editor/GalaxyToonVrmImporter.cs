using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Object = UnityEngine.Object;

namespace GalaxyToon.Editor
{
    /// <summary>
    /// GalaxyToon の設定を入れた VRM を取り込むと、横の「名前_GalaxyToon」フォルダーに GalaxyToon のマテリアルと Prefab を作る。
    /// 設定は <see cref="Capture"/> で作り、VRM の extras(<see cref="GalaxyToonVrmData.ExtrasKey"/>)に入れておく。
    /// </summary>
    public sealed class GalaxyToonVrmImporter : AssetPostprocessor
    {
        private const string EnabledKey = "GalaxyToon.VrmImporter.Enabled";
        private const string MenuToggle = "Tools/GalaxyToon/VRM の取り込みで GalaxyToon の Prefab を作る";

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(EnabledKey, true);
            set => EditorPrefs.SetBool(EnabledKey, value);
        }

        [MenuItem(MenuToggle, false, 300)]
        private static void Toggle() => Enabled = !Enabled;

        [MenuItem(MenuToggle, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuToggle, Enabled);
            return true;
        }

        [MenuItem("Assets/GalaxyToon/選んだ VRM から GalaxyToon の Prefab を作る", false, 300)]
        private static void BuildSelected()
        {
            foreach (var obj in Selection.objects)
            {
                var path = AssetDatabase.GetAssetPath(obj);
                if (path.EndsWith(".vrm", StringComparison.OrdinalIgnoreCase) && Build(path) == null)
                    Debug.LogWarning("GalaxyToon の設定が入っていない VRM です：" + path);
            }
        }

        private static readonly HashSet<string> Pending = new HashSet<string>();

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!Enabled) return;
            foreach (var importedPath in imported.Distinct())
            {
                // JSON をあとから横に置いたときも作る
                var path = importedPath.EndsWith(SidecarExtension, StringComparison.OrdinalIgnoreCase) ? importedPath.Substring(0, importedPath.Length - SidecarExtension.Length) + ".vrm" : importedPath;
                if (!path.EndsWith(".vrm", StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) continue;
                if (!Pending.Add(path)) continue;
                var captured = path;
                EditorApplication.CallbackFunction once = null;
                once = () =>
                {
                    EditorApplication.update -= once;
                    Pending.Remove(captured);
                    if (ReadData(captured) != null) Build(captured);
                };
                EditorApplication.update += once;
            }
        }

        /// <summary>VRM の横に置く質感の JSON の拡張子(「名前.galaxytoon.json」)。</summary>
        public const string SidecarExtension = ".galaxytoon.json";

        public static string SidecarPath(string vrmPath) => Path.ChangeExtension(vrmPath, null) + SidecarExtension;

        [MenuItem("Assets/GalaxyToon/選んだ VRM に質感の JSON を当てる…", false, 301)]
        private static void ApplyJsonSelected()
        {
            var vrmPath = Selection.objects.Select(AssetDatabase.GetAssetPath).FirstOrDefault(p => p.EndsWith(".vrm", StringComparison.OrdinalIgnoreCase));
            if (vrmPath == null)
            {
                Debug.LogWarning("VRM を選んでください");
                return;
            }

            var file = EditorUtility.OpenFilePanel("質感の JSON", Path.GetDirectoryName(vrmPath), "json");
            if (string.IsNullOrEmpty(file)) return;
            var data = JsonUtility.FromJson<GalaxyToonVrmData>(File.ReadAllText(file));
            if (data == null || Build(vrmPath, data) == null) Debug.LogWarning("質感の JSON を当てられませんでした：" + file);
        }

        /// <summary>VRM の質感の設定：横の「名前.galaxytoon.json」、無ければ VRM の extras。無ければ null。</summary>
        public static GalaxyToonVrmData ReadData(string vrmPath)
        {
            try
            {
                var sidecar = SidecarPath(vrmPath);
                if (File.Exists(sidecar)) return JsonUtility.FromJson<GalaxyToonVrmData>(File.ReadAllText(sidecar));
                var json = GalaxyToonVrmData.ReadJsonFromGlb(File.ReadAllBytes(vrmPath));
                return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<GalaxyToonVrmData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"GalaxyToon の設定を読めませんでした：{vrmPath}（{e.Message}）");
                return null;
            }
        }

        /// <summary>VRM の設定から GalaxyToon の Prefab を作る。作った Prefab のパス(設定が無ければ null)。</summary>
        public static string Build(string vrmPath, GalaxyToonVrmData data = null)
        {
            data ??= ReadData(vrmPath);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(vrmPath);
            if (data == null || source == null) return null;

            var name = Path.GetFileNameWithoutExtension(vrmPath);
            var folder = $"{Path.GetDirectoryName(vrmPath)?.Replace('\\', '/')}/{name}_GalaxyToon";
            EnsureFolder(folder);
            EnsureFolder(folder + "/Textures");
            EnsureFolder(folder + "/Materials");

            var vrmTextures = AssetDatabase.LoadAllAssetsAtPath(vrmPath).OfType<Texture>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var textures = data.images.Select((image, i) => LoadImage(image, i, folder + "/Textures", vrmTextures)).ToList();
            var materials = data.materials.Select(m => SaveMaterial(m, textures, $"{folder}/Materials/{Safe(m.name)}.mat")).ToList();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = name + "_GalaxyToon";
                EnsureFolder(folder + "/Meshes");
                ApplyMeshes(instance, data, folder + "/Meshes");
                var renderers = instance.GetComponentsInChildren<Renderer>(true).ToDictionary(r => GalaxyToonVrmData.PathOf(instance.transform, r.transform), r => r);
                foreach (var group in data.slots.GroupBy(s => s.renderer))
                {
                    if (!renderers.TryGetValue(group.Key, out var renderer)) continue;
                    var list = renderer.sharedMaterials;
                    foreach (var slot in group)
                        if (slot.slot < list.Length && slot.material >= 0 && slot.material < materials.Count && materials[slot.material] != null) list[slot.slot] = materials[slot.material];
                    renderer.sharedMaterials = list;
                }

                foreach (var c in data.components)
                {
                    var type = Type.GetType(c.type);
                    var target = string.IsNullOrEmpty(c.path) ? instance.transform : instance.transform.Find(c.path);
                    if (type == null || target == null || !typeof(Component).IsAssignableFrom(type)) continue;
                    var component = target.GetComponent(type) ?? target.gameObject.AddComponent(type);
                    if (!string.IsNullOrEmpty(c.json)) JsonUtility.FromJsonOverwrite(c.json, component);
                }

                try
                {
                    GalaxyToonOutlineNormalBaker.Bake(instance, folder + "/OutlineNormals");
                }
                catch (Exception e)
                {
                    Debug.LogWarning("輪郭線の法線を焼けませんでした：" + e.Message);
                }

                var prefabPath = $"{folder}/{instance.name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("GalaxyToon の Prefab を作りました：" + prefabPath);
                return prefabPath;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>
        /// GalaxyToon にした Prefab(元は vrmPath の VRM)から設定を作る。VRM の中にある画像は名前で参照し、それ以外は画像ごと入れる。
        /// メッシュは、VRM に無いレンダラーは丸ごと、VRM のメッシュを置き換えたものは UV3〜UV7 と頂点カラーを入れる。
        /// </summary>
        public static GalaxyToonVrmData Capture(GameObject root, string vrmPath)
        {
            Func<Object, bool> inVrmAsset = o => o != null && AssetDatabase.GetAssetPath(o) == vrmPath;
            Func<Texture, bool> inVrm = t => inVrmAsset(t);
            var data = new GalaxyToonVrmData();
            var vrm = AssetDatabase.LoadAssetAtPath<GameObject>(vrmPath);
            var vrmRenderers = vrm == null ? new Dictionary<string, Renderer>() : vrm.GetComponentsInChildren<Renderer>(true).ToDictionary(r => GalaxyToonVrmData.PathOf(vrm.transform, r.transform), r => r);
            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = renderer.sharedMesh;
                if (mesh == null || inVrmAsset(mesh)) continue;
                var path = GalaxyToonVrmData.PathOf(root.transform, renderer.transform);
                var captured = vrmRenderers.TryGetValue(path, out var original) && original is SkinnedMeshRenderer vs && vs.sharedMesh != null && vs.sharedMesh.vertexCount == mesh.vertexCount
                    ? CaptureChannels(mesh, path)
                    : CaptureWholeMesh(renderer, root.transform, path);
                if (captured != null) data.meshes.Add(captured);
            }

            var materialIndex = new Dictionary<Material, int>();
            var imageIndex = new Dictionary<Texture, int>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var list = renderer.sharedMaterials;
                for (var i = 0; i < list.Length; i++)
                {
                    var m = list[i];
                    if (m == null || m.shader == null || !m.shader.name.StartsWith("GalaxyShader/", StringComparison.Ordinal)) continue;
                    if (!materialIndex.TryGetValue(m, out var index))
                    {
                        index = data.materials.Count;
                        materialIndex[m] = index;
                        data.materials.Add(CaptureMaterial(m, data, imageIndex, inVrm));
                    }

                    data.slots.Add(new GalaxyToonVrmData.SlotData { renderer = GalaxyToonVrmData.PathOf(root.transform, renderer.transform), slot = i, material = index });
                }
            }

            foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null || component.GetType().Namespace != "GalaxyToon") continue;
                data.components.Add(new GalaxyToonVrmData.ComponentData
                {
                    path = GalaxyToonVrmData.PathOf(root.transform, component.transform),
                    type = component.GetType().AssemblyQualifiedName,
                    json = JsonUtility.ToJson(component),
                });
            }

            return data;
        }

        private static GalaxyToonVrmData.MeshData CaptureChannels(Mesh mesh, string path)
        {
            var result = new GalaxyToonVrmData.MeshData { renderer = path, vertexCount = mesh.vertexCount };
            for (var channel = 2; channel <= 6; channel++)
            {
                var dimension = mesh.GetVertexAttributeDimension((UnityEngine.Rendering.VertexAttribute)((int)UnityEngine.Rendering.VertexAttribute.TexCoord0 + channel));
                if (dimension <= 0) continue;
                var list = new List<Vector4>();
                mesh.GetUVs(channel, list);
                result.channels.Add(new GalaxyToonVrmData.ChannelData { channel = channel, dimension = dimension, values = Flatten(list, dimension) });
            }

            if (mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
                result.channels.Add(new GalaxyToonVrmData.ChannelData { channel = GalaxyToonVrmData.ColorChannel, dimension = 4, values = Flatten(mesh.colors.Select(c => (Vector4)c).ToList(), 4) });
            return result.channels.Count > 0 ? result : null;
        }

        private static GalaxyToonVrmData.MeshData CaptureWholeMesh(SkinnedMeshRenderer renderer, Transform root, string path)
        {
            var mesh = renderer.sharedMesh;
            if (!mesh.isReadable) return null;
            var result = CaptureChannels(mesh, path) ?? new GalaxyToonVrmData.MeshData { renderer = path, vertexCount = mesh.vertexCount };
            result.added = true;
            result.vertices = Flatten(mesh.vertices.Select(v => (Vector4)v).ToList(), 3);
            result.normals = Flatten(mesh.normals.Select(v => (Vector4)v).ToList(), 3);
            result.tangents = Flatten(mesh.tangents.ToList(), 4);
            var uv0 = new List<Vector4>();
            mesh.GetUVs(0, uv0);
            if (uv0.Count > 0) result.channels.Add(new GalaxyToonVrmData.ChannelData { channel = 0, dimension = 2, values = Flatten(uv0, 2) });
            for (var s = 0; s < mesh.subMeshCount; s++) result.subMeshes.Add(new GalaxyToonVrmData.SubMeshData { triangles = mesh.GetTriangles(s) });
            var weights = mesh.boneWeights;
            result.boneIndices = weights.SelectMany(w => new[] { w.boneIndex0, w.boneIndex1, w.boneIndex2, w.boneIndex3 }).ToArray();
            result.boneWeights = weights.SelectMany(w => new[] { w.weight0, w.weight1, w.weight2, w.weight3 }).ToArray();
            result.bindposes = mesh.bindposes.SelectMany(m => Enumerable.Range(0, 16).Select(i => m[i])).ToArray();
            result.bones = renderer.bones.Select(b => b != null ? GalaxyToonVrmData.PathOf(root, b) : "").ToArray();
            result.rootBone = renderer.rootBone != null ? GalaxyToonVrmData.PathOf(root, renderer.rootBone) : "";
            var bounds = renderer.localBounds;
            result.bounds = new[] { bounds.center.x, bounds.center.y, bounds.center.z, bounds.size.x, bounds.size.y, bounds.size.z };
            return result;
        }

        private static float[] Flatten(List<Vector4> list, int dimension)
        {
            var values = new float[list.Count * dimension];
            for (var i = 0; i < list.Count; i++)
                for (var d = 0; d < dimension; d++) values[i * dimension + d] = list[i][d];
            return values;
        }

        private static List<Vector4> Unflatten(float[] values, int dimension)
        {
            var list = new List<Vector4>(values.Length / dimension);
            for (var i = 0; i + dimension <= values.Length; i += dimension)
            {
                var v = Vector4.zero;
                for (var d = 0; d < dimension; d++) v[d] = values[i + d];
                list.Add(v);
            }

            return list;
        }

        private static void ApplyMeshes(GameObject instance, GalaxyToonVrmData data, string folder)
        {
            var index = 0;
            foreach (var m in data.meshes)
            {
                SkinnedMeshRenderer renderer;
                Mesh mesh;
                if (m.added)
                {
                    var slash = m.renderer.LastIndexOf('/');
                    var parent = slash < 0 ? instance.transform : instance.transform.Find(m.renderer.Substring(0, slash));
                    if (parent == null) continue;
                    var go = new GameObject(slash < 0 ? m.renderer : m.renderer.Substring(slash + 1));
                    go.transform.SetParent(parent, false);
                    go.layer = parent.gameObject.layer;
                    renderer = go.AddComponent<SkinnedMeshRenderer>();
                    mesh = new Mesh { indexFormat = m.vertexCount > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                    mesh.SetVertices(Unflatten(m.vertices, 3).Select(v => (Vector3)v).ToList());
                    if (m.normals != null && m.normals.Length > 0) mesh.SetNormals(Unflatten(m.normals, 3).Select(v => (Vector3)v).ToList());
                    if (m.tangents != null && m.tangents.Length > 0) mesh.SetTangents(Unflatten(m.tangents, 4));
                    mesh.subMeshCount = m.subMeshes.Count;
                    for (var s = 0; s < m.subMeshes.Count; s++) mesh.SetTriangles(m.subMeshes[s].triangles, s);
                    var weights = new BoneWeight[m.boneIndices.Length / 4];
                    for (var w = 0; w < weights.Length; w++)
                        weights[w] = new BoneWeight
                        {
                            boneIndex0 = m.boneIndices[w * 4], boneIndex1 = m.boneIndices[w * 4 + 1], boneIndex2 = m.boneIndices[w * 4 + 2], boneIndex3 = m.boneIndices[w * 4 + 3],
                            weight0 = m.boneWeights[w * 4], weight1 = m.boneWeights[w * 4 + 1], weight2 = m.boneWeights[w * 4 + 2], weight3 = m.boneWeights[w * 4 + 3],
                        };
                    mesh.boneWeights = weights;
                    var poses = new Matrix4x4[m.bindposes.Length / 16];
                    for (var p = 0; p < poses.Length; p++)
                        for (var e = 0; e < 16; e++) poses[p][e] = m.bindposes[p * 16 + e];
                    mesh.bindposes = poses;
                    renderer.bones = m.bones.Select(b => string.IsNullOrEmpty(b) ? null : instance.transform.Find(b)).ToArray();
                    renderer.rootBone = string.IsNullOrEmpty(m.rootBone) ? null : instance.transform.Find(m.rootBone);
                    if (m.bounds != null && m.bounds.Length == 6) renderer.localBounds = new Bounds(new Vector3(m.bounds[0], m.bounds[1], m.bounds[2]), new Vector3(m.bounds[3], m.bounds[4], m.bounds[5]));
                    renderer.sharedMaterials = new Material[m.subMeshes.Count];
                }
                else
                {
                    var target = instance.transform.Find(m.renderer);
                    renderer = target != null ? target.GetComponent<SkinnedMeshRenderer>() : null;
                    if (renderer == null || renderer.sharedMesh == null || renderer.sharedMesh.vertexCount != m.vertexCount) continue;
                    mesh = Object.Instantiate(renderer.sharedMesh);
                }

                foreach (var c in m.channels)
                {
                    var list = Unflatten(c.values, c.dimension);
                    if (c.channel == GalaxyToonVrmData.ColorChannel) mesh.SetColors(list.Select(v => (Color)v).ToList());
                    else mesh.SetUVs(c.channel, list);
                }

                mesh.name = renderer.name;
                var path = $"{folder}/{index++:000}_{Safe(renderer.name)}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    Object.DestroyImmediate(mesh);
                    mesh = existing;
                }
                else AssetDatabase.CreateAsset(mesh, path);
                renderer.sharedMesh = mesh;
            }
        }

        private static GalaxyToonVrmData.MaterialData CaptureMaterial(Material m, GalaxyToonVrmData data, Dictionary<Texture, int> imageIndex, Func<Texture, bool> inVrm)
        {
            var result = new GalaxyToonVrmData.MaterialData { name = m.name, shader = m.shader.name, renderQueue = m.renderQueue };
            result.keywords.AddRange(m.shaderKeywords);
            var shader = m.shader;
            for (var p = 0; p < shader.GetPropertyCount(); p++)
            {
                var key = shader.GetPropertyName(p);
                switch (shader.GetPropertyType(p))
                {
                    case UnityEngine.Rendering.ShaderPropertyType.Float:
                    case UnityEngine.Rendering.ShaderPropertyType.Range:
                        result.floats.Add(new GalaxyToonVrmData.FloatValue { key = key, value = m.GetFloat(key) });
                        break;
                    case UnityEngine.Rendering.ShaderPropertyType.Int:
                        result.floats.Add(new GalaxyToonVrmData.FloatValue { key = key, value = m.GetInteger(key) });
                        break;
                    case UnityEngine.Rendering.ShaderPropertyType.Color:
                        var c = m.GetColor(key);
                        result.colors.Add(new GalaxyToonVrmData.VectorValue { key = key, x = c.r, y = c.g, z = c.b, w = c.a });
                        break;
                    case UnityEngine.Rendering.ShaderPropertyType.Vector:
                        var v = m.GetVector(key);
                        result.vectors.Add(new GalaxyToonVrmData.VectorValue { key = key, x = v.x, y = v.y, z = v.z, w = v.w });
                        break;
                    case UnityEngine.Rendering.ShaderPropertyType.Texture:
                        var texture = m.GetTexture(key);
                        if (texture == null) break;
                        if (!imageIndex.TryGetValue(texture, out var image))
                        {
                            var captured = CaptureImage(texture, inVrm != null && inVrm(texture));
                            image = captured == null ? -1 : data.images.Count;
                            if (captured != null) data.images.Add(captured);
                            imageIndex[texture] = image;
                        }

                        if (image < 0) break;
                        var scale = m.GetTextureScale(key);
                        var offset = m.GetTextureOffset(key);
                        result.textures.Add(new GalaxyToonVrmData.TextureValue { key = key, image = image, scaleX = scale.x, scaleY = scale.y, offsetX = offset.x, offsetY = offset.y });
                        break;
                }
            }

            return result;
        }

        private static GalaxyToonVrmData.ImageData CaptureImage(Texture texture, bool inVrm)
        {
            var image = new GalaxyToonVrmData.ImageData
            {
                name = texture.name, wrap = (int)texture.wrapMode, filter = (int)texture.filterMode,
                linear = !GraphicsFormatUtility.IsSRGBFormat(texture.graphicsFormat),
            };
            if (inVrm)
            {
                image.sourceTexture = texture.name;
                return image;
            }

            var path = AssetDatabase.GetAssetPath(texture);
            var ext = Path.GetExtension(path).ToLowerInvariant();
            if (!string.IsNullOrEmpty(path) && (ext == ".png" || ext == ".jpg" || ext == ".jpeg") && File.Exists(path))
            {
                image.extension = ext;
                image.data = Convert.ToBase64String(File.ReadAllBytes(path));
                if (AssetImporter.GetAtPath(path) is TextureImporter importer) image.linear = !importer.sRGBTexture;
                return image;
            }

            if (!(texture is Texture2D t2d)) return null;
            var readable = Readable(t2d, image.linear);
            image.extension = ".png";
            image.data = Convert.ToBase64String(readable.EncodeToPNG());
            if (readable != t2d) Object.DestroyImmediate(readable);
            return image;
        }

        private static Texture2D Readable(Texture2D texture, bool linear)
        {
            if (texture.isReadable && !GraphicsFormatUtility.IsCompressedFormat(texture.graphicsFormat)) return texture;
            var rt = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            Graphics.Blit(texture, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false, linear);
            copy.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            copy.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            return copy;
        }

        private static Texture LoadImage(GalaxyToonVrmData.ImageData image, int index, string folder, Dictionary<string, Texture> vrmTextures)
        {
            if (string.IsNullOrEmpty(image.data))
                return image.sourceTexture != null && vrmTextures.TryGetValue(image.sourceTexture, out var found) ? found : null;

            var path = $"{folder}/{index:000}_{Safe(image.name)}{image.extension}";
            File.WriteAllBytes(path, Convert.FromBase64String(image.data));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.sRGBTexture = !image.linear;
                importer.wrapMode = (TextureWrapMode)image.wrap;
                importer.filterMode = (FilterMode)image.filter;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture>(path);
        }

        private static Material SaveMaterial(GalaxyToonVrmData.MaterialData data, List<Texture> textures, string path)
        {
            var shader = Shader.Find(data.shader);
            if (shader == null)
            {
                Debug.LogWarning($"シェーダーが見つかりません：{data.shader}（{data.name}）");
                return null;
            }

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            var m = existing != null ? existing : new Material(shader);
            m.shader = shader;
            m.name = data.name;
            foreach (var f in data.floats) if (m.HasProperty(f.key)) m.SetFloat(f.key, f.value);
            foreach (var c in data.colors) if (m.HasProperty(c.key)) m.SetColor(c.key, new Color(c.x, c.y, c.z, c.w));
            foreach (var v in data.vectors) if (m.HasProperty(v.key)) m.SetVector(v.key, new Vector4(v.x, v.y, v.z, v.w));
            foreach (var t in data.textures)
            {
                if (!m.HasProperty(t.key) || t.image < 0 || t.image >= textures.Count) continue;
                m.SetTexture(t.key, textures[t.image]);
                m.SetTextureScale(t.key, new Vector2(t.scaleX, t.scaleY));
                m.SetTextureOffset(t.key, new Vector2(t.offsetX, t.offsetY));
            }

            m.shaderKeywords = data.keywords.ToArray();
            m.renderQueue = data.renderQueue;
            if (existing == null) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        private static string Safe(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
