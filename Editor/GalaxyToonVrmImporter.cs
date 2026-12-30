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
            GalaxyToonVrmData data = null;
            try { data = JsonUtility.FromJson<GalaxyToonVrmData>(File.ReadAllText(file)); }
            catch (ArgumentException) { } // 壊れた JSON は例外にしない
            // マテリアルの入っていない JSON(光の JSON など)では作らない(前に作った Prefab を、質感なしで上書きしない)
            if (data == null || data.materials == null || data.materials.Count == 0 || Build(vrmPath, data) == null) Debug.LogWarning("質感の JSON を当てられませんでした：" + file);
        }

        /// <summary>VRM の質感の設定：VRM の extras、無ければ横の「名前.galaxytoon.json」。無ければ null。</summary>
        public static GalaxyToonVrmData ReadData(string vrmPath)
        {
            try
            {
                // VRM の中を先に読む（横に古い JSON が残っていても、書き出し直した VRM の設定が勝つ）
                var json = GalaxyToonVrmData.ReadJsonFromGlb(File.ReadAllBytes(vrmPath));
                if (!string.IsNullOrEmpty(json)) return JsonUtility.FromJson<GalaxyToonVrmData>(json);
                var sidecar = SidecarPath(vrmPath);
                return File.Exists(sidecar) ? JsonUtility.FromJson<GalaxyToonVrmData>(File.ReadAllText(sidecar)) : null;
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

            // 髪の影・キャラの落ち影は Renderer の機能なので、無いと書き出し元と同じ見た目にならない
            GalaxyToonTools.AddRendererFeature<GalaxyHairShadowFeature>("髪の影", "");
            GalaxyToonTools.AddRendererFeature<GalaxyCharacterShadowFeature>("キャラの落ち影", "");

            var name = Path.GetFileNameWithoutExtension(vrmPath);
            var folder = $"{Path.GetDirectoryName(vrmPath)?.Replace('\\', '/')}/{name}_GalaxyToon";
            EnsureFolder(folder);
            EnsureFolder(folder + "/Textures");
            EnsureFolder(folder + "/Materials");

            var vrmTextures = AssetDatabase.LoadAllAssetsAtPath(vrmPath).OfType<Texture>()
                .Concat(AssetDatabase.GetDependencies(vrmPath, false).Select(AssetDatabase.LoadAssetAtPath<Texture>).Where(t => t != null))
                .GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            // VRM から取り出した画像も、書き出し元と同じく圧縮しない(髪の色や細い線が崩れる)
            foreach (var texture in vrmTextures.Values)
                if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) is TextureImporter importer && importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
            var textures = data.images.Select((image, i) => LoadImage(image, i, folder + "/Textures", vrmTextures)).ToList();
            // 同じ名前(大文字と小文字だけが違う名前も)のマテリアルが 1 つのファイルに重ならないよう、2 つ目からは番号を付ける
            var usedMaterialPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var materials = data.materials.Select(m =>
            {
                var path = $"{folder}/Materials/{Safe(m.name)}.mat";
                for (var n = 2; !usedMaterialPaths.Add(path); n++) path = $"{folder}/Materials/{Safe(m.name)}_{n}.mat";
                return SaveMaterial(m, textures, path);
            }).ToList();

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

                // 書き出したときの GalaxyToon の光を、このキャラだけに当てる(シーンの光が違っても同じ質感。ほかのキャラには効かない)
                var scene = data.scene;
                var toonDir = scene != null && scene.captured ? new Vector3(scene.toonLightDir.x, scene.toonLightDir.y, scene.toonLightDir.z) : Vector3.zero;
                if (toonDir.sqrMagnitude > 1e-6f)
                {
                    var toon = new GameObject("GalaxyToon Light").AddComponent<GalaxyToonLight>();
                    toon.transform.SetParent(instance.transform, false);
                    toon.transform.localRotation = Quaternion.LookRotation(-toonDir.normalized);
                    toon.color = new Color(scene.toonLightColor.x, scene.toonLightColor.y, scene.toonLightColor.z, 1f);
                    toon.intensity = 1f;
                    toon.night = scene.night;
                    toon.target = instance;
                }

                var prefabPath = $"{folder}/{instance.name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("GalaxyToon の Prefab を作りました：" + prefabPath);
                if (data.scene != null && data.scene.captured) BuildScene(data.scene, folder, name);
                return prefabPath;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>
        /// GalaxyToon にした Prefab(元は vrmPath の VRM)から設定を作る。VRM の中にある画像は名前で参照し、それ以外は画像ごと入れる。
        /// メッシュは、VRM に無いレンダラーは丸ごと、VRM のメッシュを置き換えたものは UV3〜UV8 と頂点カラーを入れる。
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
                    ? CaptureReplaced(mesh, path)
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

        /// <summary>いま開いているシーンの光（GalaxyToon の光・逆光・太陽・環境光）と、効いている全体の Volume を読む。</summary>
        public static GalaxyToonVrmData.SceneData CaptureScene()
        {
            var scene = new GalaxyToonVrmData.SceneData
            {
                captured = true,
                toonLightDir = Shader.GetGlobalVector("_AdvToonLightDir"),
                toonLightColor = Shader.GetGlobalVector("_AdvToonLightColor"),
                backLightDir = Shader.GetGlobalVector("_GalaxyBackLightDir"),
                backLightColor = Shader.GetGlobalColor("_GalaxyBackLightColor"),
                night = Shader.GetGlobalFloat("_GalaxyNight"),
                ambientMode = (int)RenderSettings.ambientMode,
                ambientLight = RenderSettings.ambientLight,
                ambientIntensity = RenderSettings.ambientIntensity,
                ambientProbe = new float[27],
                shadeFade = Shader.GetGlobalFloat("_GalaxyShadeFade"),
                lightLevel = Shader.GetGlobalFloat("_GalaxyLightLevel"),
                lightCeilingOff = Shader.GetGlobalFloat("_GalaxyLightCeilingOff"),
            };
            var probe = RenderSettings.ambientProbe;
            for (var c = 0; c < 3; c++)
                for (var i = 0; i < 9; i++) scene.ambientProbe[c * 9 + i] = probe[c, i];

            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional && l.isActiveAndEnabled))
                scene.lights.Add(new GalaxyToonVrmData.LightData { name = light.name, rotation = light.transform.rotation, color = light.color, intensity = light.intensity, shadows = (int)light.shadows, shadowStrength = light.shadowStrength });
            var sun = RenderSettings.sun != null ? RenderSettings.sun : Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional && l.isActiveAndEnabled);
            if (sun != null)
            {
                scene.hasSun = true;
                scene.sunRotation = sun.transform.rotation;
                scene.sunColor = sun.color;
                scene.sunIntensity = sun.intensity;
            }

            // 優先度の低い順に重ね、同じ種類は後(優先度の高い方)が勝つ
            var components = new Dictionary<Type, UnityEngine.Rendering.VolumeComponent>();
            // 保存しない(DontSave)Volume も拾う
            foreach (var volume in Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.Volume>().Where(v => !EditorUtility.IsPersistent(v)).Where(v => v.isActiveAndEnabled && v.isGlobal && v.weight > 0f).OrderBy(v => v.priority))
            {
                var profile = volume.HasInstantiatedProfile() ? volume.profile : volume.sharedProfile;
                if (profile == null) continue;
                foreach (var c in profile.components)
                    if (c != null && c.active) components[c.GetType()] = c;
            }

            foreach (var c in components.Values)
                scene.volume.Add(new GalaxyToonVrmData.ComponentData { type = c.GetType().AssemblyQualifiedName, json = EditorJsonUtility.ToJson(c) });
            return scene;
        }

        /// <summary>「名前_Scene」Prefab：全体の Volume・ディレクショナルライト・環境光と逆光。シーンに 1 つ置く(GalaxyToon の光はキャラの Prefab に入る)。</summary>
        private static void BuildScene(GalaxyToonVrmData.SceneData scene, string folder, string name)
        {
            var profilePath = $"{folder}/{name}_Scene_Volume.asset";
            // 置いてある「名前_Scene」から外れないよう、前の Profile を使い回す(GUID を変えない)
            var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            foreach (var old in profile.components.ToArray())
            {
                profile.Remove(old.GetType());
                Object.DestroyImmediate(old, true);
            }
            foreach (var c in scene.volume)
            {
                var type = Type.GetType(c.type);
                if (type == null || !typeof(UnityEngine.Rendering.VolumeComponent).IsAssignableFrom(type)) continue;
                var component = profile.Add(type);
                EditorJsonUtility.FromJsonOverwrite(c.json, component);
                component.name = type.Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            // プロジェクト既定の Volume が足すポスト処理を打ち消す(書き出したときに無かったものは既定値で上書き)
            var projectProfiles = new List<UnityEngine.Rendering.VolumeProfile>();
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp && urp.volumeProfile != null) projectProfiles.Add(urp.volumeProfile);
            var defaults = UnityEngine.Rendering.GraphicsSettings.GetRenderPipelineSettings<UnityEngine.Rendering.Universal.URPDefaultVolumeProfileSettings>();
            if (defaults != null && defaults.volumeProfile != null) projectProfiles.Add(defaults.volumeProfile);
            foreach (var p in projectProfiles)
                foreach (var c in p.components)
                {
                    if (c == null || profile.Has(c.GetType())) continue;
                    var component = profile.Add(c.GetType());
                    component.name = c.GetType().Name;
                    component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                    AssetDatabase.AddObjectToAsset(component, profile);
                }
            foreach (var c in profile.components)
            {
                c.active = true;
                foreach (var parameter in c.parameters) parameter.overrideState = true;
            }

            EditorUtility.SetDirty(profile);
            var root = new GameObject(name + "_Scene");
            try
            {
                var volume = root.AddComponent<UnityEngine.Rendering.Volume>();
                volume.isGlobal = true;
                volume.priority = 1000f;
                volume.sharedProfile = profile;
                foreach (var data in scene.lights)
                {
                    var light = new GameObject(data.name).AddComponent<Light>();
                    light.transform.SetParent(root.transform, false);
                    light.type = LightType.Directional;
                    light.transform.rotation = data.rotation;
                    light.color = data.color;
                    light.intensity = data.intensity;
                    light.shadows = (LightShadows)data.shadows;
                    light.shadowStrength = data.shadowStrength;
                }

                if (scene.lights.Count == 0 && scene.hasSun)
                {
                    var sun = new GameObject("Sun").AddComponent<Light>();
                    sun.transform.SetParent(root.transform, false);
                    sun.type = LightType.Directional;
                    sun.transform.rotation = scene.sunRotation;
                    sun.color = scene.sunColor;
                    sun.intensity = scene.sunIntensity;
                    sun.shadows = LightShadows.Soft;
                }

                var look = root.AddComponent<GalaxyToonSceneLook>();
                look.ambientMode = (UnityEngine.Rendering.AmbientMode)scene.ambientMode;
                look.ambientLight = scene.ambientLight;
                look.ambientIntensity = scene.ambientIntensity;
                look.ambientProbe = scene.ambientProbe;
                look.backLightDir = scene.backLightDir;
                look.backLightColor = scene.backLightColor;
                look.shadeFade = scene.shadeFade;
                look.lightLevel = scene.lightLevel;
                look.lightCeilingOff = scene.lightCeilingOff > 0.5f;
                if (scene.animeLines != null && (scene.animeLines.lines || scene.animeLines.glowStrength > 0.001f))
                {
                    var lines = root.AddComponent<GalaxyToonAnimeLines>();
                    lines.settings = scene.animeLines;
                    lines.shader = Shader.Find("Hidden/GalaxyToon/AnimeLines");
                }
                PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/{name}_Scene.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // UV8 の輪郭線の向きは法線・接線を基準にしているので、置き換えたメッシュの法線・接線も入れる
        private static GalaxyToonVrmData.MeshData CaptureReplaced(Mesh mesh, string path)
        {
            var result = CaptureChannels(mesh, path) ?? new GalaxyToonVrmData.MeshData { renderer = path, vertexCount = mesh.vertexCount };
            result.normals = Flatten(mesh.normals.Select(v => (Vector4)v).ToList(), 3);
            result.tangents = Flatten(mesh.tangents.ToList(), 4);
            return result;
        }

        private static GalaxyToonVrmData.MeshData CaptureChannels(Mesh mesh, string path)
        {
            var result = new GalaxyToonVrmData.MeshData { renderer = path, vertexCount = mesh.vertexCount };
            for (var channel = 2; channel <= 7; channel++)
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
                    if (m.normals != null && m.normals.Length == m.vertexCount * 3) mesh.SetNormals(Unflatten(m.normals, 3).Select(v => (Vector3)v).ToList());
                    if (m.tangents != null && m.tangents.Length == m.vertexCount * 4) mesh.SetTangents(Unflatten(m.tangents, 4));
                }

                foreach (var c in m.channels)
                {
                    var list = Unflatten(c.values, c.dimension);
                    if (c.channel == GalaxyToonVrmData.ColorChannel) mesh.SetColors(list.Select(v => (Color)v).ToList());
                    else mesh.SetUVs(c.channel, list);
                }

                mesh.name = renderer.name;
                var path = $"{folder}/{index++:000}_{Safe(renderer.name)}.asset";
                // 上書き(CopySerialized)では UV が落ちるので作り直す。GUID は残す(置いてある Prefab からメッシュが外れないように)
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null)
                {
                    CopyMesh(mesh, existing);
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(mesh);
                    mesh = existing;
                }
                else AssetDatabase.CreateAsset(mesh, path);
                var bounds = renderer.localBounds;
                renderer.sharedMesh = mesh;
                renderer.localBounds = bounds.size.sqrMagnitude > 0f ? bounds : mesh.bounds;
            }
        }

        private static void CopyMesh(Mesh from, Mesh to)
        {
            to.Clear();
            to.ClearBlendShapes();
            to.name = from.name;
            to.indexFormat = from.indexFormat;
            to.vertices = from.vertices;
            to.normals = from.normals;
            to.tangents = from.tangents;
            to.colors = from.colors;
            var uv = new List<Vector4>();
            for (var i = 0; i < 8; i++)
            {
                from.GetUVs(i, uv);
                if (uv.Count == from.vertexCount) to.SetUVs(i, uv);
            }
            to.bindposes = from.bindposes;
            to.SetBoneWeights(from.GetBonesPerVertex(), from.GetAllBoneWeights());
            to.subMeshCount = from.subMeshCount;
            for (var i = 0; i < from.subMeshCount; i++) to.SetIndices(from.GetIndices(i), from.GetTopology(i), i);
            var dv = new Vector3[from.vertexCount];
            var dn = new Vector3[from.vertexCount];
            var dt = new Vector3[from.vertexCount];
            for (var s = 0; s < from.blendShapeCount; s++)
                for (var f = 0; f < from.GetBlendShapeFrameCount(s); f++)
                {
                    from.GetBlendShapeFrameVertices(s, f, dv, dn, dt);
                    to.AddBlendShapeFrame(from.GetBlendShapeName(s), from.GetBlendShapeFrameWeight(s, f), dv, dn, dt);
                }
            to.bounds = from.bounds;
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
                linear = !GraphicsFormatUtility.IsSRGBFormat(texture.graphicsFormat), noMipmaps = texture.mipmapCount <= 1,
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
                // SDF・マスク・輪郭線の太さは圧縮で崩れるので、書き出し元と同じく圧縮しない
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                // 陰影の帯(ランプ)はミップマップがあると縦に混ざって色が変わる
                importer.mipmapEnabled = !image.noMipmaps;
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
            // 書き出し元で外したテクスチャが、前に作ったマテリアルに残らないよう、いったん全部外す
            if (existing != null) foreach (var key in m.GetTexturePropertyNames()) m.SetTexture(key, null);
            m.name = Path.GetFileNameWithoutExtension(path);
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
            if (shader.name == "GalaxyShader/Toon") GalaxyToonMaterial.Apply(m); // 半透明が影・輪郭線を描かないように、パスの有効/無効も揃える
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
