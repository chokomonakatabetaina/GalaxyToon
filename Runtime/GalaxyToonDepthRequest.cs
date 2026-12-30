using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace GalaxyToon
{
    /// <summary>
    /// 深度テクスチャを読む機能(深度リム・奥ほど暗く・接地影・屈折)を使うマテリアルがあるとき、URP に深度を先に用意させる。
    /// URP Asset の Depth Texture だけでは、深度は不透明の物(新しく作った Renderer では半透明の物)を描いた後に写されるので、描いている途中では読めない。
    /// Depth Texture がオフのカメラには何もしない。
    /// </summary>
    internal static class GalaxyToonDepthRequest
    {
        private static readonly RequestPass pass = new RequestPass();
        private static Shader toon;
        private static bool beforeOpaques, beforeTransparents;
        private static float nextScan;

        #if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        #endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            nextScan = 0f;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => nextScan = 0f;

        /// <summary>このマテリアルが要る深度を頼む(GalaxyToonMaterial.Apply が呼ぶので、機能をオンにした直後から効く)。</summary>
        public static void Add(Material material)
        {
            beforeOpaques |= material.IsKeywordEnabled("_DEPTH_RIM") || material.IsKeywordEnabled("_CREVICE_AO") || material.IsKeywordEnabled("_CONTACT_SHADOW");
            beforeTransparents |= material.IsKeywordEnabled("_REFRACTION");
        }

        // shortcut: 1 秒ごとに読み込まれている全マテリアルを見る(2000 個で 1.5ms)。それが重い規模なら、Renderer を登録する形に替える
        private static void Scan()
        {
            float now = Time.realtimeSinceStartup;
            if (now < nextScan) return;
            nextScan = now + 1f;
            beforeOpaques = beforeTransparents = false;
            if (toon == null) toon = Shader.Find("GalaxyShader/Toon");
            if (toon == null) return;
            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
                if (material.shader == toon) Add(material);
        }

        private static void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection) return;
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset)) return;
            bool hasData = camera.TryGetComponent(out UniversalAdditionalCameraData data);
            if (hasData ? !data.requiresDepthTexture || data.renderType == CameraRenderType.Overlay : !asset.supportsCameraDepthTexture) return;
            Scan();
            if (!beforeOpaques && !beforeTransparents) return;
            pass.renderPassEvent = beforeOpaques ? RenderPassEvent.AfterRenderingPrePasses : RenderPassEvent.BeforeRenderingTransparents; // 250 だと 17.5 の Depth Priming で深度が写されない(AfterGBuffer はディファードだけ)
            (hasData ? data.scriptableRenderer : asset.scriptableRenderer)?.EnqueuePass(pass);
        }

        /// <summary>何も描かない。深度が要ることだけを URP に伝える。</summary>
        private sealed class RequestPass : ScriptableRenderPass
        {
            public RequestPass() => ConfigureInput(ScriptableRenderPassInput.Depth);
            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData) { }
        }
    }
}
