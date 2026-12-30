using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace GalaxyToon
{
    /// <summary>内側の線とディフュージョンを、ゲームのカメラが描くたびに足す(レンダラーのアセットは変えない)。</summary>
    [ExecuteAlways]
    [AddComponentMenu("GalaxyToon/Galaxy Toon Anime Lines")]
    public sealed class GalaxyToonAnimeLines : MonoBehaviour
    {
        [Serializable]
        public sealed class Settings
        {
            public bool lines;
            public float lineWidth = 1f;
            public float lineStrength = 1f;
            public float creaseStrength;
            public float depthThreshold = 0.01f;
            public float normalThreshold = 0.3f;
            public float lineDarken = 0.3f;
            public float lineSaturate = 1f;
            public float glowStrength;
            public float glowRadius = 12f;
            public float glowThreshold = 0.6f;
            public float maxDepth = 30f;
            public float distanceFalloff;
            public float shadowThick;
        }

        public Settings settings = new Settings();
        public Shader shader;

        private Material material;
        private AnimeLinePass pass;

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnBeginCamera;

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            if (material != null) DestroyImmediate(material);
        }

        private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (settings == null || camera.cameraType != CameraType.Game || (camera.targetTexture != null && camera != Camera.main)) return;
            if (material == null)
            {
                var s = shader != null ? shader : GalaxyToonShaders.Find("Hidden/GalaxyToon/AnimeLines");
                if (s == null || !s.isSupported) return;
                material = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            }

            var data = camera.GetUniversalAdditionalCameraData();
            if (data == null || data.scriptableRenderer == null || data.renderType == CameraRenderType.Overlay) return; // 重ねるカメラ(UI・武器)に、線と光をもう一度掛けない
            pass ??= new AnimeLinePass();
            pass.Setup(material, settings);
            data.scriptableRenderer.EnqueuePass(pass);
        }

        private sealed class AnimeLinePass : ScriptableRenderPass
        {
            private static readonly int LineWidth = Shader.PropertyToID("_LineWidth");
            private static readonly int DepthThreshold = Shader.PropertyToID("_DepthThreshold");
            private static readonly int NormalThreshold = Shader.PropertyToID("_NormalThreshold");
            private static readonly int LineStrength = Shader.PropertyToID("_LineStrength");
            private static readonly int CreaseStrength = Shader.PropertyToID("_CreaseStrength");
            private static readonly int LineDarken = Shader.PropertyToID("_LineDarken");
            private static readonly int LineSaturate = Shader.PropertyToID("_LineSaturate");
            private static readonly int MaxDepth = Shader.PropertyToID("_MaxDepth");
            private static readonly int GlowStrength = Shader.PropertyToID("_GlowStrength");
            private static readonly int GlowRadius = Shader.PropertyToID("_GlowRadius");
            private static readonly int GlowThreshold = Shader.PropertyToID("_GlowThreshold");
            private static readonly int DistanceFalloff = Shader.PropertyToID("_DistanceFalloff");
            private static readonly int ShadowThick = Shader.PropertyToID("_ShadowThick");
            private static readonly int FinalDepth = Shader.PropertyToID("_GalaxyFinalDepth");
            private static readonly int HasFinalDepth = Shader.PropertyToID("_GalaxyHasFinalDepth");

            private sealed class FinalDepthData
            {
            }

            private Material material;
            private Settings settings;

            public AnimeLinePass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public void Setup(Material m, Settings s)
            {
                material = m;
                settings = s;
                ConfigureInput(s.lines ? ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal : ScriptableRenderPassInput.None);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (material == null || resources.isActiveTargetBackBuffer) return;

                var camera = frameData.Get<UniversalCameraData>();
                var scale = camera.cameraTargetDescriptor.height / 1080f;
                material.SetFloat(LineWidth, Mathf.Max(0.5f, settings.lineWidth * scale));
                material.SetFloat(DepthThreshold, settings.depthThreshold);
                material.SetFloat(NormalThreshold, settings.normalThreshold);
                material.SetFloat(LineStrength, settings.lineStrength);
                material.SetFloat(CreaseStrength, settings.creaseStrength);
                material.SetFloat(LineDarken, settings.lineDarken);
                material.SetFloat(LineSaturate, settings.lineSaturate);
                material.SetFloat(MaxDepth, settings.maxDepth);
                material.SetFloat(GlowStrength, settings.glowStrength);
                material.SetFloat(GlowRadius, Mathf.Max(1f, settings.glowRadius * scale));
                material.SetFloat(GlowThreshold, settings.glowThreshold);
                material.SetFloat(DistanceFalloff, settings.distanceFalloff);
                material.SetFloat(ShadowThick, settings.shadowThick);

                var source = resources.activeColorTexture;
                var desc = renderGraph.GetTextureDesc(source);
                desc.name = "GalaxyToon_AnimeLines";
                desc.clearBuffer = false;
                desc.depthBufferBits = DepthBits.None;

                if (settings.lines)
                {
                    // MSAA のカメラの深度はシェーダーで普通のテクスチャとして読めないので、そのときは深度のテクスチャ(不透明だけ)で判定する
                    var finalDepth = resources.activeDepthTexture;
                    var hasFinalDepth = finalDepth.IsValid() && renderGraph.GetTextureDesc(finalDepth).msaaSamples == MSAASamples.None;
                    material.SetFloat(HasFinalDepth, hasFinalDepth ? 1f : 0f);
                    if (hasFinalDepth)
                    {
                        using (var builder = renderGraph.AddUnsafePass<FinalDepthData>("GalaxyToon Anime Lines Final Depth", out _))
                        {
                            builder.UseTexture(finalDepth, AccessFlags.Read);
                            builder.SetGlobalTextureAfterPass(finalDepth, FinalDepth);
                            builder.AllowPassCulling(false);
                            builder.SetRenderFunc((FinalDepthData data, UnsafeGraphContext context) => { });
                        }
                    }

                    var temp = renderGraph.CreateTexture(desc);
                    using (var builder = renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, temp, material, 0), "GalaxyToon Anime Lines", true))
                    {
                        builder.UseAllGlobalTextures(true);
                    }

                    source = temp;
                }

                if (settings.glowStrength > 0.001f)
                {
                    var temp = renderGraph.CreateTexture(desc);
                    renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, temp, material, 1), "GalaxyToon Anime Diffusion");
                    source = temp;
                }

                if (!source.Equals(resources.activeColorTexture)) GalaxyScreenFeatureBase.SetScreen(renderGraph, frameData, resources.activeColorTexture, source);
            }
        }
    }
}
