using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GalaxyToon
{
    /// <summary>
    /// <see cref="GalaxyToonVolume"/> の値を、カメラごとにシェーダーのグローバル値(_GalaxyVolumeA・_GalaxyVolumeB)へ入れる。描くパスは足さない。
    /// </summary>
    public sealed class GalaxyToonVolumeFeature : ScriptableRendererFeature
    {
        private static readonly int VolumeAId = Shader.PropertyToID("_GalaxyVolumeA");
        private static readonly int VolumeBId = Shader.PropertyToID("_GalaxyVolumeB");
        private static readonly int VolumeCId = Shader.PropertyToID("_GalaxyVolumeC");
        private static readonly int VolumeDId = Shader.PropertyToID("_GalaxyVolumeD");

        public override void Create()
        {
            // 止めた(非アクティブの)機能は値を入れ直さないので、毎フレームの始めに「何もしない」に戻す
            RenderPipelineManager.beginContextRendering -= ResetGlobals;
            RenderPipelineManager.beginContextRendering += ResetGlobals;
        }

        private static void ResetGlobals(ScriptableRenderContext context, System.Collections.Generic.List<Camera> cameras)
        {
            ClearGlobals();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData.camera;
            var stack = camera != null && camera.TryGetComponent<UniversalAdditionalCameraData>(out var data) && data.volumeStack != null ? data.volumeStack : VolumeManager.instance.stack;
            var v = stack?.GetComponent<GalaxyToonVolume>();
            if (v == null || !v.active)
            {
                ClearGlobals();
                return;
            }

            Color tint = v.shadowTint.value.linear; // シェーダーはリニアで計算する
            Shader.SetGlobalVector(VolumeAId, new Vector4(v.rim.value - 1f, v.shadowDarken.value, v.saturation.value, v.brightness.value));
            Shader.SetGlobalVector(VolumeBId, new Vector4(tint.r - 1f, tint.g - 1f, tint.b - 1f, v.outlineWidth.value - 1f));
            Color lit = v.litTint.value.linear, rim = v.rimTint.value.linear;
            Shader.SetGlobalVector(VolumeCId, new Vector4(lit.r - 1f, lit.g - 1f, lit.b - 1f, v.night.value));
            Shader.SetGlobalVector(VolumeDId, new Vector4(rim.r - 1f, rim.g - 1f, rim.b - 1f, 0f));
        }

        private static void ClearGlobals()
        {
            Shader.SetGlobalVector(VolumeAId, Vector4.zero);
            Shader.SetGlobalVector(VolumeBId, Vector4.zero);
            Shader.SetGlobalVector(VolumeCId, Vector4.zero);
            Shader.SetGlobalVector(VolumeDId, Vector4.zero);
        }

        protected override void Dispose(bool disposing)
        {
            ClearGlobals();
        }
    }
}
