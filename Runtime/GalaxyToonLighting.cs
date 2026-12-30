using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace GalaxyToon
{
    /// <summary>ライトの組み(平行光源・GalaxyToon の光・逆光・環境光・影の薄さ・明るさの上限)を JSON にして、別のシーンで組み立て直す。</summary>
    [Serializable]
    public sealed class GalaxyToonLighting
    {
        public const string KindName = "galaxyToonLighting";

        public string kind = KindName;
        public int version = 1;
        public string name;
        public GalaxyToonVrmData.SceneData scene;

        public string ToJson() => JsonUtility.ToJson(this, true);

        public static GalaxyToonLighting FromJson(string json)
        {
            // kind が書いてある JSON だけを読む(ほかの JSON を選んでも、空の光を組み立てて場面を暗くしない)。壊れた JSON は例外にせず null
            if (string.IsNullOrEmpty(json) || !json.Contains("\"" + KindName + "\"")) return null;
            GalaxyToonLighting lighting;
            try { lighting = JsonUtility.FromJson<GalaxyToonLighting>(json); }
            catch (System.ArgumentException) { return null; }
            return lighting != null && lighting.kind == KindName && lighting.scene != null ? lighting : null;
        }

        /// <summary>いまのシーンの光を読む(有効な平行光源・GalaxyToon の光と逆光・環境光)。</summary>
        public static GalaxyToonLighting Capture(string name)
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

            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(l => l.type == LightType.Directional && l.isActiveAndEnabled && l.intensity > 0f)
                .OrderByDescending(l => l == RenderSettings.sun).ThenByDescending(l => l.intensity);
            foreach (var light in lights)
                scene.lights.Add(new GalaxyToonVrmData.LightData { name = light.name, rotation = light.transform.rotation, color = light.color, intensity = light.intensity, shadows = (int)light.shadows, shadowStrength = light.shadowStrength });
            var sun = RenderSettings.sun;
            if (sun != null)
            {
                scene.hasSun = true;
                scene.sunRotation = sun.transform.rotation;
                scene.sunColor = sun.color;
                scene.sunIntensity = sun.intensity;
            }

            return new GalaxyToonLighting { name = name, scene = scene };
        }

        /// <summary>ライトの組みを作る(parent の下)。最初の平行光源がメインライト(RenderSettings.sun)。</summary>
        public GameObject Build(Transform parent = null)
        {
            var root = new GameObject(string.IsNullOrEmpty(name) ? "GalaxyToon Lighting" : "GalaxyToon Lighting " + name);
            if (parent != null) root.transform.SetParent(parent, false);
            Light main = null;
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
                if (main == null) main = light;
            }

            if (main == null && scene.hasSun)
            {
                main = new GameObject("Sun").AddComponent<Light>();
                main.transform.SetParent(root.transform, false);
                main.type = LightType.Directional;
                main.transform.rotation = scene.sunRotation;
                main.color = scene.sunColor;
                main.intensity = scene.sunIntensity;
                main.shadows = LightShadows.Soft;
            }

            if (main != null) RenderSettings.sun = main;

            var toonDir = new Vector3(scene.toonLightDir.x, scene.toonLightDir.y, scene.toonLightDir.z);
            if (toonDir.sqrMagnitude > 1e-6f)
            {
                var toon = new GameObject("GalaxyToon Light").AddComponent<GalaxyToonLight>();
                toon.transform.SetParent(root.transform, false);
                toon.transform.rotation = Quaternion.LookRotation(-toonDir.normalized);
                toon.color = new Color(scene.toonLightColor.x, scene.toonLightColor.y, scene.toonLightColor.z, 1f);
                toon.intensity = 1f;
                toon.night = scene.night;
                toon.enabled = false;
                toon.enabled = true;
            }

            var look = root.AddComponent<GalaxyToonSceneLook>();
            look.ambientMode = (AmbientMode)scene.ambientMode;
            look.ambientLight = scene.ambientLight;
            look.ambientIntensity = scene.ambientIntensity;
            look.ambientProbe = scene.ambientProbe;
            look.backLightDir = scene.backLightDir;
            look.backLightColor = scene.backLightColor;
            look.shadeFade = scene.shadeFade;
            look.lightLevel = scene.lightLevel;
            look.lightCeilingOff = scene.lightCeilingOff > 0.5f;
            look.cameraPostProcessing = false;
            look.enabled = false;
            look.enabled = true;
            return root;
        }
    }
}
