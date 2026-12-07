using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GalaxyToon
{
    /// <summary>時間帯のプリセット(<see cref="GalaxyToonVolume.ApplyPreset"/>)</summary>
    public enum GalaxyToonTimeOfDay { Default, Sunrise, Day, Sunset, Night, Rainy }

    /// <summary>
    /// Volume で、GalaxyToon のキャラ全体のリム・影・色・輪郭線をまとめて調整する(場面・時間帯ごとに Volume を置いて切り替える)。
    /// 値をシェーダーへ渡すのは <see cref="GalaxyToonVolumeFeature"/>(レンダラーに足す)。マテリアルの「Volume の調整を受ける」をオフにした所は変えない。
    /// </summary>
    [Serializable]
    [VolumeComponentMenu("GalaxyToon/Galaxy Toon")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    public sealed class GalaxyToonVolume : VolumeComponent
    {
        [Tooltip("リムの強さの倍率")]
        public ClampedFloatParameter rim = new ClampedFloatParameter(1f, 0f, 3f);

        [Tooltip("リムに掛ける色(白でそのまま)")]
        public ColorParameter rimTint = new ColorParameter(Color.white, false, false, true);

        [Tooltip("光の当たる側に掛ける色(白でそのまま)")]
        public ColorParameter litTint = new ColorParameter(Color.white, false, false, true);

        [Tooltip("影の側をさらに暗くする量")]
        public ClampedFloatParameter shadowDarken = new ClampedFloatParameter(0f, 0f, 1f);

        [Tooltip("影の側に掛ける色(白でそのまま)")]
        public ColorParameter shadowTint = new ColorParameter(Color.white, false, false, true);

        [Tooltip("夜のランプの量(マテリアルの「ランプの上半分を昼・下半分を夜にする」がオンの所)")]
        public ClampedFloatParameter night = new ClampedFloatParameter(0f, 0f, 1f);

        [Tooltip("彩度(-1 で灰色、+1 で 2 倍)")]
        public ClampedFloatParameter saturation = new ClampedFloatParameter(0f, -1f, 1f);

        [Tooltip("明るさ(-1〜+1。倍率 - 1)")]
        public ClampedFloatParameter brightness = new ClampedFloatParameter(0f, -1f, 1f);

        [Tooltip("輪郭線の太さの倍率")]
        public ClampedFloatParameter outlineWidth = new ClampedFloatParameter(1f, 0f, 3f);

        /// <summary>時間帯に合わせた光・影・リムの色をまとめて入れる(輪郭線の太さは変えない)。</summary>
        public void ApplyPreset(GalaxyToonTimeOfDay preset)
        {
            switch (preset)
            {
                case GalaxyToonTimeOfDay.Sunrise: Set(1f, new Color(1f, 0.85f, 0.75f), new Color(1f, 0.93f, 0.86f), 0f, new Color(0.86f, 0.8f, 1f), 0f, -0.05f, 0f); break;
                case GalaxyToonTimeOfDay.Day: Set(1f, Color.white, new Color(1f, 1f, 0.97f), 0f, new Color(0.9f, 0.95f, 1f), 0f, 0.05f, 0.03f); break;
                case GalaxyToonTimeOfDay.Sunset: Set(1.3f, new Color(1f, 0.66f, 0.42f), new Color(1f, 0.86f, 0.7f), 0f, new Color(0.97f, 0.93f, 0.97f), 0.3f, 0.05f, -0.05f); break;
                case GalaxyToonTimeOfDay.Night: Set(0.8f, new Color(0.62f, 0.75f, 1f), new Color(0.65f, 0.72f, 1f), 0.1f, new Color(0.55f, 0.6f, 0.88f), 1f, -0.2f, -0.3f); break;
                case GalaxyToonTimeOfDay.Rainy: Set(0.6f, new Color(0.85f, 0.9f, 1f), new Color(0.85f, 0.88f, 0.92f), 0.1f, new Color(0.82f, 0.86f, 0.95f), 0.2f, -0.35f, -0.15f); break;
                default: Set(1f, Color.white, Color.white, 0f, Color.white, 0f, 0f, 0f); break;
            }
        }

        private void Set(float rimValue, Color rimColor, Color lit, float darken, Color shadow, float nightValue, float sat, float bright)
        {
            rim.Override(rimValue);
            rimTint.Override(rimColor);
            litTint.Override(lit);
            shadowDarken.Override(darken);
            shadowTint.Override(shadow);
            night.Override(nightValue);
            saturation.Override(sat);
            brightness.Override(bright);
        }
    }
}
