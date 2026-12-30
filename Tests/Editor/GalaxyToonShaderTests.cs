using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GalaxyToon;
using GalaxyToon.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace GalaxyToon.Tests
{
    /// <summary>
    /// GalaxyToon（シェーダーのパッケージ）の点検：コンパイル、マテリアルの値の宣言（SRP Batcher）、パスごとのキーワード、
    /// 描画モードの切り替え、いくつかの組み合わせで描けるか、止めた描画機能の値が残らないか。
    /// </summary>
    public class GalaxyToonShaderTests
    {
        // パッケージの場所はシェーダーから決める(Packages/ でも Assets/ の下でも動く)
        private static string PackageRoot => Path.GetDirectoryName(Path.GetDirectoryName(AssetDatabase.GetAssetPath(Shader.Find("GalaxyShader/Toon"))));
        private const string ToonShaderName = "GalaxyShader/Toon";

        private static string ShaderFile(string name) => Path.GetFullPath(Path.Combine(PackageRoot, "Shaders", name));

        private static string Read(string name) => File.ReadAllText(ShaderFile(name));

        private static readonly string[] TextureTypes = { "2D", "3D", "Cube", "2DArray", "CubeArray" };

        // ---- コンパイル

        [TestCase("GalaxyShader/Toon")]
        [TestCase("GalaxyShader/ToonFur")]
        [TestCase("Hidden/GalaxyToon/Screen")]
        [TestCase("Hidden/GalaxyToon/AnimeLines")]
        [TestCase("GalaxyShader/Water")]
        [TestCase("GalaxyShader/WaterParticle")]
        [TestCase("GalaxyShader/Waterfall")]
        [TestCase("Hidden/GalaxyToon/WaterSim")]
        [TestCase("Hidden/GalaxyToon/Underwater")]
        public void Shader_CompilesWithoutErrors(string name)
        {
            var shader = Shader.Find(name);
            Assert.IsNotNull(shader, name);
            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == ShaderCompilerMessageSeverity.Error).Select(m => m.message + " @" + m.file + ":" + m.line).ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), name);
        }

        /// <summary>エディターの画面には出ない組み合わせ（PC の VR のシングルパス、Quest などの Android）も、全パスがコンパイルできる。本体は 1 つに 1 分ほどかかる。</summary>
        [TestCase(ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64, "STEREO_INSTANCING_ON")]
        [TestCase(ShaderCompilerPlatform.Vulkan, BuildTarget.Android, "STEREO_MULTIVIEW_ON")]
        public void AllPasses_CompileForVrAndMobile(ShaderCompilerPlatform platform, BuildTarget target, string stereo)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target) || (platform == ShaderCompilerPlatform.D3D && Application.platform != RuntimePlatform.WindowsEditor))
                Assert.Ignore($"{target} 用にコンパイルできない環境");
            foreach (string name in new[] { ToonShaderName, "GalaxyShader/ToonFur", "GalaxyShader/Water", "GalaxyShader/WaterParticle", "Hidden/GalaxyToon/WaterSim", "Hidden/GalaxyToon/Underwater" })
            {
                ShaderData.Subshader sub = ShaderUtil.GetShaderData(Shader.Find(name)).GetSubshader(0);
                for (int i = 0; i < sub.PassCount; i++)
                    foreach (ShaderType type in new[] { ShaderType.Vertex, ShaderType.Fragment })
                    {
                        ShaderData.VariantCompileInfo info = sub.GetPass(i).CompileVariant(type, new[] { stereo, "_MAIN_LIGHT_SHADOWS_CASCADE" }, platform, target);
                        Assert.IsTrue(info.Success, $"{name} {sub.GetPass(i).Name} {type}\n" + string.Join("\n", info.Messages.Select(m => m.message)));
                    }
            }
        }

        /// <summary>コンポーネントが名前で探すシェーダーは、ビルドで外れないように Resources の GalaxyToonShaders に並んでいる。</summary>
        [Test]
        public void ShadersFoundByName_AreKeptInBuilds()
        {
            var code = Directory.GetFiles(Path.GetFullPath(Path.Combine(PackageRoot, "Runtime")), "*.cs").Where(f => File.ReadAllText(f).Contains("GalaxyToonShaders.Find(")).Select(File.ReadAllText);
            var names = code.SelectMany(c => Regex.Matches(c, "\"((?:Hidden/GalaxyToon|GalaxyShader)/\\w+)\"").Cast<Match>()).Select(m => m.Groups[1].Value).Distinct().ToList();
            Assert.GreaterOrEqual(names.Count, 6, string.Join(", ", names));
            var kept = AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(Resources.Load<ShaderVariantCollection>("GalaxyToonShaders")));
            Assert.IsEmpty(names.Where(n => !kept.Contains(AssetDatabase.GetAssetPath(Shader.Find(n)))).ToList());
        }

        /// <summary>深度テクスチャを読む機能は、何も足していない URP Renderer でも、カメラの Depth Texture をオンにするだけで効く。</summary>
        [TestCase("_DepthRim")]
        [TestCase("_CreviceAO")]
        [TestCase("_ContactShadow")]
        public void DepthFeatures_WorkWithDepthTextureOnly(string toggle)
        {
            var created = new List<Object>();
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                var origin = new Vector3(0f, -3000f, 0f);
                var material = new Material(Shader.Find(ToonShaderName));
                material.SetColor("_BaseColor", new Color(0.4f, 0.3f, 0.3f));
                material.SetColor("_RimColor", new Color(0.6f, 0.1f, 0.1f));
                material.SetFloat("_CreviceStrength", 1f);
                material.SetFloat("_ContactShadowLength", 10f);
                material.SetFloat("_ContactShadowStrength", 1f);
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.transform.position = origin;
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.position = origin + new Vector3(0.2f, 0.2f, -0.5f);
                cube.transform.localScale = Vector3.one * 0.1f;
                sphere.GetComponent<Renderer>().sharedMaterial = cube.GetComponent<Renderer>().sharedMaterial = material;
                var light = new GameObject("Light").AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(45f, 200f, 0f) * Quaternion.Euler(0f, 180f, 0f);
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.position = origin + new Vector3(0f, 0f, -2.5f);
                camera.fieldOfView = 35f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 20f;
                camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().requiresDepthTexture = true;
                camera.targetTexture = new RenderTexture(128, 128, 24);
                var read = new Texture2D(128, 128, TextureFormat.RGBA32, false);
                created.AddRange(new Object[] { material, sphere, cube, light.gameObject, camera.gameObject, camera.targetTexture, read });

                Color32[] Render(float on)
                {
                    material.SetFloat(toggle, on);
                    GalaxyToonMaterial.Apply(material);
                    // 前の描画の深度が残っていると、先に深度を用意しなくても効いて見える。何も無い画面を 1 度描いて消す
                    sphere.SetActive(false); cube.SetActive(false);
                    camera.Render();
                    sphere.SetActive(true); cube.SetActive(true);
                    camera.Render();
                    RenderTexture.active = camera.targetTexture;
                    read.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                    RenderTexture.active = null;
                    return read.GetPixels32();
                }

                Color32[] off = Render(0f), shown = Render(1f);
                Assert.Greater(off.Where((c, i) => Mathf.Abs(c.r - shown[i].r) > 8).Count(), 5, toggle);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                foreach (Object o in created) Object.DestroyImmediate(o);
            }
        }

        /// <summary>カメラを重ねていても(UI・武器用の Overlay)、下のカメラに足した画面の効果が残る。</summary>
        [Test]
        public void ScreenEffects_StayUnderAnOverlayCamera()
        {
            var created = new List<Object>();
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            var others = Camera.allCameras.Where(c => c.CompareTag("MainCamera")).ToList();
            foreach (Camera c in others) c.tag = "Untagged";
            try
            {
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.transform.position = new Vector3(0f, -3000f, 0f);
                var camera = new GameObject("Base") { tag = "MainCamera" }.AddComponent<Camera>();
                camera.transform.position = sphere.transform.position + Vector3.back * 2.5f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.8f, 0.7f, 0.6f);
                camera.targetTexture = new RenderTexture(64, 64, 24);
                var overlay = new GameObject("Overlay").AddComponent<Camera>();
                overlay.cullingMask = 0;
                overlay.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderType = UnityEngine.Rendering.Universal.CameraRenderType.Overlay;
                camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().cameraStack.Add(overlay);
                var effect = new GameObject("Lines").AddComponent<GalaxyToonAnimeLines>();
                effect.settings.glowStrength = 1f;
                effect.settings.glowThreshold = 0f;
                var read = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                created.AddRange(new Object[] { sphere, camera.gameObject, overlay.gameObject, effect.gameObject, camera.targetTexture, read });

                Color32[] Render(bool on)
                {
                    effect.enabled = on;
                    camera.Render();
                    RenderTexture.active = camera.targetTexture;
                    read.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
                    RenderTexture.active = null;
                    return read.GetPixels32();
                }

                Color32[] off = Render(false), shown = Render(true);
                Assert.Greater(off.Where((c, i) => Mathf.Abs(c.r - shown[i].r) > 8).Count(), 50);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                foreach (Object o in created) Object.DestroyImmediate(o);
                foreach (Camera c in others) if (c != null) c.tag = "MainCamera";
            }
        }

        // ---- マテリアルの値の宣言

        /// <summary>Properties の値（テクスチャ以外）は UnityPerMaterial に、UnityPerMaterial の値は Properties にある（SRP Batcher が効き、値が正しく入る）。</summary>
        [Test]
        public void Properties_MatchUnityPerMaterialBuffer()
        {
            var properties = PropertyTypes(Read("GalaxyToon.shader"));
            var buffer = UnityPerMaterial(Read("GalaxyToonInput.hlsl"));
            var shader = Read("GalaxyToon.shader");
            // 描画の状態（Cull・Blend・Stencil など）とキーワードの切り替えは、シェーダーの中で値として読まないので要らない
            var stateOnly = new HashSet<string>(Regex.Matches(shader, @"\[\s*(_\w+)\s*\]").Cast<Match>().Select(m => m.Groups[1].Value));
            var toggles = new HashSet<string>(Regex.Matches(shader, @"\[(?:Toggle|ToggleOff|KeywordEnum)\(\w+[^\]]*\]\s*(_\w+)").Cast<Match>().Select(m => m.Groups[1].Value));
            var hidden = new HashSet<string> { "_RenderMode", "_AlphaClip", "_QueueOffset", "_SdfFollowHead" };
            var missing = properties.Where(p => !TextureTypes.Contains(p.Value) && !buffer.Contains(p.Key) && !stateOnly.Contains(p.Key) && !toggles.Contains(p.Key) && !hidden.Contains(p.Key)).Select(p => p.Key).ToList();
            Assert.IsEmpty(missing, "Properties にあって UnityPerMaterial に無い値: " + string.Join(", ", missing));

            var extra = buffer.Where(b => !properties.ContainsKey(b) && !b.EndsWith("_ST") && !b.EndsWith("_TexelSize")).ToList();
            Assert.IsEmpty(extra, "UnityPerMaterial にあって Properties に無い値: " + string.Join(", ", extra));
        }

        /// <summary>値はシェーダーのコード（hlsl）で、同じ名前が UnityPerMaterial の外に二重に宣言されていない（グローバルと混ざらない）。</summary>
        [Test]
        public void UnityPerMaterial_NamesAreNotRedeclaredOutside()
        {
            var input = Read("GalaxyToonInput.hlsl");
            var start = input.IndexOf("CBUFFER_START(UnityPerMaterial)");
            var end = input.IndexOf("CBUFFER_END", start);
            var outside = input.Substring(0, start) + input.Substring(end);
            var buffer = UnityPerMaterial(input);
            var redeclared = buffer.Where(name => Regex.IsMatch(outside, @"^\s*(?:half|float|int|uint)[234]?\s+" + Regex.Escape(name) + @"\s*;", RegexOptions.Multiline)).ToList();
            Assert.IsEmpty(redeclared, string.Join(", ", redeclared));
        }

        // ---- キーワード

        [Test]
        public void ToggleKeywords_AreDeclaredAndUsed()
        {
            var shader = Read("GalaxyToon.shader");
            var toggles = Regex.Matches(shader, @"\[(?:Toggle|ToggleOff)\((\w+)\)\]").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
            var declared = new HashSet<string>(Passes(shader).SelectMany(p => p.keywords));
            var used = KeywordsTested(Directory.GetFiles(Path.GetDirectoryName(ShaderFile("GalaxyToon.shader")), "*.hlsl").Select(File.ReadAllText).Append(shader));
            Assert.IsEmpty(toggles.Where(k => !declared.Contains(k)).ToList(), "どのパスでも宣言していないキーワード");
            Assert.IsEmpty(toggles.Where(k => !used.Contains(k)).ToList(), "コードで使っていないキーワード");
        }

        /// <summary>
        /// ForwardLit 以外のパスで、そのパスのコード（GalaxyToonPasses・GalaxyToonInput）が調べるキーワードは、そのパスで宣言している
        /// （宣言していないと、ディゾルブ・切り抜きなどがそのパスだけ効かない：消えた所に影・線が残る）。
        /// </summary>
        [Test]
        public void NonForwardPasses_DeclareTheKeywordsTheirCodeTests()
        {
            var shader = Read("GalaxyToon.shader");
            var toggles = new HashSet<string>(Regex.Matches(shader, @"\[(?:Toggle|ToggleOff|KeywordEnum)\((\w+)").Cast<Match>().Select(m => m.Groups[1].Value));
            var tested = KeywordsTested(new[] { Read("GalaxyToonPasses.hlsl"), Read("GalaxyToonInput.hlsl") });
            var problems = new List<string>();
            foreach (var (name, keywords) in Passes(shader).Where(p => p.name != "ForwardLit"))
            {
                var missing = tested.Where(k => toggles.Contains(k) && !keywords.Contains(k)).ToList();
                if (missing.Count > 0) problems.Add(name + ": " + string.Join(", ", missing));
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // ---- 描画モード

        [TestCase(GalaxyToonGUI.RenderMode.Opaque)]
        [TestCase(GalaxyToonGUI.RenderMode.Cutout)]
        [TestCase(GalaxyToonGUI.RenderMode.Transparent)]
        public void Apply_SetsRenderStatesForMode(GalaxyToonGUI.RenderMode mode)
        {
            var material = new Material(Shader.Find(ToonShaderName));
            try
            {
                material.SetFloat("_RenderMode", (float)mode);
                GalaxyToonGUI.Apply(material);
                var cutout = mode == GalaxyToonGUI.RenderMode.Cutout;
                var transparent = mode == GalaxyToonGUI.RenderMode.Transparent;
                Assert.AreEqual(cutout, material.IsKeywordEnabled("_ALPHATEST_ON"), "_ALPHATEST_ON");
                Assert.AreEqual(transparent ? 0f : 1f, material.GetFloat("_ZWrite"), "_ZWrite");
                Assert.AreEqual(cutout ? 1f : 0f, material.GetFloat("_AlphaToMask"), "_AlphaToMask（半透明で入れるとアルファが二重に効く）");
                Assert.AreEqual((float)(transparent ? BlendMode.SrcAlpha : BlendMode.One), material.GetFloat("_SrcBlend"), "_SrcBlend");
                Assert.AreEqual((float)(transparent ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero), material.GetFloat("_DstBlend"), "_DstBlend");
                var queue = transparent ? (int)RenderQueue.Transparent : cutout ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
                Assert.GreaterOrEqual(material.renderQueue, queue, "renderQueue");
                Assert.Less(material.renderQueue, queue + 50, "renderQueue");
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        // ---- 描けるか

        [TestCase(0, false, false)]
        [TestCase(0, true, true)]
        [TestCase(1, false, true)]
        [TestCase(2, false, true)]
        public void AnimeSection_TracksBothModeSettings(int mode, bool anime, bool expected)
        {
            var material = new Material(Shader.Find(ToonShaderName));
            try
            {
                material.SetFloat("_IllustrationMode", mode);
                material.SetFloat("_AnimeMode", anime ? 1f : 0f);
                GalaxyToonGUI.Apply(material);
                Assert.AreEqual(expected, GalaxyToonMaterial.SectionInUse(material, "アニメ塗り"));
            }
            finally { Object.DestroyImmediate(material); }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void Illustration_PreservesDissolveEdgeColor(int mode)
        {
            var pixel = RenderSphere(0, "_DISSOLVE", m =>
            {
                m.SetFloat("_IllustrationMode", mode);
                // 白いノイズの値 1 に消失境界を合わせる。
                m.SetTexture("_DissolveNoise", Texture2D.whiteTexture);
                m.SetFloat("_DissolveNoiseTexOn", 1f);
                m.SetFloat("_DissolveEdgeWidth", 0.25f);
                m.SetFloat("_DissolveAmount", 0.8f);
                m.SetColor("_DissolveEdgeColor", Color.green);
            });
            Assert.Greater(pixel.g, 0.9f);
            Assert.Less(pixel.r + pixel.b, 0.1f);
        }

        [Test]
        public void Illustration_BlackMaskSuppressesAnimeShadow()
        {
            Color Sample(Texture mask) => RenderSphere(0, "", m =>
            {
                m.SetFloat("_IllustrationMode", 2f);
                m.SetFloat("_IllustrationCut", 1f);
                m.SetFloat("_IllustrationDepth", 1f);
                m.SetFloat("_AnimeShadowValue", 0.3f);
                m.SetTexture("_ShadeAmountMap", mask);
            });
            Assert.Greater(Sample(Texture2D.blackTexture).r, Sample(Texture2D.whiteTexture).r + 0.15f);
        }

        /// <summary>裏面の色は、裏から見えた面だけに出る。</summary>
        [Test]
        public void BackFaceColor_AppearsOnlyOnBackFaces()
        {
            Color Sample(CullMode cull) => RenderSphere(0, "", m =>
            {
                m.SetFloat("_Cull", (float)cull);
                m.SetFloat("_LightFloor", 1f);
                m.SetColor("_BackFaceColor", Color.red);
            });
            Color back = Sample(CullMode.Front), front = Sample(CullMode.Back);
            Assert.Greater(back.r - back.g, 0.4f, "裏: " + back);
            Assert.Less(front.r - front.g, 0.1f, "表: " + front);
        }

        /// <summary>マットキャップの歪みを補正しても、画像の上が球の上に出る(上下が反対にならない)。</summary>
        [TestCase(0f)]
        [TestCase(1f)]
        public void MatCap_TopOfImageIsAtTopOfSphere(float viewFix)
        {
            var matCap = new Texture2D(1, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            matCap.SetPixels(new[] { Color.black, Color.white }); // 下が黒、上が白
            matCap.Apply();
            try
            {
                Color Sample(int y) => RenderSphere(0, "_MATCAP", m =>
                {
                    m.SetColor("_BaseColor", new Color(0.3f, 0.3f, 0.3f));
                    m.SetFloat("_LightFloor", 1f);
                    m.SetTexture("_MatCapTex", matCap);
                    m.SetFloat("_MatCapViewFix", viewFix);
                }, y);
                Assert.Greater(Sample(37).g, Sample(27).g + 0.2f); // 球の半径は約 9 画素
            }
            finally
            {
                Object.DestroyImmediate(matCap);
            }
        }

        /// <summary>URP のビルドの仕分け(ShaderStripTool.StripMultiCompile)は動的分岐を考えていない。これらを dynamic_branch にすると、エディターでは描けるのに、ビルドしたアプリでは本体が消える。</summary>
        [TestCase("GalaxyToon.shader")]
        [TestCase("GalaxyToonFur.shader")]
        public void KeywordsStrippedByUrp_AreNotDynamicBranches(string file)
        {
            StringAssert.DoesNotMatch(@"#pragma\s+dynamic_branch\w*[^\r\n/]*(_REFLECTION_PROBE_|_LIGHT_LAYERS)", Read(file));
        }

        /// <summary>いくつかのキーワードの組み合わせで球を描き、エラーが出ず、エラーのシェーダー（マゼンタ）にならず、色が NaN にならない。</summary>
        [TestCase(0, "")]
        [TestCase(1, "")]
        [TestCase(2, "")]
        [TestCase(0, "_ANIME")]
        [TestCase(1, "_ANIME _RIMLIGHT _SPECULAR _ANISOTROPY")]
        [TestCase(0, "_DISSOLVE _NEAR_FADE")]
        [TestCase(0, "_FACE _HAIR_SHADOW _NORMALMAP")]
        [TestCase(0, "_CONTACT_SHADOW _CREVICE_AO _DEPTH_RIM")]
        public void Render_SphereProducesValidPixels(int renderMode, string keywords)
            => RenderSphere(renderMode, keywords);

        private static Color RenderSphere(int renderMode, string keywords, System.Action<Material> configure = null, int y = 32)
        {
            var material = new Material(Shader.Find(ToonShaderName));
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var cameraObject = new GameObject("GalaxyToonTestCamera");
            var light = new GameObject("GalaxyToonTestLight").AddComponent<Light>();
            var target = new RenderTexture(64, 64, 24);
            var readback = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // 初めての組み合わせでも、仮の表示(何も描かない)ではなく、その場でコンパイルして描く
            try
            {
                material.SetFloat("_RenderMode", renderMode);
                GalaxyToonGUI.Apply(material);
                foreach (var keyword in keywords.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)) material.EnableKeyword(keyword);
                configure?.Invoke(material);
                sphere.GetComponent<Renderer>().sharedMaterial = material;
                sphere.transform.position = new Vector3(0f, -1000f, 0f);
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
                var camera = cameraObject.AddComponent<Camera>();
                camera.transform.position = sphere.transform.position + new Vector3(0f, 0f, -3f);
                camera.transform.LookAt(sphere.transform);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.targetTexture = target;
                camera.Render();
                camera.Render(); // 2 回描く: DX12 は新しいキーワードの組み合わせの初回の描画が間に合わないことがある
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
                readback.Apply();
                RenderTexture.active = null;
                var center = readback.GetPixel(32, 32);
                Assert.IsFalse(float.IsNaN(center.r) || float.IsNaN(center.g) || float.IsNaN(center.b), "NaN");
                Assert.IsFalse(center.r > 0.9f && center.g < 0.1f && center.b > 0.9f, "エラーのシェーダー（マゼンタ）: " + center);
                Assert.Greater(center.r + center.g + center.b, 0.02f, "何も描かれていない: " + center);
                return readback.GetPixel(32, y);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                RenderTexture.active = null;
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(readback);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(light.gameObject);
                Object.DestroyImmediate(sphere);
                Object.DestroyImmediate(material);
            }
        }

        // ---- 止めた描画機能

        /// <summary>
        /// 描画機能（キャラ専用の影・髪の影・Volume）を作ったあと、描かないフレームがあっても、シェーダーへの値は「使わない」に戻る
        /// （止めた機能は値を入れ直さないので、前の値が残ると顔が暗いまま・前の影の画像を読み続ける）。
        /// </summary>
        [Test]
        public void RendererFeatures_ResetGlobalsAtFrameStart()
        {
            var shadow = ScriptableObject.CreateInstance<GalaxyCharacterShadowFeature>();
            var hair = ScriptableObject.CreateInstance<GalaxyHairShadowFeature>();
            var volume = ScriptableObject.CreateInstance<GalaxyToonVolumeFeature>();
            var cameraObject = new GameObject("GalaxyToonTestCamera");
            var target = new RenderTexture(16, 16, 24);
            var shadowId = Shader.PropertyToID("_GalaxyCharShadowParams");
            var hairId = Shader.PropertyToID("_GalaxyHairShadowOn");
            var volumeId = Shader.PropertyToID("_GalaxyVolumeA");
            var before = (Shader.GetGlobalVector(shadowId), Shader.GetGlobalFloat(hairId), Shader.GetGlobalVector(volumeId));
            try
            {
                shadow.Create();
                hair.Create();
                volume.Create();
                Shader.SetGlobalVector(shadowId, new Vector4(1f, 0.001f, 1.5f, 1f));
                Shader.SetGlobalFloat(hairId, 1f);
                Shader.SetGlobalVector(volumeId, Vector4.one);
                // この 3 つはレンダラーに入っていない（＝止めた機能と同じ）。フレームを描くと、始めに戻る
                var camera = cameraObject.AddComponent<Camera>();
                camera.targetTexture = target;
                camera.Render();
                Assert.AreEqual(0f, Shader.GetGlobalVector(shadowId).w, "キャラ専用の影");
                Assert.AreEqual(0f, Shader.GetGlobalFloat(hairId), "髪の影");
                Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector(volumeId), "Volume");
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(shadow);
                Object.DestroyImmediate(hair);
                Object.DestroyImmediate(volume);
                Shader.SetGlobalVector(shadowId, before.Item1);
                Shader.SetGlobalFloat(hairId, before.Item2);
                Shader.SetGlobalVector(volumeId, before.Item3);
            }
        }

        // ---- 読み取り

        private static Dictionary<string, string> PropertyTypes(string shader)
        {
            var block = shader.Substring(shader.IndexOf("Properties"));
            block = block.Substring(0, block.IndexOf("SubShader"));
            var result = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(block, @"^\s*(?:\[[^\]]*\]\s*)*(_\w+)\s*\(\s*""[^""]*""\s*,\s*(\w+)", RegexOptions.Multiline)) result[m.Groups[1].Value] = m.Groups[2].Value;
            return result;
        }

        private static HashSet<string> UnityPerMaterial(string input)
        {
            var start = input.IndexOf("CBUFFER_START(UnityPerMaterial)");
            var end = input.IndexOf("CBUFFER_END", start);
            var block = Regex.Replace(input.Substring(start, end - start), @"//.*", "");
            var names = new HashSet<string>();
            foreach (Match m in Regex.Matches(block, @"\b(?:half|float|int|uint)[234]?(?:x[234])?\s+([^;]+);"))
            {
                foreach (var part in m.Groups[1].Value.Split(',')) names.Add(part.Trim().Split('[')[0]);
            }

            return names;
        }

        private static List<(string name, HashSet<string> keywords)> Passes(string shader)
        {
            var result = new List<(string, HashSet<string>)>();
            foreach (var pass in Regex.Split(shader, @"\n\s*Pass\s*\n").Skip(1))
            {
                var name = Regex.Match(pass, @"Name\s+""(\w+)""").Groups[1].Value;
                var keywords = new HashSet<string>();
                foreach (Match m in Regex.Matches(pass, @"#pragma\s+(?:shader_feature|multi_compile|dynamic_branch)\w*\s+([^\n]+)"))
                {
                    foreach (var word in m.Groups[1].Value.Split(new[] { ' ', '\t', '\r' }, System.StringSplitOptions.RemoveEmptyEntries)) keywords.Add(word);
                }

                result.Add((name, keywords));
            }

            return result;
        }

        private static HashSet<string> KeywordsTested(IEnumerable<string> sources)
        {
            var result = new HashSet<string>();
            foreach (var source in sources)
            {
                foreach (Match m in Regex.Matches(source, @"defined\((_[A-Z0-9_]+)\)")) result.Add(m.Groups[1].Value);
                foreach (Match m in Regex.Matches(source, @"#ifn?def\s+(_[A-Z0-9_]+)")) result.Add(m.Groups[1].Value);
                // dynamic_branch のキーワードは if (_X) で調べる
                foreach (Match line in Regex.Matches(source, @"\bif\s*\(([^\n]*)"))
                    foreach (Match m in Regex.Matches(line.Groups[1].Value, @"(?<![\w.])(_[A-Z][A-Z0-9_]*)\b")) result.Add(m.Groups[1].Value);
            }

            return result;
        }
    }
}
