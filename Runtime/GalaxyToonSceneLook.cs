using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GalaxyToon
{
    /// <summary>書き出したときの環境光と逆光をシーンに入れる。外すと元に戻す。いくつもあるときは、最後にオンにした物を使う。</summary>
    [ExecuteAlways]
    [AddComponentMenu("GalaxyToon/Galaxy Toon Scene Look")]
    public sealed class GalaxyToonSceneLook : MonoBehaviour
    {
        public AmbientMode ambientMode = AmbientMode.Flat;
        public Color ambientLight = Color.gray;
        public float ambientIntensity = 1f;
        [Tooltip("環境光の球面調和(27 個)。空ならシーンのまま")]
        public float[] ambientProbe;
        public Vector3 backLightDir;
        public Color backLightColor = Color.clear;
        [Tooltip("影の色の薄さ(0=マテリアルのまま 1=影なし)")]
        [Range(0f, 1f)] public float shadeFade;
        [Tooltip("セルルックの光の色をそろえる先の明るさ(0=そろえない)")]
        public float lightLevel;
        [Tooltip("明るさの上限を外す")]
        public bool lightCeilingOff;
        [Tooltip("メインカメラの画面効果(ポストプロセス)をオンにする")]
        public bool cameraPostProcessing = true;

        private static readonly int BackLightDirId = Shader.PropertyToID("_GalaxyBackLightDir");
        private static readonly int BackLightColorId = Shader.PropertyToID("_GalaxyBackLightColor");
        private static readonly int ShadeFadeId = Shader.PropertyToID("_GalaxyShadeFade");
        private static readonly int LightLevelId = Shader.PropertyToID("_GalaxyLightLevel");
        private static readonly int LightCeilingOffId = Shader.PropertyToID("_GalaxyLightCeilingOff");
        // 元の値は 1 組だけ持つ(それぞれが覚えると、入れ替えたときに、ほかの物が入れた値を「元の値」と取り違える)
        private static readonly List<GalaxyToonSceneLook> active = new List<GalaxyToonSceneLook>();
        private static AmbientMode savedMode;
        private static Color savedLight;
        private static float savedIntensity;
        private static SphericalHarmonicsL2 savedProbe;
        private static UnityEngine.Rendering.Universal.UniversalAdditionalCameraData cameraData;
        private static bool savedPost;

        private void OnEnable()
        {
            if (active.Count > 0) Restore();
            Save();
            active.Add(this);
            Apply();
        }

        private void OnValidate()
        {
            if (active.Count > 0 && active[active.Count - 1] == this) Apply();
        }

        private static void Save()
        {
            savedMode = RenderSettings.ambientMode;
            savedLight = RenderSettings.ambientLight;
            savedIntensity = RenderSettings.ambientIntensity;
            savedProbe = RenderSettings.ambientProbe;
            var camera = Camera.main;
            cameraData = camera != null ? camera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
            if (cameraData != null) savedPost = cameraData.renderPostProcessing;
        }

        private void Apply()
        {
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.ambientIntensity = ambientIntensity;
            if (ambientProbe != null && ambientProbe.Length == 27)
            {
                var probe = new SphericalHarmonicsL2();
                for (var c = 0; c < 3; c++)
                    for (var i = 0; i < 9; i++) probe[c, i] = ambientProbe[c * 9 + i];
                RenderSettings.ambientProbe = probe;
            }

            if (cameraData != null && cameraPostProcessing) cameraData.renderPostProcessing = true;
            Shader.SetGlobalVector(BackLightDirId, backLightDir);
            Shader.SetGlobalColor(BackLightColorId, backLightColor);
            Shader.SetGlobalFloat(ShadeFadeId, shadeFade);
            Shader.SetGlobalFloat(LightLevelId, lightLevel);
            Shader.SetGlobalFloat(LightCeilingOffId, lightCeilingOff ? 1f : 0f);
        }

        private void OnDisable()
        {
            active.Remove(this);
            Restore();
            if (active.Count > 0) active[active.Count - 1].Apply();
        }

        private static void Restore()
        {
            RenderSettings.ambientMode = savedMode;
            RenderSettings.ambientLight = savedLight;
            RenderSettings.ambientIntensity = savedIntensity;
            RenderSettings.ambientProbe = savedProbe;
            if (cameraData != null) cameraData.renderPostProcessing = savedPost;
            Shader.SetGlobalColor(BackLightColorId, Color.clear);
            Shader.SetGlobalFloat(ShadeFadeId, 0f);
            Shader.SetGlobalFloat(LightLevelId, 0f);
            Shader.SetGlobalFloat(LightCeilingOffId, 0f);
        }

        #if UNITY_EDITOR
        // シーンには元の値を保存する(入れた値のまま保存すると、開き直したときにそれを「元の値」と覚えて、外しても戻らない)
        [UnityEditor.InitializeOnLoadMethod]
        private static void KeepOriginalInSavedScene()
        {
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += (scene, path) => { if (active.Count > 0) Restore(); };
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved += scene => { if (active.Count > 0) active[active.Count - 1].Apply(); };
        }
        #endif
    }
}
