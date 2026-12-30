using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GalaxyToon
{
    /// <summary>GalaxyShader/Toon のマテリアルの値（見出し・プリセット・キーワードとパスの合わせ方）。Inspector とビルドしたアプリの両方で使う。</summary>
    public static class GalaxyToonMaterial
    {
        // 見出し → 中の項目(並び順)。どこにも入っていない項目は「その他」に出す
        public static readonly (string title, string[] props)[] Sections =
        {
            ("基本(色・立体感)", new[] { "_BaseMap", "_BaseColor", "_BumpMap", "_BumpScale", "_Bump2Map", "_Bump2Scale", "_Bump2Emboss", "_BumpShadeStrength", "_BackFaceColor", "_BackFaceShade", "_OcclusionMap", "_OcclusionStrength", "_CreviceAO", "_CreviceStrength", "_CreviceRadius", "_LiteMode" }),
            ("色調補正", new[] { "_HueShift", "_Saturation", "_Brightness", "_Gamma" }),
            ("金属・つや・映り込み", new[] { "_Metallic", "_Smoothness", "_MetallicGlossMap", "_ReflectionStrength", "_ReflectionSteps", "_ClearCoat", "_ClearCoatSmoothness", "_VelvetColor", "_VelvetPower" }),
            ("ラメ・屈折 (宝石・ガラス)", new[] { "_GlitterTint", "_GlitterMask", "_GlitterScale", "_GlitterSize", "_GlitterDensity", "_GlitterSharpness", "_GlitterShadeMask", "_RefractionStrength", "_RefractionDispersion" }),
            ("近づくほど現れる細部 (肌・布・髪・瞳)", new[] { "_MicroKind", "_MicroStrength", "_MicroScale", "_MicroWeave", "_MicroDepth", "_MicroPrints", "_MicroUvMeters" }),
            ("トライプラナー (UV なしで貼る)", new[] { "_UseTriplanar", "_TriplanarScale", "_TriplanarBlend" }),
            ("ライト", new[] { "_LightSource", "_LightFloor", "_LightCeilingOn", "_LightCeiling", "_LightGray", "_AmbientStrength", "_AdditionalLightStrength", "_FillLightColor", "_BakedSteps" }),
            ("影", new[] { "_Shade1Tint", "_Shade1Edge", "_Shade1Soft", "_DiffuseRoundness", "_Shade2Tint", "_Shade2Edge", "_Shade2Soft", "_Shade3Tint", "_Shade3Edge", "_Shade3Soft", "_ShadeAmountMap", "_ShadeMap", "_ShadowBiasMask", "_ShadowBiasStrength", "_ShadowRampTex", "_ShadowRampRows", "_ShadowRampRow", "_RampIdMap", "_CastShadowAmount", "_SkirtShadowReceive", "_ShadowTerminatorFade", "_EdgeSmooth", "_ShadowPattern", "_ShadowPatternColor", "_ShadowPatternDensity", "_ShadowPatternWidth", "_MangaStyle", "_MangaSpacing", "_MangaAngle", "_MangaWidth" }),
            ("アニメ塗り (日本のアニメ調)", new[] { "_IllustrationMode", "_IllustrationCut", "_IllustrationDepth", "_IllustrationLight", "_AnimeMode", "_AnimeHardness", "_AnimeShadowHue", "_AnimeShadowSat", "_AnimeShadowValue", "_AnimeEdgeColor", "_AnimeEdgeWidth", "_AnimeFlatLight", "_AnimeFlatNormal", "_AnimeFlatTexture", "_AnimeFlatMip", "_AnimeNoGloss" }),
            ("SSS (肌・薄肉の血色と透け)", new[] { "_UseSss", "_SssColor", "_SssEdgeWidth", "_SssShadowBleed", "_SssTranslucency", "_SssDistortion", "_SssPower", "_SssFrontScatter", "_ThicknessMap" }),
            ("顔", new[] { "_FaceShading", "_FaceSphere", "_FaceCylinder", "_UseFaceSdf", "_FaceSdfTex", "_FaceSdfPitch", "_FaceSdfIgnoreShadow" }),
            ("瞳 (奥行き・ハイライト・うるうる・きらめき)", new[] { "_UseEye", "_EyeRect1", "_EyeRect2", "_EyeParallax", "_EyeCornea", "_EyeCorneaReflect", "_EyeCorneaSize", "_EyeOffset", "_EyeLimit", "_EyeHighlightColor", "_EyeHighlightPos", "_EyeHighlightSize", "_EyeWet", "_EyeSparkleColor", "_EyeSparkleScale", "_EyeSparkleSpeed", "_EyeSparkleOrbit", "_EyeIrisRadius", "_EyeLidShadowColor", "_EyeLidShadowWidth", "_EyeLidShadowSoft", "_EyeCausticColor", "_EyeCausticSize" }),
            ("頬染め (照れ)", new[] { "_BlushAmount", "_BlushColor", "_BlushUV", "_BlushSize", "_BlushSoft", "_BlushLines", "_FaceGloom", "_FaceGloomColor", "_FaceGloomTop", "_FaceGloomBottom" }),
            ("毛先のグラデーション", new[] { "_TipColor", "_TipAxis", "_TipStart", "_TipEnd" }),
            ("髪の揺れ", new[] { "_HairSway" }),
            ("髪の影 (前髪の影を顔に落とす)", new[] { "_HairShadowCast", "_HairShadowReceive", "_HairShadowDistance", "_HairShadowBias", "_HairShadowSoftness" }),
            ("ストッキング・薄布の透け (シアー素材)", new[] { "_UseSheer", "_SheerAmount", "_SheerSkinColor", "_SheerPower", "_SheerSheen", "_SheerMask" }),
            ("網タイツの食い込み", new[] { "_UseNetDent", "_NetSource", "_NetThreshold", "_NetDentMask", "_NetDentWidth", "_NetDentStrength", "_NetDentShadow", "_NetDentColor", "_NetDentHighlight" }),
            ("ハイライト・マットキャップ", new[] { "_SpecularColor", "_SpecularSize", "_SpecularSoft", "_SpecularMask", "_SpecularShadowMask", "_SpecularRampTex", "_MatCapTex", "_MatCapColor", "_MatCapShadeMask", "_MatCap2Tex", "_MatCap2Color", "_MatCap2Blend", "_MatCap2Mask", "_MatCap2ShadowMask" }),
            ("異方性ハイライト (髪の天使の輪)", new[] { "_AnisoColor", "_AnisoDirection", "_AnisoShift", "_AnisoSharpness", "_AnisoBorder", "_AnisoBlur", "_AnisoSoftLobe", "_AnisoShadowMask", "_AnisoJitterStrength", "_AnisoJitterScale", "_Aniso2Color", "_Aniso2Shift", "_Aniso2Sharpness", "_AnisoUseRamp", "_RingMode", "_RingTex", "_RingOffset", "_RingViewShift", "_RingBandThickness", "_RingBandBlurTop", "_RingBandBlurBottom", "_RingBandShift", "_RingBandDensity", "_RingBandSway", "_RingBandStyle", "_RingBandGap", "_RingBandTip", "_RingBandIrregular", "_RingBandArch", "_RingBandAngle", "_RingBandLightFollow", "_RingBandShadowKeep", "_RingBandSideFade", "_RingBandViewFollow", "_RingBandHeadLock", "_RingBandStrand", "_RingBandNormal", "_RingBandBaseMix", "_RingBandBlend", "_RingBandVertical", "_RingBandTopColor", "_RingBandBottomColor", "_RingBandHorizontal", "_RingBandLeftColor", "_RingBandMidColor", "_RingBandRightColor", "_RingBandOffset", "_RingBandMask", "_RingBandMaskChannel", "_RingBandMaskUV", "_RingBandMaskInvert", "_HairMapOn", "_HairMap", "_HairMapNeutral", "_HairMapStrength", "_HairMapStrandColor" }),
            ("逆光ライト", new[] { "_BackLightTint", "_BackLightEdge", "_BackLightSoft", "_BackLightFocus", "_BackLightViewMix", "_BackLightAlbedoMix" }),
            ("リムライト", new[] { "_RimColor", "_RimEdge", "_RimSoft", "_RimFalloff", "_RimShadeFade", "_RimLightAlign", "_RimOppositeColor", "_RimScreenDir", "_DepthRim", "_RimDepthWidth", "_RimDepthThreshold", "_EdgeMask" }),
            ("発光", new[] { "_EmissionMap", "_EmissionColor", "_EmissionAnimate", "_EmissionScroll", "_EmissionFlicker", "_Emission2Map", "_Emission2Color", "_Emission2Animate", "_Emission2Scroll", "_Emission2Blink" }),
            ("レイヤー1", LayerProps(1)),
            ("レイヤー2", LayerProps(2)),
            ("レイヤー3", LayerProps(3)),
            ("濡れ・汗・液体・汚れ", new[] { "_UseFx", "_FxMask", "_WetAmount", "_WetReceive", "_WetDarken", "_WetGloss", "_WetSoak", "_WetShrink", "_HairWet", "_HairWetClumps", "_SweatAmount", "_SweatReceive", "_SweatScale", "_SweatSize", "_SweatFlow", "_LiquidAmount", "_LiquidReceive", "_LiquidColor", "_LiquidScale", "_LiquidFlow", "_LiquidGloss", "_LiquidViscosity", "_LiquidFlowDir", "_FoamAmount", "_FoamReceive", "_FoamColor", "_FoamScale", "_FoamSize", "_FoamFlow", "_FoamPop", "_FoamMerge", "_RainAmount", "_RainReceive", "_RainRipples", "_RainFlowAmount", "_RainSplash", "_RainScale", "_RainSpeed", "_DirtAmount", "_DirtReceive", "_DirtColor", "_DirtScale", "_ScratchAmount", "_ScratchColor", "_ScratchScale", "_RustAmount", "_RustColor", "_RustScale", "_FxNoiseUV", "_FxBump" }),
            ("輪郭線", new[] { "_OutlineWidth", "_OutlineColor", "_OutlineTexBlend", "_OutlineColorTrace", "_OutlineZOffset", "_OutlineLit", "_OutlineGlowColor", "_OutlineGlowFlow", "_OutlineGlowScale", "_OutlineGlowSpeed", "_OutlineNearClamp", "_AnimeOutlinePixel", "_OutlineCenterBoost", "_OutlineCenterRadius", "_OutlineFovKeep", "_OutlineBoil", "_OutlineBoilFps", "_OutlineThicknessMap", "_OutlineVertexColor", "_OutlineSmoothNormal" }),
            ("トゥーンの強化 (光・影・リム・マットキャップ・遠近)", new[] { "_LightNormalize", "_LightSoftLimit", "_AmbientHeadSplit", "_ShadowAmbientTint", "_ShadowAmbientLift", "_ReceiveShadowOffset", "_AddLightIgnoreNormal", "_AddLightBorder", "_AddLightMax", "_AddLightMono", "_RimDarkTint", "_RimShadePower", "_RimDarkEdge", "_RimDarkSoft", "_RimDepthSoft", "_MatCapViewFix", "_MatCapNoRoll", "_MatCapMask", "_IridescenceStrength", "_IridescenceScale", "_IridescenceShift", "_ZOffsetCm", "_ZOffsetMask", "_PerspectiveRemoval", "_DitherAlpha", "_RampDayNight", "_RampNightAmount", "_AnisoCenterShape", "_SpecularAA", "_TexLineKeep", "_EmissionHueSpeed", "_EmissionViewColor", "_VertexColorShadow", "_VertexColorBias", "_ShadowNormalOn", "_OutlineVertexDepth", "_OutlineVertexAlpha", "_OutlineLightWidth", "_OutlineFadeStart", "_OutlineFadeEnd", "_ContactShadow", "_ContactShadowStrength", "_ContactShadowLength", "_SelfShadowStrength", "_SelfShadowLength", "_SelfShadowThickness", "_StarryStrength", "_StarryMask", "_StarryColor", "_StarryNebula", "_StarryScale", "_StarryParallax", "_NoseLineMask", "_NoseLineColor", "_NoseLineSide", "_UseIlm", "_IlmTex", "_IlmShadowBias", "_IlmLut", "_AudioBand", "_AudioEmission", "_AudioRim", "_AudioOutline", "_VolumeReceive" }),
            ("ふくらむ・脚に押される布", new[] { "_Inflate", "_InflateAmount", "_InflateMask", "_InflateCenter", "_InflateRound", "_LegPush" }),
            ("触れるとへこむ", new[] { "_SoftTouch", "_Softness", "_SoftMask", "_SoftDepth", "_SoftSpread", "_SoftBulge", "_SoftBlush", "_SoftShadow" }),
            ("カメラが近いと透ける", new[] { "_UseNearFade", "_NearFadeStart", "_NearFadeEnd" }),
            ("ディゾルブ (消える演出)", new[] { "_UseDissolve", "_DissolveAmount", "_DissolveMode", "_DissolveDirection", "_DissolveStart", "_DissolveNoise", "_DissolveNoiseScale", "_DissolveNoiseAmount", "_DissolveInvert", "_DissolveWorld", "_DissolveEdgeWidth", "_DissolveEdgeColor" }),
            ("ステンシル (瞳を髪に透かす など)", new[] { "_StencilRef", "_StencilComp", "_StencilPass", "_StencilFail", "_StencilZFail", "_StencilReadMask", "_StencilWriteMask" }),
        };

        private static string[] LayerProps(int i) => new[] { $"_Layer{i}Tex", $"_Layer{i}Color", $"_Layer{i}Blend", $"_Layer{i}Animate", $"_Layer{i}Scroll", $"_Layer{i}Fade", $"_Layer{i}Blink", $"_Layer{i}BlinkPhase", $"_Layer{i}Unlit", $"_Layer{i}Mask" };

        /// <summary>見出しの機能が今効いているか(キーワードやパスで判定)。</summary>
        public static bool SectionInUse(Material m, string title)
        {
            bool Kw(params string[] k) { foreach (string x in k) if (m.IsKeywordEnabled(x)) return true; return false; }
            if (title.StartsWith("色調補正")) return Kw("_COLORADJUST");
            if (title.StartsWith("金属")) return Kw("_GLOSSY");
            if (title.StartsWith("トライプラナー")) return Kw("_TRIPLANAR");
            if (title.StartsWith("近づくほど")) return Kw("_MICRO");
            if (title.StartsWith("ラメ")) return Kw("_GLITTER", "_REFRACTION");
            if (title.StartsWith("瞳")) return Kw("_EYE");
            if (title.StartsWith("SSS")) return Kw("_SSS");
            if (title.StartsWith("ストッキング")) return Kw("_SHEER");
            if (title.StartsWith("髪の影")) return Kw("_HAIR_SHADOW") || m.GetFloat("_HairShadowCast") > 0.5f;
            if (title.StartsWith("網タイツ")) return Kw("_NET_DENT");
            if (title.StartsWith("カメラが近い")) return Kw("_NEAR_FADE");
            if (title.StartsWith("アニメ塗り")) return Kw("_ANIME") || (m.HasProperty("_IllustrationMode") && m.GetFloat("_IllustrationMode") > 0.5f);
            if (title.StartsWith("顔")) return Kw("_FACE", "_FACE_SDF");
            if (title.StartsWith("ふくらむ")) return m.GetFloat("_Inflate") > 0.5f || m.GetFloat("_LegPush") > 0.5f;
            if (title.StartsWith("触れる")) return m.GetFloat("_SoftTouch") > 0.5f;
            if (title.StartsWith("髪の揺れ")) return m.GetFloat("_HairSway") > 0f;
            if (title.StartsWith("毛先")) return m.GetColor("_TipColor").a > 0f;
            if (title.StartsWith("ハイライト")) return Kw("_SPECULAR", "_MATCAP", "_MATCAP2");
            if (title.StartsWith("異方性")) return Kw("_ANISOTROPY");
            if (title.StartsWith("リムライト")) return Kw("_RIMLIGHT");
            if (title.StartsWith("逆光")) return Kw("_BACKLIGHT");
            if (title.StartsWith("発光")) return Kw("_EMISSION");
            if (title.StartsWith("レイヤー")) return Kw("_LAYER" + title.Substring("レイヤー".Length, 1));
            if (title.StartsWith("濡れ")) return Kw("_GALAXY_FX");
            if (title.StartsWith("輪郭線")) return m.GetShaderPassEnabled("SRPDefaultUnlit") && m.GetFloat("_OutlineWidth") > 0f;
            if (title.StartsWith("ディゾルブ")) return Kw("_DISSOLVE");
            if (title.StartsWith("ステンシル")) return m.GetFloat("_StencilComp") != (float)CompareFunction.Always || m.GetFloat("_StencilPass") != (float)StencilOp.Keep;
            if (title.StartsWith("影")) return Kw("_SHADOW2ND", "_SHADOW3RD", "_SHADOW_RAMP");
            if (title.StartsWith("基本")) return m.GetTexture("_BaseMap") != null || Kw("_NORMALMAP", "_NORMALMAP2");
            return false;
        }

        public sealed class Preset
        {
            public string Name, Tooltip;
            public (string, float)[] Floats;
            public (string, Color)[] Colors;
            public bool Environment;
            public void Apply(Material m)
            {
                if (!Environment) // キャラ: キャラ専用ライト・環境光なし・金属なし(背景プリセットの後に押しても戻る)
                    foreach (var (n, v) in new[] { ("_LightSource", 0f), ("_AmbientStrength", 0f), ("_AdditionalLightStrength", 0f), ("_CastShadowAmount", 0f), ("_Metallic", 0f), ("_Smoothness", 0f) }) m.SetFloat(n, v);
                foreach (var (n, v) in Floats) m.SetFloat(n, v);
                foreach (var (n, c) in Colors) m.SetColor(n, c);
            }
        }

        public static readonly Preset[] Presets =
        {
            new Preset { Name = "肌", Tooltip = "やわらかい1段影(赤み)、弱いリム、細い輪郭線。",
                Floats = new[] { ("_Shade1Edge", 0.5f), ("_Shade1Soft", 0.12f), ("_FaceShading", 0f), ("_OutlineWidth", 0.06f), ("_OutlineTexBlend", 0.7f), ("_RimFalloff", 4f), ("_SpecularSize", 0.05f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.97f, 0.82f, 0.8f, 1f)), ("_Shade2Tint", new Color(0.9f, 0.7f, 0.7f, 0f)), ("_RimColor", new Color(1f, 0.95f, 0.9f, 0.15f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Name = "顔", Tooltip = "肌と同じ色で、顔の細かい影を消す(顔の陰影を平らに 0.8)。キャラに GalaxyToonFace を付けると首の向きに追従します。",
                Floats = new[] { ("_Shade1Edge", 0.45f), ("_Shade1Soft", 0.1f), ("_FaceShading", 0.8f), ("_OutlineWidth", 0.04f), ("_OutlineTexBlend", 0.7f), ("_RimFalloff", 5f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.97f, 0.84f, 0.82f, 1f)), ("_Shade2Tint", new Color(0.9f, 0.7f, 0.7f, 0f)), ("_RimColor", new Color(1f, 0.95f, 0.9f, 0.1f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Name = "髪", Tooltip = "くっきりした2段影、毛の流れに沿う天使の輪、細いリム、輪郭線。輪が縦に出るときは「異方性ハイライトの向き」を切り替えます。前髪を透かすときはメニュー「Tools/GalaxyToon/前髪を透過する」でキャラに付けます。",
                Floats = new[] { ("_Shade1Edge", 0.5f), ("_Shade1Soft", 0.05f), ("_Shade2Edge", 0.3f), ("_Shade2Soft", 0.05f), ("_FaceShading", 0f), ("_OutlineWidth", 0.08f), ("_OutlineTexBlend", 0.6f), ("_AnisoDirection", 1f), ("_AnisoSharpness", 160f), ("_AnisoShift", 0.25f), ("_AnisoBorder", 0.5f), ("_AnisoBlur", 0.05f), ("_AnisoShadowMask", 0.7f), ("_AnisoJitterStrength", 0.1f), ("_AnisoJitterScale", 40f), ("_RimFalloff", 3.5f), ("_RimEdge", 0.6f), ("_RimSoft", 0.1f), ("_RimShadeFade", 0.25f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.8f, 0.72f, 0.78f, 1f)), ("_Shade2Tint", new Color(0.62f, 0.55f, 0.68f, 0.5f)), ("_SpecularColor", new Color(1f, 0.97f, 0.9f, 0f)), ("_AnisoColor", new Color(1f, 0.97f, 0.92f, 0.4f)), ("_RimColor", new Color(1.05f, 1.02f, 1f, 0.6f)) } },
            new Preset { Name = "服", Tooltip = "布らしい2段影、細いリム、輪郭線。光沢なし。",
                Floats = new[] { ("_Shade1Edge", 0.5f), ("_Shade1Soft", 0.08f), ("_Shade2Edge", 0.25f), ("_Shade2Soft", 0.1f), ("_FaceShading", 0f), ("_OutlineWidth", 0.08f), ("_OutlineTexBlend", 0.5f), ("_RimFalloff", 3.5f), ("_RimEdge", 0.6f), ("_RimSoft", 0.1f), ("_RimShadeFade", 0.25f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.8f, 0.78f, 0.88f, 1f)), ("_Shade2Tint", new Color(0.62f, 0.6f, 0.75f, 0.4f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1.05f, 1.02f, 1f, 0.6f)) } },
            new Preset { Name = "金属", Tooltip = "強いハイライトとリム、濃い影。マットキャップに金属の球テクスチャを入れるとさらに金属らしくなります。",
                Floats = new[] { ("_Shade1Edge", 0.55f), ("_Shade1Soft", 0.03f), ("_Shade2Edge", 0.35f), ("_Shade2Soft", 0.03f), ("_FaceShading", 0f), ("_OutlineWidth", 0.06f), ("_OutlineTexBlend", 0.3f), ("_SpecularSize", 0.12f), ("_SpecularSoft", 0.01f), ("_RimFalloff", 2f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.55f, 0.55f, 0.62f, 1f)), ("_Shade2Tint", new Color(0.35f, 0.35f, 0.42f, 0.8f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0.9f)), ("_RimColor", new Color(1f, 1f, 1f, 0.4f)) } },
            new Preset { Name = "顔パーツ", Tooltip = "目・歯・舌・まつ毛など。影をほぼ付けず、輪郭線なし。",
                Floats = new[] { ("_Shade1Edge", 0.3f), ("_Shade1Soft", 0.2f), ("_FaceShading", 0f), ("_OutlineWidth", 0f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.92f, 0.9f, 0.95f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1f, 1f, 1f, 0f)) } },
        };

        public static readonly Preset[] CharacterSurfacePresets =
        {
            new Preset { Name = "やわらかい顔影", Tooltip = "頬の面に淡い濃淡を残し、前髪の影を暖色で受けます。頬染めの位置はモデルの UV に合わせます。",
                Floats = new[] {
                    ("_FaceShading", 0.55f), ("_DiffuseRoundness", 0.25f), ("_Shade1Edge", 0.48f), ("_Shade1Soft", 0.065f),
                    ("_CastShadowAmount", 0.85f), ("_HairShadowReceive", 1f), ("_HairShadowDistance", 0.9f), ("_HairShadowSoftness", 1.2f),
                    ("_BlushAmount", 0.45f), ("_BlushSoft", 0.95f), ("_BlushLines", 0f), ("_OutlineWidth", 0.025f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.89f, 0.68f, 0.69f, 1f)), ("_Shade2Tint", Color.clear),
                    ("_BlushColor", new Color(1f, 0.47f, 0.5f, 0.52f)), ("_SpecularColor", Color.clear), ("_RimColor", Color.clear) } },
            new Preset { Name = "銀髪のツヤ", Tooltip = "銀系の地色に淡い青紫の束影と幅広い光沢を重ねます。毛流れが横向きの UV では異方性の向きを切り替えます。",
                Floats = new[] {
                    ("_DiffuseRoundness", 0.42f), ("_Shade1Edge", 0.53f), ("_Shade1Soft", 0.095f), ("_Shade2Edge", 0.27f),
                    ("_RingMode", 0f), ("_AnisoUseRamp", 0f), ("_AnisoSoftLobe", 0.85f), ("_AnisoSharpness", 24f),
                    ("_AnisoShift", 0.12f), ("_Aniso2Shift", 0.24f), ("_Aniso2Sharpness", 95f),
                    ("_AnisoShadowMask", 0.85f), ("_AnisoJitterStrength", 0.1f), ("_AnisoJitterScale", 38f),
                    ("_FaceShading", 0f), ("_HairShadowCast", 1f), ("_OutlineWidth", 0.035f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.75f, 0.74f, 0.82f, 1f)), ("_Shade2Tint", new Color(0.55f, 0.54f, 0.65f, 0.45f)),
                    ("_AnisoColor", new Color(0.95f, 0.96f, 1f, 0.26f)), ("_Aniso2Color", new Color(1f, 0.98f, 0.96f, 0.12f)),
                    ("_SpecularColor", Color.clear), ("_RimColor", Color.clear) } },
            new Preset { Environment = true, Name = "琥珀の瞳", Tooltip = "虹彩の上にはまぶたの影、下には琥珀色の反射を置きます。顔と瞳が同じマテリアルなら、顔影に重ねて使えます。「瞳の範囲」を虹彩の UV に合わせます。",
                Floats = new[] {
                    ("_UseEye", 1f), ("_EyeParallax", 0.22f), ("_EyeHighlightSize", 0.13f), ("_EyeWet", 0f),
                    ("_EyeLidShadowWidth", 0.34f), ("_EyeLidShadowSoft", 0.56f), ("_EyeCausticSize", 0.66f) },
                Colors = new[] { ("_EyeLidShadowColor", new Color(0.43f, 0.30f, 0.22f, 0.46f)), ("_EyeCausticColor", new Color(1f, 0.77f, 0.28f, 0.42f)),
                    ("_EyeHighlightColor", new Color(1f, 0.98f, 0.88f, 0.68f)), ("_EyeSparkleColor", Color.clear) } },
            new Preset { Name = "黒装甲の反射", Tooltip = "暗い下地に塗装のツヤを重ね、光の側の縁に細い反射を残します。",
                Floats = new[] {
                    ("_DiffuseRoundness", 0.56f), ("_FaceShading", 0f), ("_Metallic", 0.64f), ("_Smoothness", 0.72f),
                    ("_ReflectionStrength", 0.48f), ("_ReflectionSteps", 0f), ("_ClearCoat", 0.22f), ("_ClearCoatSmoothness", 0.86f),
                    ("_SpecularSize", 0.028f), ("_SpecularSoft", 0.016f), ("_RimEdge", 0.64f), ("_RimSoft", 0.18f),
                    ("_RimFalloff", 3.2f), ("_RimLightAlign", 0.88f), ("_OutlineWidth", 0.03f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.62f, 0.65f, 0.73f, 1f)), ("_Shade2Tint", Color.clear),
                    ("_SpecularColor", new Color(0.92f, 0.94f, 1f, 0.24f)), ("_RimColor", new Color(0.83f, 0.90f, 1f, 0.28f)) } },
            new Preset { Name = "リアル調の肌", Tooltip = "段を作らないなだらかな影、影の境目に赤いにじみ、肌の透け、地の色に近い細い輪郭線。",
                Floats = new[] {
                    ("_Shade1Edge", 0.5f), ("_Shade1Soft", 0.3f), ("_DiffuseRoundness", 0.35f),
                    ("_UseSss", 1f), ("_SssEdgeWidth", 0.2f), ("_SssShadowBleed", 0.3f), ("_SssTranslucency", 0.6f),
                    ("_OutlineWidth", 0.02f), ("_OutlineTexBlend", 0.9f), ("_RimFalloff", 6f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.93f, 0.74f, 0.70f, 1f)), ("_Shade2Tint", Color.clear),
                    ("_SssColor", new Color(1f, 0.35f, 0.25f, 0.55f)), ("_SpecularColor", Color.clear), ("_RimColor", new Color(1f, 0.95f, 0.9f, 0.08f)) } },
            new Preset { Name = "リアル調の髪", Tooltip = "なだらかな影、毛筋に沿って割れる細いつや、明るい毛先、地の色に近い細い輪郭線。毛筋の陰影マップ（_HairMap）があれば重ねます。",
                Floats = new[] {
                    ("_Shade1Edge", 0.5f), ("_Shade1Soft", 0.25f), ("_DiffuseRoundness", 0.4f),
                    ("_RingMode", 0f), ("_AnisoUseRamp", 0f), ("_AnisoSoftLobe", 0f), ("_AnisoSharpness", 220f), ("_AnisoShift", 0.15f), ("_AnisoBlur", 0.15f),
                    ("_Aniso2Shift", 0.3f), ("_Aniso2Sharpness", 260f), ("_AnisoShadowMask", 0.8f), ("_AnisoJitterStrength", 0.25f), ("_AnisoJitterScale", 70f),
                    ("_HairShadowCast", 1f), ("_OutlineWidth", 0.03f), ("_OutlineTexBlend", 0.9f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.78f, 0.7f, 0.68f, 1f)), ("_Shade2Tint", Color.clear),
                    ("_AnisoColor", new Color(1f, 0.96f, 0.9f, 0.3f)), ("_Aniso2Color", new Color(1f, 0.98f, 0.95f, 0.15f)),
                    ("_TipColor", new Color(1f, 0.92f, 0.85f, 0.25f)), ("_SpecularColor", Color.clear), ("_RimColor", new Color(1f, 0.97f, 0.92f, 0.12f)) } },
        };

        // 背景: シーンのメインライト・環境光・追加ライト・ほかの物の影を受ける。輪郭線なし。
        private static (string, float)[] Env(params (string, float)[] extra)
        {
            var list = new System.Collections.Generic.List<(string, float)>
            {
                ("_LightSource", 1f), ("_AmbientStrength", 1f), ("_AdditionalLightStrength", 1f), ("_CastShadowAmount", 1f),
                ("_LightFloor", 0f), ("_LightCeiling", 1.5f), ("_OutlineWidth", 0f), ("_FaceShading", 0f), ("_FaceSphere", 0f),
                ("_Shade1Edge", 0.5f), ("_Shade1Soft", 0.12f), ("_ReflectionSteps", 3f),
            };
            list.AddRange(extra);
            return list.ToArray();
        }

        private static readonly Color NeutralShadow = new Color(0.62f, 0.64f, 0.74f, 1f);
        private static readonly Color NoSpec = new Color(1f, 1f, 1f, 0f);

        // 肌・服の質感: 濡れ・汗・液体の量と、布/ラテックス/革のつや。ライトの受け方・影の色・輪郭線は触らない

        // 追加: 今の設定の上に、濡れ・汗・液体だけを足す(ほかの量は消さない)
        public static readonly Preset[] AdditivePresets =
        {
            new Preset { Environment = true, Name = "汗", Tooltip = "汗の粒を足す(汗 0.7、流れない)。",
                Floats = new[] { ("_UseFx", 1f), ("_SweatAmount", 0.7f), ("_SweatReceive", 1f), ("_SweatFlow", 0f) }, Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "液体", Tooltip = "白い液体の筋を足す(液体 0.6、垂れる速さはそのまま)。",
                Floats = new[] { ("_UseFx", 1f), ("_LiquidAmount", 0.6f), ("_LiquidReceive", 1f) }, Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "ウェット", Tooltip = "全体を濡らす(濡れ 1)。",
                Floats = new[] { ("_UseFx", 1f), ("_WetAmount", 1f), ("_WetReceive", 1f) }, Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "流れる汗", Tooltip = "汗の粒がゆっくり下へ流れる(汗 0.7、流れる速さ 0.3)。",
                Floats = new[] { ("_UseFx", 1f), ("_SweatAmount", 0.7f), ("_SweatReceive", 1f), ("_SweatFlow", 0.3f) }, Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "ネバネバ", Tooltip = "納豆の糸のような、とろっと粘る半透明の液を足す(粘り 0.9、ゆっくり垂れる)。糸を引かせるには GalaxyStickyStrings を使う。",
                Floats = new[] { ("_UseFx", 1f), ("_LiquidAmount", 0.5f), ("_LiquidReceive", 1f), ("_LiquidViscosity", 0.9f), ("_LiquidFlow", 0.05f), ("_LiquidGloss", 1.6f), ("_FxBump", 0.5f) },
                Colors = new[] { ("_LiquidColor", new Color(0.95f, 0.88f, 0.7f, 0.55f)) } },
            new Preset { Environment = true, Name = "泡", Tooltip = "白い泡を足す。ゆっくり滑り落ち、泡どうしがつながり、割れて小さくなる(泡 0.7)。",
                Floats = new[] { ("_UseFx", 1f), ("_FoamAmount", 0.7f), ("_FoamReceive", 1f), ("_FoamFlow", 0.15f), ("_FoamPop", 0.12f), ("_FoamMerge", 0.6f), ("_FoamScale", 18f), ("_FoamSize", 0.5f) },
                Colors = new[] { ("_FoamColor", new Color(1f, 1f, 1f, 0.9f)) } },
            new Preset { Environment = true, Name = "雨", Tooltip = "雨に打たれる。上を向いた面(地面・肩・屋根)に波紋が広がり、立った面(壁・体の横)をしずくが流れ落ち、全体が濡れる。雨粒・しぶきのパーティクルは Rain プレハブ。",
                Floats = new[] { ("_UseFx", 1f), ("_RainAmount", 0.7f), ("_RainReceive", 1f), ("_RainScale", 8f), ("_RainSpeed", 1f), ("_WetGloss", 0.8f) }, Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "雨 染み込み", Tooltip = "コンクリート・石・布の壁や地面が雨に打たれて水を吸い、まだらに色が濃くなる(染み込み 1、濡れると暗く 0.55)。つやはあまり出ない。",
                Floats = new[] { ("_UseFx", 1f), ("_RainAmount", 0.7f), ("_RainReceive", 1f), ("_RainScale", 8f), ("_RainSpeed", 1f), ("_WetSoak", 1f), ("_WetDarken", 0.55f), ("_WetGloss", 0.3f) }, Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "転送(消える)", Tooltip = "SF の転送・ワープで消える。足元から光る線が上がり、線の通った所が消える。ディゾルブの量を 0→1 に動かす(GalaxyTeleport を付ければ自動。服の入れ替えも可)。",
                Floats = new[] { ("_UseDissolve", 1f), ("_DissolveAmount", 0f), ("_DissolveMode", 1f), ("_DissolveInvert", 0f), ("_DissolveStart", 0f), ("_DissolveNoiseScale", 1f), ("_DissolveNoiseAmount", 0.15f), ("_DissolveEdgeWidth", 0.03f) },
                Colors = new[] { ("_DissolveEdgeColor", new Color(0.5f, 1.8f, 3.5f, 1f)) } },
            new Preset { Environment = true, Name = "転送(現れる)", Tooltip = "SF の転送で現れる(服の入れ替えの新しい服にも)。ディゾルブの量を 1→0 に動かすと、足元から光る線とともに現れる。",
                Floats = new[] { ("_UseDissolve", 1f), ("_DissolveAmount", 0f), ("_DissolveMode", 1f), ("_DissolveInvert", 1f), ("_DissolveStart", 0f), ("_DissolveNoiseScale", 1f), ("_DissolveNoiseAmount", 0.15f), ("_DissolveEdgeWidth", 0.03f) },
                Colors = new[] { ("_DissolveEdgeColor", new Color(0.5f, 1.8f, 3.5f, 1f)) } },
            new Preset { Environment = true, Name = "汚れ・すす", Tooltip = "火事・爆発・事故のあとのすす汚れ。しみが体に張り付き、つやが消える(汚れ 0.5)。GalaxyToonEffects の dirt でゲーム中に増減。",
                Floats = new[] { ("_UseFx", 1f), ("_DirtAmount", 0.5f), ("_DirtReceive", 1f), ("_DirtScale", 12f) },
                Colors = new[] { ("_DirtColor", new Color(0.12f, 0.1f, 0.09f, 0.85f)) } },
            new Preset { Environment = true, Name = "泥汚れ", Tooltip = "茶色い泥はね(汚れ 0.45、色は泥)。",
                Floats = new[] { ("_UseFx", 1f), ("_DirtAmount", 0.45f), ("_DirtReceive", 1f), ("_DirtScale", 18f) },
                Colors = new[] { ("_DirtColor", new Color(0.35f, 0.25f, 0.15f, 0.8f)) } },
            new Preset { Environment = true, Name = "錆び", Tooltip = "鉄の赤錆。まだらに広がり、錆びた所はざらついて映り込まなくなる(錆び 0.5)。",
                Floats = new[] { ("_UseFx", 1f), ("_RustAmount", 0.5f), ("_DirtReceive", 1f), ("_RustScale", 8f), ("_FxBump", 0.6f) },
                Colors = new[] { ("_RustColor", new Color(0.45f, 0.2f, 0.08f, 1f)) } },
            new Preset { Environment = true, Name = "傷", Tooltip = "細いひっかき傷。下地の明るい色が線になって見え、少しへこむ(傷 0.5)。",
                Floats = new[] { ("_UseFx", 1f), ("_ScratchAmount", 0.5f), ("_DirtReceive", 1f), ("_ScratchScale", 12f) },
                Colors = new[] { ("_ScratchColor", new Color(0.85f, 0.82f, 0.78f, 0.8f)) } },
            new Preset { Environment = true, Name = "流れる液体", Tooltip = "液体の筋が下へ垂れていく(液体 0.6、垂れる速さ 0.5)。GalaxyToonEffects の「乾く速さ」で消していけます。",
                Floats = new[] { ("_UseFx", 1f), ("_LiquidAmount", 0.6f), ("_LiquidReceive", 1f), ("_LiquidFlow", 0.5f) }, Colors = new (string, Color)[0] },
        };

        // キャラの仕上げ: 髪の影・瞳・ラメ・めり込み防止(ほかの値は変えない)
        public static readonly Preset[] FinishPresets =
        {
            new Preset { Environment = true, Name = "アニメ塗り", Tooltip = "日本のアニメ調。影色を地の色から自動で作り(鮮やかに・少し青紫へ)、境界をくっきり、肌の赤い境界線、ライトで色をくすませない、輪郭線を画面上で同じ太さに。肌は「影色の色相ずらし」を + にすると赤みの影に。",
                Floats = new[] { ("_IllustrationMode", 0f), ("_AnimeMode", 1f), ("_AnimeHardness", 0.85f), ("_AnimeShadowHue", -0.03f), ("_AnimeShadowSat", 0.35f), ("_AnimeShadowValue", 0.72f), ("_AnimeEdgeWidth", 0.035f), ("_AnimeFlatLight", 0.8f), ("_AnimeFlatNormal", 0.8f), ("_AnimeNoGloss", 0.85f), ("_AnimeOutlinePixel", 0.7f) },
                Colors = new[] { ("_Shade1Tint", new Color(1f, 1f, 1f, 1f)), ("_AnimeEdgeColor", new Color(1f, 0.5f, 0.42f, 0.5f)) } },
            new Preset { Environment = true, Name = "肌 SSS (血色・透け)", Tooltip = "肌や耳・指先に表面下散乱(SSS)を足す。明暗の境目に鮮やかな血色帯がにじみ、逆光で耳や鼻先・指先が赤く透けます。「Tools/GalaxyToon/厚みマップを作る」で厚みマスクを作ると薄い所だけが透けます。",
                Floats = new[] { ("_UseSss", 1f), ("_SssEdgeWidth", 0.12f), ("_SssShadowBleed", 0.15f), ("_SssTranslucency", 0.85f), ("_SssDistortion", 0.4f), ("_SssPower", 3.5f) },
                Colors = new[] { ("_SssColor", new Color(1f, 0.32f, 0.25f, 0.65f)) } },
            new Preset { Environment = true, Name = "ストッキング (シアー)", Tooltip = "デニール感のあるストッキング・タイツ・薄布。正面は素肌の色が透けて見え、輪郭(斜め)ほど繊維の色が濃く締まり、微細な光沢が乗ります。",
                Floats = new[] { ("_UseSheer", 1f), ("_SheerAmount", 0.65f), ("_SheerPower", 2.2f), ("_SheerSheen", 0.25f) },
                Colors = new[] { ("_SheerSkinColor", new Color(1f, 0.86f, 0.82f, 1f)) } },
            new Preset { Environment = true, Name = "髪 2段天使の輪", Tooltip = "2段・毛束波打ちハイライト。メインの太い輪とサブの細い輪が毛束に沿ってギザギザに波打ち、板ポリ感のない繊細な髪のツヤになります。",
                Floats = new[] { ("_RingMode", 0f), ("_AnisoShift", 0.05f), ("_AnisoSharpness", 35f), ("_AnisoBorder", 0.5f), ("_AnisoBlur", 0.1f), ("_AnisoShadowMask", 0.65f), ("_AnisoJitterStrength", 0.12f), ("_AnisoJitterScale", 38f), ("_Aniso2Shift", 0.22f), ("_Aniso2Sharpness", 95f) },
                Colors = new[] { ("_AnisoColor", new Color(1f, 0.97f, 0.92f, 0.45f)), ("_Aniso2Color", new Color(1f, 1f, 1f, 0.35f)) } },
            new Preset { Environment = true, Name = "クリアコート (二層艶)", Tooltip = "エナメル・硬質アーマー・革ベルトの透明ニス層。下地のマット感や金属感を保ったまま、表面だけにパキッと鋭い2層目の反射を乗せます。",
                Floats = new[] { ("_ClearCoat", 0.85f), ("_ClearCoatSmoothness", 0.92f), ("_ReflectionStrength", 1f), ("_ReflectionSteps", 3f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "ベルベット (起毛布)", Tooltip = "フェルト・ベルベット・ピーチスキンの起毛布。輪郭に向かって布の表面が柔らかく白み、高級感のある衣装になります。",
                Floats = new[] { ("_VelvetPower", 2.8f) },
                Colors = new[] { ("_VelvetColor", new Color(1f, 0.96f, 0.94f, 0.45f)) } },
            new Preset { Environment = true, Name = "髪の影を落とす", Tooltip = "髪のマテリアルに。この髪の形で、顔・瞳に前髪の影を落とします(顔のマテリアルは「髪の影を受ける」)。",
                Floats = new[] { ("_HairShadowCast", 1f) }, Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "髪の影を受ける", Tooltip = "顔・瞳のマテリアルに。髪の影が光の向きに合わせて落ちます(長さ 1.2cm)。",
                Floats = new[] { ("_HairShadowReceive", 1f), ("_HairShadowDistance", 1.2f), ("_HairShadowBias", 0.3f) }, Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "瞳 くっきり", Tooltip = "瞳に奥行きと大小のハイライト。瞳の範囲はメニュー「Tools/GalaxyToon/瞳の範囲を探す」で自動設定。",
                Floats = new[] { ("_UseEye", 1f), ("_EyeParallax", 0.4f), ("_EyeHighlightSize", 0.2f), ("_EyeWet", 0f) },
                Colors = new[] { ("_EyeHighlightColor", new Color(1f, 1f, 1f, 0.9f)), ("_EyeSparkleColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "瞳 うるうる", Tooltip = "涙ぐんだ瞳。ハイライトが小刻みに揺れ、瞳の下に水面の光が波打つ。涙(GalaxyTears)と一緒に。",
                Floats = new[] { ("_UseEye", 1f), ("_EyeParallax", 0.45f), ("_EyeHighlightSize", 0.24f), ("_EyeWet", 0.9f) },
                Colors = new[] { ("_EyeHighlightColor", new Color(1.2f, 1.2f, 1.25f, 1f)) } },
            new Preset { Environment = true, Name = "瞳 きらめき", Tooltip = "瞳の中で十字の星がまたたく(憧れ・感動・決意の表情に)。",
                Floats = new[] { ("_UseEye", 1f), ("_EyeSparkleScale", 3f), ("_EyeSparkleSpeed", 1.5f) },
                Colors = new[] { ("_EyeSparkleColor", new Color(1.4f, 1.4f, 1.3f, 1f)) } },
            new Preset { Environment = true, Name = "照れ顔", Tooltip = "顔(肌)のマテリアルに。頬がほんのり赤くなり、斜めの照れ線が入る。頬の位置はメニュー「Tools/GalaxyToon/頬の位置を探す」。量は GalaxyToonEffects の blush でも動かせる。",
                Floats = new[] { ("_BlushAmount", 0.8f), ("_BlushSoft", 0.7f), ("_BlushLines", 0.6f) },
                Colors = new[] { ("_BlushColor", new Color(1f, 0.42f, 0.48f, 0.6f)) } },
            new Preset { Environment = true, Name = "ラメ", Tooltip = "細かい鏡の粒が、光と視線の向きでキラキラまたたく(アイドル衣装・ネイル・装飾)。出る所は「ラメの出る所」マスクで。",
                Floats = new[] { ("_GlitterScale", 300f), ("_GlitterSize", 0.25f), ("_GlitterDensity", 0.6f), ("_GlitterSharpness", 12f), ("_GlitterShadeMask", 0.7f) },
                Colors = new[] { ("_GlitterTint", new Color(2f, 2f, 2f, 1f)) } },
            new Preset { Environment = true, Name = "近づくと透ける", Tooltip = "カメラが 30cm より近いと網目で透け、10cm で消える(寄りのカメラで髪・体にめり込んだとき中が見えない)。",
                Floats = new[] { ("_UseNearFade", 1f), ("_NearFadeStart", 0.1f), ("_NearFadeEnd", 0.3f) }, Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "髪 頭の帯 (波)", Tooltip = "髪に。頭の向きに合わせた天使の輪を、丸い毛束の形で切って出す。束が分かれた髪でも一続きの帯になる。キャラに GalaxyToonFace が必要。",
                Floats = new[] { ("_RingMode", 5f), ("_RingBandStyle", 0f), ("_RingBandThickness", 0.18f), ("_RingBandBlurTop", 0.4f), ("_RingBandBlurBottom", 0.8f), ("_RingBandShift", 0.4f), ("_RingBandDensity", 40f), ("_RingBandSway", 0.26f), ("_RingBandGap", 0.3f), ("_RingBandTip", 0f), ("_RingBandIrregular", 0.4f) },
                Colors = new[] { ("_AnisoColor", new Color(1f, 0.97f, 0.92f, 0.75f)) } },
            new Preset { Environment = true, Name = "髪 頭の帯 (山)", Tooltip = "髪に。下端が鋭くとがった、くっきりした天使の輪(アニメの塗り)。キャラに GalaxyToonFace が必要。",
                Floats = new[] { ("_RingMode", 5f), ("_RingBandStyle", 1f), ("_RingBandThickness", 0.16f), ("_RingBandBlurTop", 0.1f), ("_RingBandBlurBottom", 0.15f), ("_RingBandShift", 0.4f), ("_RingBandDensity", 28f), ("_RingBandSway", 0.5f), ("_RingBandGap", 0.35f), ("_RingBandTip", 0.7f), ("_RingBandIrregular", 0.5f) },
                Colors = new[] { ("_AnisoColor", new Color(1f, 0.98f, 0.95f, 0.85f)) } },
            new Preset { Environment = true, Name = "瞳 角膜", Tooltip = "瞳に透明なふくらみを付ける。瞳が底に沈んで見え、まわりの景色と光が丸く映る。瞳の範囲はメニュー「Tools/GalaxyToon/瞳の範囲を探す」で自動設定。",
                Floats = new[] { ("_UseEye", 1f), ("_EyeParallax", 0.5f), ("_EyeCornea", 0.8f), ("_EyeCorneaReflect", 0.5f), ("_EyeCorneaSize", 0.8f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "顔のかげり", Tooltip = "顔のマテリアルに。額から下へ暗くなる、青ざめた・落ち込んだ表情。キャラに GalaxyToonFace が必要。量は GalaxyToonEffects の gloom でも動かせる。",
                Floats = new[] { ("_FaceGloom", 0.8f), ("_FaceGloomTop", 9f), ("_FaceGloomBottom", -2f) },
                Colors = new[] { ("_FaceGloomColor", new Color(0.45f, 0.5f, 0.8f, 1f)) } },
            new Preset { Environment = true, Name = "完全セル", Tooltip = "塗った色と輪郭線だけで描く。影・ハイライト・ライトの色は付かない。戻すときは「描画モード」を標準に。",
                Floats = new[] { ("_IllustrationMode", 1f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "アニメ 1段影", Tooltip = "塗った色に、くっきりした影を 1 段だけ付ける。影の色は地の色から自動で決まる。戻すときは「描画モード」を標準に。",
                Floats = new[] { ("_IllustrationMode", 2f), ("_IllustrationCut", 0f), ("_IllustrationDepth", 0.6f), ("_IllustrationLight", 0f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "漫画 網点", Tooltip = "影を網点で塗る。深い影ほど点が大きくなる。点の色は「影1の色」。",
                Floats = new[] { ("_IllustrationMode", 0f), ("_MangaStyle", 2f), ("_MangaSpacing", 6f), ("_MangaAngle", 45f), ("_Shade1Soft", 0.1f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.3f, 0.28f, 0.36f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "漫画 斜線", Tooltip = "影を斜線で塗る。深い影では交差の線が増える。線の色は「影1の色」。",
                Floats = new[] { ("_IllustrationMode", 0f), ("_MangaStyle", 1f), ("_MangaSpacing", 7f), ("_MangaAngle", 45f), ("_MangaWidth", 0.3f), ("_Shade1Soft", 0.1f) },
                Colors = new[] { ("_Shade1Tint", new Color(0.3f, 0.28f, 0.36f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "手描きの線", Tooltip = "輪郭線が手描きのように少しずつふるえ、線の色は地の色を濃くした色になる。",
                Floats = new[] { ("_OutlineWidth", 0.1f), ("_OutlineBoil", 0.5f), ("_OutlineBoilFps", 8f), ("_OutlineColorTrace", 0.8f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "光る輪郭線", Tooltip = "輪郭線がライトに関係なく光り、光の筋が上へ流れる(選択中・強化中・魔法)。色は「輪郭線の発光の色」。",
                Floats = new[] { ("_OutlineWidth", 0.12f), ("_OutlineGlowFlow", 0.6f), ("_OutlineGlowScale", 20f), ("_OutlineGlowSpeed", 0.3f) },
                Colors = new[] { ("_OutlineGlowColor", new Color(0.8f, 2f, 3f, 1f)) } },
            new Preset { Environment = true, Name = "接地影・自己影", Tooltip = "指・襟の接点に細い影、顎の下や腕から胴に影を足す。URP の Depth Texture をオンにする。",
                Floats = new[] { ("_ContactShadow", 1f), ("_ContactShadowStrength", 0.8f), ("_ContactShadowLength", 2f), ("_SelfShadowStrength", 0.6f), ("_SelfShadowLength", 15f), ("_SelfShadowThickness", 10f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "裏地を暗く", Tooltip = "両面を描き、スカート・マント・後ろ髪の内側を影にする。裏地の色は「裏面の色」。",
                Floats = new[] { ("_Cull", 0f), ("_BackFaceShade", 1f) },
                Colors = new[] { ("_BackFaceColor", new Color(0.35f, 0.28f, 0.38f, 0.5f)) } },
        };

        public static readonly Preset[] SurfacePresets =
        {
            new Preset { Environment = true, Name = "肌 汗", Tooltip = "肌に汗の粒を出す(汗 0.7)。GalaxyToonEffects を付ければゲーム中に量を変えられます。",
                Floats = new[] { ("_UseFx", 1f), ("_SweatAmount", 0.7f), ("_SweatReceive", 1f), ("_WetAmount", 0f), ("_LiquidAmount", 0f), ("_SweatScale", 35f), ("_SweatSize", 0.3f), ("_SweatFlow", 0f), ("_WetGloss", 0.6f), ("_FxBump", 0.3f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "肌 濡れ", Tooltip = "肌全体が濡れて色が濃くなり、てかる(濡れ 1)。",
                Floats = new[] { ("_UseFx", 1f), ("_WetAmount", 1f), ("_WetReceive", 1f), ("_WetDarken", 0.3f), ("_WetGloss", 0.8f), ("_SweatAmount", 0f), ("_LiquidAmount", 0f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "肌 液体(白)", Tooltip = "白い液体が垂れた筋になって流れる(液体 0.6)。色は「液体の色」で変えられます。",
                Floats = new[] { ("_UseFx", 1f), ("_LiquidAmount", 0.6f), ("_LiquidReceive", 1f), ("_LiquidScale", 25f), ("_LiquidFlow", 0.1f), ("_LiquidGloss", 1.2f), ("_FxBump", 0.3f), ("_WetAmount", 0f), ("_SweatAmount", 0f) },
                Colors = new[] { ("_LiquidColor", new Color(1f, 1f, 1f, 0.75f)) } },
            new Preset { Environment = true, Name = "涙・しずく", Tooltip = "涙・水滴・雨粒の透明な水(GalaxyTears や糸のマテリアル用)。半透明、両面、鋭いハイライトと縁の光、影を受けない。",
                Floats = new[] { ("_RenderMode", 2f), ("_Cull", 0f), ("_CastShadowAmount", 0f), ("_LightFloor", 0.8f), ("_Metallic", 0f), ("_Smoothness", 0f), ("_ReflectionStrength", 1f), ("_SpecularSize", 0.2f), ("_SpecularSoft", 0.02f), ("_RimFalloff", 1.5f) },
                Colors = new[] { ("_BaseColor", new Color(0.85f, 0.93f, 1f, 0.3f)), ("_RimColor", new Color(0.9f, 0.96f, 1f, 0.8f)), ("_SpecularColor", new Color(1f, 1f, 1f, 1f)) } },
            new Preset { Environment = true, Name = "宝石(屈折)", Tooltip = "宝石・クリスタル・厚いガラス。半透明で後ろの景色がゆがみ、虹色ににじみ、細かい面がきらめく。",
                Floats = new[] { ("_RenderMode", 2f), ("_RefractionStrength", 0.5f), ("_RefractionDispersion", 0.35f), ("_Metallic", 0f), ("_Smoothness", 0.95f), ("_ReflectionStrength", 1.2f), ("_SpecularSize", 0.02f), ("_SpecularSoft", 0.01f), ("_GlitterScale", 40f), ("_GlitterSize", 0.35f), ("_GlitterDensity", 0.8f), ("_GlitterSharpness", 6f), ("_GlitterShadeMask", 0f), ("_RimFalloff", 1.5f) },
                Colors = new[] { ("_BaseColor", new Color(0.8f, 0.9f, 1f, 0.35f)), ("_GlitterTint", new Color(2.5f, 2.5f, 2.5f, 1f)), ("_SpecularColor", new Color(1f, 1f, 1f, 1f)), ("_RimColor", new Color(0.9f, 0.95f, 1f, 0.7f)) } },
            new Preset { Environment = true, Name = "服 ソフト", Tooltip = "柔らかい布(綿・ニット)。ぼけた影、つやなし。",
                Floats = new[] { ("_Shade1Soft", 0.2f), ("_Shade2Soft", 0.2f), ("_SpecularSize", 0.05f), ("_Metallic", 0f), ("_Smoothness", 0f), ("_RimFalloff", 4f) },
                Colors = new[] { ("_SpecularColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1f, 1f, 1f, 0.08f)), ("_AnisoColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "服 ラテックス", Tooltip = "ラテックス・エナメル。くっきりした影、小さく鋭いハイライト、強い縁のてかりと映り込み。",
                Floats = new[] { ("_Shade1Soft", 0.05f), ("_SpecularSize", 0.015f), ("_SpecularSoft", 0.015f), ("_Metallic", 0f), ("_Smoothness", 0.85f), ("_ReflectionStrength", 0.6f), ("_ReflectionSteps", 3f), ("_RimFalloff", 2.5f), ("_MicroKind", 0f) },
                Colors = new[] { ("_SpecularColor", new Color(1f, 1f, 1f, 0.5f)), ("_RimColor", new Color(0.85f, 0.9f, 1f, 0.35f)), ("_AnisoColor", new Color(1f, 1f, 1f, 0f)), ("_VelvetColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "服 皮製品", Tooltip = "革(ジャケット・ブーツ・ベルト)。やや広いハイライトと弱い映り込み、しっかりした影。",
                Floats = new[] { ("_Shade1Soft", 0.08f), ("_SpecularSize", 0.06f), ("_SpecularSoft", 0.1f), ("_Metallic", 0f), ("_Smoothness", 0.45f), ("_ReflectionStrength", 0.3f), ("_ReflectionSteps", 3f), ("_RimFalloff", 3f), ("_MicroKind", 0f) },
                Colors = new[] { ("_SpecularColor", new Color(1f, 0.97f, 0.92f, 0.3f)), ("_RimColor", new Color(1f, 1f, 1f, 0.15f)), ("_AnisoColor", new Color(1f, 1f, 1f, 0f)), ("_VelvetColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "服 サテン", Tooltip = "サテン・シルク。織り目に沿って伸びるなめらかな光沢。光沢の向きは「異方性ハイライトの向き」で。",
                Floats = new[] { ("_Shade1Soft", 0.2f), ("_Shade2Soft", 0.2f), ("_SpecularSize", 0.05f), ("_Metallic", 0f), ("_Smoothness", 0f), ("_RingMode", 0f), ("_AnisoSharpness", 20f), ("_AnisoSoftLobe", 1f), ("_AnisoShift", 0f), ("_AnisoShadowMask", 0.4f), ("_AnisoJitterStrength", 0f), ("_RimFalloff", 3f), ("_MicroKind", 2f), ("_MicroStrength", 0.5f), ("_MicroWeave", 2f), ("_MicroScale", 1f), ("_MicroDepth", 0.3f) },
                Colors = new[] { ("_SpecularColor", new Color(1f, 1f, 1f, 0f)), ("_AnisoColor", new Color(1f, 0.98f, 0.95f, 0.4f)), ("_VelvetColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1f, 1f, 1f, 0.2f)) } },
            new Preset { Environment = true, Name = "服 デニム", Tooltip = "デニム・綾織りの厚い布。近づくと斜めの織り目が見える。つやなし。",
                Floats = new[] { ("_Shade1Soft", 0.12f), ("_SpecularSize", 0.05f), ("_Metallic", 0f), ("_Smoothness", 0f), ("_RimFalloff", 4f), ("_MicroKind", 2f), ("_MicroStrength", 1.4f), ("_MicroWeave", 1f), ("_MicroScale", 3.5f), ("_MicroDepth", 1f) },
                Colors = new[] { ("_SpecularColor", new Color(1f, 1f, 1f, 0f)), ("_AnisoColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1f, 1f, 1f, 0.05f)), ("_VelvetColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "服 ニット", Tooltip = "セーター・マフラーの編み地。近づくと編み目が見える。ぼけた影、縁がやわらかく白む。",
                Floats = new[] { ("_Shade1Soft", 0.25f), ("_Shade2Soft", 0.25f), ("_SpecularSize", 0.05f), ("_Metallic", 0f), ("_Smoothness", 0f), ("_RimFalloff", 4f), ("_VelvetPower", 3f), ("_MicroKind", 2f), ("_MicroStrength", 1f), ("_MicroWeave", 3f), ("_MicroScale", 5f), ("_MicroDepth", 0.9f) },
                Colors = new[] { ("_SpecularColor", new Color(1f, 1f, 1f, 0f)), ("_AnisoColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1f, 1f, 1f, 0f)), ("_VelvetColor", new Color(1f, 0.97f, 0.94f, 0.25f)) } },
            new Preset { Environment = true, Name = "虹色 (オーロラ)", Tooltip = "見る角度で色が変わる虹色の膜(オーロラ生地・ホログラム・シャボン玉・玉虫色)。",
                Floats = new[] { ("_IridescenceStrength", 0.8f), ("_IridescenceScale", 1.5f), ("_IridescenceShift", 0f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "星空の布", Tooltip = "布の中に星と星雲が見える(マントの裏・ドレス)。出す所は「星空のマスク」で。暗い色の布に合う。",
                Floats = new[] { ("_StarryStrength", 2f), ("_StarryScale", 28f), ("_StarryParallax", 0.3f) },
                Colors = new[] { ("_StarryColor", new Color(1f, 0.95f, 0.85f, 1f)), ("_StarryNebula", new Color(0.35f, 0.2f, 0.8f, 0.6f)) } },
            new Preset { Environment = true, Name = "服 濡れ", Tooltip = "雨や水で濡れた服。色が濃く沈み、張りが無くなってふくらみが減り、体に沿う(縮み 0.4cm)。つやは控えめ。雨は表面で跳ね返り、流れるしずくは少量。量は GalaxyToonEffects の wet・rain で動く。",
                Floats = new[] { ("_UseFx", 1f), ("_WetAmount", 1f), ("_WetReceive", 1f), ("_WetDarken", 0.8f), ("_WetSoak", 0.7f), ("_WetGloss", 0.2f), ("_WetShrink", 0.4f), ("_RainReceive", 1f), ("_RainFlowAmount", 0.08f), ("_RainSplash", 1f), ("_RainRipples", 0f), ("_SweatReceive", 0f), ("_SweatAmount", 0f), ("_LiquidAmount", 0f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "髪 濡れ", Tooltip = "雨に濡れた髪。当たった雨が小さく跳ね返り、少量の水滴が流れる。隙間が多いので布のようにじわじわ色が濃くなる(染み込み 0.5)。水で毛が束になり(濡れ髪)、ふくらみが縮む(0.4cm)。量は GalaxyToonEffects の wet で動く。",
                Floats = new[] { ("_UseFx", 1f), ("_WetAmount", 1f), ("_WetReceive", 1f), ("_WetDarken", 0.7f), ("_WetSoak", 0.5f), ("_WetGloss", 0.5f), ("_WetShrink", 0.4f), ("_HairWet", 1f), ("_HairWetClumps", 40f), ("_SweatReceive", 0.3f), ("_SweatScale", 60f), ("_SweatSize", 0.2f), ("_RainReceive", 1f), ("_RainRipples", 0f), ("_RainFlowAmount", 0.12f), ("_RainSplash", 1f), ("_AnisoSharpness", 60f), ("_AnisoBorder", 0.5f), ("_AnisoBlur", 0.15f), ("_AnisoShadowMask", 0.5f), ("_LiquidAmount", 0f) },
                Colors = new[] { ("_AnisoColor", new Color(1f, 0.97f, 0.92f, 0.5f)) } },
            new Preset { Environment = true, Name = "肌 雨", Tooltip = "雨に打たれた肌。皮脂があるので水は染み込まず、すぐに水滴が玉になって流れ落ちる(染み込み 0、水滴と流れるしずく、薄いつや)。波紋は出さない。",
                Floats = new[] { ("_UseFx", 1f), ("_WetReceive", 1f), ("_WetDarken", 0.15f), ("_WetSoak", 0f), ("_WetGloss", 0.8f), ("_WetShrink", 0f), ("_SweatReceive", 1f), ("_SweatScale", 45f), ("_SweatSize", 0.2f), ("_SweatFlow", 0.15f), ("_RainReceive", 1f), ("_RainRipples", 0f), ("_RainScale", 45f), ("_FxBump", 0.3f), ("_LiquidAmount", 0f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "革 濡れ", Tooltip = "雨に濡れた革(ベルト・ブーツ・コルセット)。少しだけ水を吸って色が深くなり(染み込み 0.3)、布より早く表面につやが出る。縮まない。",
                Floats = new[] { ("_UseFx", 1f), ("_WetReceive", 1f), ("_WetDarken", 0.65f), ("_WetSoak", 0.3f), ("_WetGloss", 0.7f), ("_WetShrink", 0f), ("_SweatReceive", 0f), ("_RainReceive", 1f), ("_RainRipples", 0f), ("_LiquidAmount", 0f) },
                Colors = new (string, Color)[0] },
            new Preset { Environment = true, Name = "木目", Tooltip = "ニス・ワックスを塗った木(床・家具・楽器)。木目の模様はテクスチャで。木目に沿って筋状に伸びる異方性のつや(UV の横方向)と、弱い映り込み。",
                Floats = new[] { ("_Metallic", 0f), ("_Smoothness", 0.55f), ("_ReflectionStrength", 0.35f), ("_ReflectionSteps", 3f), ("_Shade1Soft", 0.1f), ("_SpecularSize", 0.08f), ("_SpecularSoft", 0.15f), ("_AnisoSharpness", 25f), ("_AnisoBlur", 0.3f), ("_AnisoShadowMask", 0.5f), ("_RimFalloff", 4f) },
                Colors = new[] { ("_SpecularColor", new Color(1f, 0.95f, 0.85f, 0.3f)), ("_AnisoColor", new Color(1f, 0.95f, 0.85f, 0.4f)), ("_RimColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "木材", Tooltip = "塗っていない木(角材・板・丸太・木箱)。つやも映り込みも無く、影はやわらかめ。",
                Floats = new[] { ("_Metallic", 0f), ("_Smoothness", 0.1f), ("_ReflectionStrength", 0f), ("_Shade1Soft", 0.2f), ("_SpecularSize", 0.05f), ("_RimFalloff", 4f) },
                Colors = new[] { ("_SpecularColor", NoSpec), ("_AnisoColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "ペットボトル", Tooltip = "薄い透明な樹脂(ペットボトル・ビニール・透明な容器)。半透明・両面で、鋭いハイライト、縁が白く光り、後ろがわずかにゆがむ。中身の色はメインカラー(A)で。",
                Floats = new[] { ("_RenderMode", 2f), ("_Cull", 0f), ("_Metallic", 0f), ("_Smoothness", 0.9f), ("_ReflectionStrength", 0.7f), ("_ReflectionSteps", 0f), ("_RefractionStrength", 0.08f), ("_RefractionDispersion", 0f), ("_SpecularSize", 0.03f), ("_SpecularSoft", 0.02f), ("_RimFalloff", 2f), ("_RimSoft", 0.4f), ("_LightFloor", 0.5f) },
                Colors = new[] { ("_BaseColor", new Color(0.92f, 0.96f, 1f, 0.25f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0.8f)), ("_RimColor", new Color(1f, 1f, 1f, 0.5f)), ("_AnisoColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "レース", Tooltip = "レース・網・透かし編み。テクスチャの A で穴を抜く(切り抜き)、両面、つやなし、光を少し通す薄い影。",
                Floats = new[] { ("_RenderMode", 1f), ("_Cull", 0f), ("_Cutoff", 0.5f), ("_Metallic", 0f), ("_Smoothness", 0f), ("_ReflectionStrength", 0f), ("_Shade1Soft", 0.25f), ("_SpecularSize", 0.05f), ("_RimFalloff", 4f), ("_LightFloor", 0.25f) },
                Colors = new[] { ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0.12f)), ("_AnisoColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "水", Tooltip = "水面・水たまり・水の入った容器。半透明で後ろがゆがみ、鏡のような映り込みと鋭いハイライト。上を向いた面には雨の波紋がゆっくり広がる(止めるなら「雨」を 0)。色はメインカラー(A)で。",
                Floats = new[] { ("_RenderMode", 2f), ("_Metallic", 0f), ("_Smoothness", 1f), ("_ReflectionStrength", 1.5f), ("_ReflectionSteps", 0f), ("_RefractionStrength", 0.3f), ("_RefractionDispersion", 0.05f), ("_SpecularSize", 0.03f), ("_SpecularSoft", 0.01f), ("_RimFalloff", 2f), ("_RimSoft", 0.4f), ("_LightFloor", 0.4f), ("_CastShadowAmount", 0f), ("_UseFx", 1f), ("_RainAmount", 0.5f), ("_RainReceive", 1f), ("_RainScale", 6f), ("_RainSpeed", 0.6f) },
                Colors = new[] { ("_BaseColor", new Color(0.55f, 0.8f, 0.95f, 0.45f)), ("_SpecularColor", new Color(1f, 1f, 1f, 1f)), ("_RimColor", new Color(0.8f, 0.95f, 1f, 0.6f)), ("_AnisoColor", new Color(1f, 1f, 1f, 0f)) } },
        };

        public static readonly Preset[] EnvironmentPresets =
        {
            new Preset { Environment = true, Name = "金属", Tooltip = "むき出しの金属(配管・手すり・機械)。金属 1・つや 0.7、映り込みが地の色に染まる。",
                Floats = Env(("_Metallic", 1f), ("_Smoothness", 0.7f), ("_ReflectionStrength", 1f), ("_Shade1Soft", 0.06f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.5f, 0.52f, 0.6f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0.15f)) } },
            new Preset { Environment = true, Name = "塗装金属", Tooltip = "塗装した金属(扉・ロッカー・機械の外板)。金属 0・つや 0.5 の塗膜のつや。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0.5f), ("_ReflectionStrength", 0.6f)),
                Colors = new[] { ("_Shade1Tint", NeutralShadow), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "コンクリート", Tooltip = "コンクリート・石・床。つやなし、ぼけた影。UV が無いならトライプラナーを ON。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0.05f), ("_ReflectionStrength", 0f), ("_Shade1Soft", 0.25f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.66f, 0.66f, 0.72f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "プラスチック", Tooltip = "樹脂・ゴム以外の小物。金属 0・つや 0.65、白いハイライト。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0.65f), ("_ReflectionStrength", 0.4f), ("_Shade1Soft", 0.08f)),
                Colors = new[] { ("_Shade1Tint", NeutralShadow), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0.1f)) } },
            new Preset { Environment = true, Name = "発光パネル", Tooltip = "照明・モニター・看板。影を薄くし、発光色を入れる(発光色はあとで好みに)。ライトマップを焼くと周りも照らす。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0.3f), ("_ReflectionStrength", 0.2f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.85f, 0.85f, 0.9f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0f)), ("_EmissionColor", new Color(1.5f, 1.5f, 1.4f, 1f)) } },
            new Preset { Environment = true, Name = "ガラス", Tooltip = "窓・レンズ。描画モードを「半透明」にして使う。つや 0.95 の強い映り込み。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0.95f), ("_ReflectionStrength", 1.2f), ("_ReflectionSteps", 0f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.9f, 0.9f, 0.95f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(0.8f, 0.9f, 1f, 0.3f)) } },
            new Preset { Environment = true, Name = "紙", Tooltip = "紙・段ボール・布張り。つやも映り込みも無く、影はやわらかく薄め(光を少し通す感じ)。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0.02f), ("_ReflectionStrength", 0f), ("_Shade1Soft", 0.3f), ("_Shade1Edge", 0.45f), ("_LightCeiling", 1.2f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.8f, 0.78f, 0.78f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "透過プラスチック", Tooltip = "ヘッドライトのカバー・色付きハザード・航行灯。描画モードを「半透明」にし、強い映り込みと縁の光を入れます。色と透け具合はメインカラー(A)、点灯は「発光色」で。",
                Floats = Env(("_RenderMode", 2f), ("_Metallic", 0f), ("_Smoothness", 0.9f), ("_ReflectionStrength", 0.8f), ("_ReflectionSteps", 0f), ("_Shade1Soft", 0.2f), ("_LightFloor", 0.3f), ("_RimFalloff", 2.5f), ("_RimSoft", 0.5f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.85f, 0.85f, 0.9f, 0.5f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0.6f)), ("_RimColor", new Color(1f, 1f, 1f, 0.35f)) } },
            new Preset { Environment = true, Name = "ダイヤモンド", Tooltip = "宝石・クリスタル。鏡のような強い映り込み、鋭いハイライト、強い縁の光。影はほぼ付けない。",
                Floats = Env(("_Metallic", 0.2f), ("_Smoothness", 1f), ("_ReflectionStrength", 2f), ("_ReflectionSteps", 4f), ("_Shade1Soft", 0.05f), ("_LightFloor", 0.5f), ("_LightCeiling", 3f), ("_SpecularSize", 0.02f), ("_SpecularSoft", 0.01f), ("_RimFalloff", 1.5f), ("_RimSoft", 0.3f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.7f, 0.75f, 0.9f, 0.4f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", new Color(1f, 1f, 1f, 1f)), ("_RimColor", new Color(0.9f, 0.95f, 1f, 0.8f)) } },
            new Preset { Environment = true, Name = "マグマ", Tooltip = "溶岩・溶けた金属。赤橙の発光がゆっくり脈打ち、影は黒い岩肌。発光の形はテクスチャの明るい所(発光マスク)で決まります。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0.1f), ("_ReflectionStrength", 0f), ("_Shade1Soft", 0.1f), ("_LightCeiling", 4f), ("_EmissionFlicker", 0.4f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.25f, 0.08f, 0.05f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 0.4f, 0.1f, 0.4f)), ("_EmissionColor", new Color(3f, 0.8f, 0.1f, 1f)) } },
            new Preset { Environment = true, Name = "建物の壁", Tooltip = "外壁・内装のつや消し塗装。つや 0.2、やわらかい影。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0.2f), ("_ReflectionStrength", 0.3f), ("_Shade1Soft", 0.18f)),
                Colors = new[] { ("_Shade1Tint", NeutralShadow), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0f)) } },
            // リアル寄りの金属・乗り物: 映り込みを段にせず(段数 0)、影をなだらかにする。錆び・汚れ・傷は「濡れ・汗・液体・汚れ」の量
            new Preset { Environment = true, Name = "磨いた金属", Tooltip = "磨いたステンレス・クロム・メッキ。金属 1・つや 0.92、段の無いなめらかな映り込み。",
                Floats = Env(("_Metallic", 1f), ("_Smoothness", 0.92f), ("_ReflectionStrength", 1.3f), ("_ReflectionSteps", 0f), ("_Shade1Soft", 0.3f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.6f, 0.62f, 0.68f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0.1f)) } },
            new Preset { Environment = true, Name = "車の塗装", Tooltip = "車のボディ。色の層の上に透明なニス層(クリアコート 1)が乗り、空と周りがなめらかに映り込む。",
                Floats = Env(("_Metallic", 0.3f), ("_Smoothness", 0.6f), ("_ReflectionStrength", 1.1f), ("_ReflectionSteps", 0f), ("_ClearCoat", 1f), ("_ClearCoatSmoothness", 0.95f), ("_Shade1Soft", 0.25f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.55f, 0.56f, 0.66f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0.08f)) } },
            new Preset { Environment = true, Name = "船体", Tooltip = "船・艇の塗装した鋼板。つやは控えめで、継ぎ目や水ぎわに錆びと汚れが出る(錆び 0.42・汚れ 0.35)。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0.4f), ("_ReflectionStrength", 0.5f), ("_ReflectionSteps", 0f), ("_Shade1Soft", 0.25f),
                    ("_UseFx", 1f), ("_DirtReceive", 1f), ("_RustAmount", 0.42f), ("_RustScale", 6f), ("_DirtAmount", 0.35f), ("_DirtScale", 5f), ("_FxBump", 0.6f)),
                Colors = new[] { ("_Shade1Tint", NeutralShadow), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0f)),
                    ("_RustColor", new Color(0.45f, 0.2f, 0.08f, 1f)), ("_DirtColor", new Color(0.2f, 0.19f, 0.17f, 0.6f)) } },
            new Preset { Environment = true, Name = "航空機の外板", Tooltip = "飛行機の機体。アルミの鈍いつや(金属 0.9・つや 0.6)に、薄い汚れと細い傷(汚れ 0.15・傷 0.15)。",
                Floats = Env(("_Metallic", 0.9f), ("_Smoothness", 0.6f), ("_ReflectionStrength", 1f), ("_ReflectionSteps", 0f), ("_Shade1Soft", 0.3f),
                    ("_UseFx", 1f), ("_DirtReceive", 1f), ("_DirtAmount", 0.15f), ("_DirtScale", 4f), ("_ScratchAmount", 0.15f), ("_ScratchScale", 20f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.6f, 0.62f, 0.68f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0.08f)),
                    ("_DirtColor", new Color(0.15f, 0.14f, 0.13f, 0.5f)), ("_ScratchColor", new Color(0.85f, 0.85f, 0.88f, 0.5f)) } },
            new Preset { Environment = true, Name = "錆びた金属", Tooltip = "放置された鉄。むき出しの金属に赤錆が広がり、錆びた所はざらついて映り込まない(錆び 0.65)。",
                Floats = Env(("_Metallic", 1f), ("_Smoothness", 0.5f), ("_ReflectionStrength", 0.8f), ("_ReflectionSteps", 0f), ("_Shade1Soft", 0.25f),
                    ("_UseFx", 1f), ("_DirtReceive", 1f), ("_RustAmount", 0.65f), ("_RustScale", 8f), ("_FxBump", 0.8f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.5f, 0.5f, 0.56f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0f)),
                    ("_RustColor", new Color(0.45f, 0.2f, 0.08f, 1f)) } },
            new Preset { Environment = true, Name = "汚れた金属", Tooltip = "使い込んだ機械・工具。金属の地に、すす汚れと細い傷。汚れた所は映り込まない(汚れ 0.5・傷 0.3)。",
                Floats = Env(("_Metallic", 1f), ("_Smoothness", 0.6f), ("_ReflectionStrength", 0.9f), ("_ReflectionSteps", 0f), ("_Shade1Soft", 0.25f),
                    ("_UseFx", 1f), ("_DirtReceive", 1f), ("_DirtAmount", 0.5f), ("_DirtScale", 10f), ("_ScratchAmount", 0.3f), ("_ScratchScale", 14f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.5f, 0.5f, 0.56f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", NoSpec), ("_RimColor", new Color(1f, 1f, 1f, 0f)),
                    ("_DirtColor", new Color(0.12f, 0.1f, 0.09f, 0.85f)), ("_ScratchColor", new Color(0.85f, 0.82f, 0.78f, 0.8f)) } },
            new Preset { Environment = true, Name = "ゴム・タイヤ", Tooltip = "タイヤ・ゴムホース・靴底。黒く鈍い、広くぼけたつや。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0.1f), ("_ReflectionStrength", 0.5f), ("_ReflectionSteps", 0f), ("_Shade1Soft", 0.3f), ("_SpecularSize", 0.15f), ("_SpecularSoft", 0.35f), ("_RimFalloff", 3f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.5f, 0.5f, 0.55f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0.12f)), ("_RimColor", new Color(1f, 1f, 1f, 0.06f)) } },
            new Preset { Environment = true, Name = "陶器", Tooltip = "食器・花瓶・タイル。やわらかい影の上に、透明なうわぐすりの鋭いつや。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0f), ("_ReflectionStrength", 0.8f), ("_ReflectionSteps", 0f), ("_ClearCoat", 0.9f), ("_ClearCoatSmoothness", 0.95f), ("_Shade1Soft", 0.3f)),
                Colors = new[] { ("_Shade1Tint", new Color(0.76f, 0.76f, 0.84f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1f, 1f, 1f, 0f)) } },
            new Preset { Environment = true, Name = "金", Tooltip = "金・真鍮(装飾・仏具・メダル)。メインカラーも金色になる。",
                Floats = Env(("_Metallic", 1f), ("_Smoothness", 0.9f), ("_ReflectionStrength", 1.3f), ("_ReflectionSteps", 0f), ("_Shade1Soft", 0.3f)),
                Colors = new[] { ("_BaseColor", new Color(1f, 0.77f, 0.34f, 1f)), ("_Shade1Tint", new Color(0.72f, 0.52f, 0.4f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1f, 0.9f, 0.6f, 0.15f)) } },
            new Preset { Environment = true, Name = "銅", Tooltip = "銅・ブロンズ(鍋・配管・銅像)。メインカラーも銅色になる。",
                Floats = Env(("_Metallic", 1f), ("_Smoothness", 0.84f), ("_ReflectionStrength", 1.2f), ("_ReflectionSteps", 0f), ("_Shade1Soft", 0.3f)),
                Colors = new[] { ("_BaseColor", new Color(0.95f, 0.6f, 0.46f, 1f)), ("_Shade1Tint", new Color(0.6f, 0.45f, 0.45f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1f, 0.8f, 0.7f, 0.12f)) } },
            new Preset { Environment = true, Name = "雪", Tooltip = "積もった雪。影は青くやわらかく、粒が細かくきらめく。メインカラーも白くなる。",
                Floats = Env(("_Metallic", 0f), ("_Smoothness", 0f), ("_ReflectionStrength", 0f), ("_Shade1Soft", 0.5f), ("_LightCeiling", 1.05f), ("_GlitterScale", 300f), ("_GlitterSize", 0.25f), ("_GlitterDensity", 0.5f), ("_GlitterSharpness", 16f), ("_GlitterShadeMask", 0.8f)),
                Colors = new[] { ("_BaseColor", new Color(0.88f, 0.92f, 0.97f, 1f)), ("_Shade1Tint", new Color(0.72f, 0.81f, 0.96f, 1f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0f)), ("_RimColor", new Color(1f, 1f, 1f, 0.15f)), ("_GlitterTint", new Color(2f, 2f, 2.1f, 1f)) } },
            new Preset { Environment = true, Name = "氷", Tooltip = "氷・つらら。半透明で後ろがゆがみ、縁が白く光る。色と透け具合はメインカラー(A)で。URP の Opaque Texture をオンにする。",
                Floats = Env(("_RenderMode", 2f), ("_Metallic", 0f), ("_Smoothness", 0.9f), ("_ReflectionStrength", 0.9f), ("_ReflectionSteps", 0f), ("_RefractionStrength", 0.35f), ("_RefractionDispersion", 0.05f), ("_Shade1Soft", 0.3f), ("_LightFloor", 0.4f), ("_SpecularSize", 0.03f), ("_SpecularSoft", 0.02f), ("_RimFalloff", 1.8f), ("_RimSoft", 0.5f)),
                Colors = new[] { ("_BaseColor", new Color(0.78f, 0.92f, 1f, 0.45f)), ("_Shade1Tint", new Color(0.75f, 0.88f, 1f, 0.6f)), ("_Shade2Tint", new Color(1f, 1f, 1f, 0f)), ("_SpecularColor", new Color(1f, 1f, 1f, 0.8f)), ("_RimColor", new Color(0.95f, 0.98f, 1f, 0.6f)) } },
        };

        /// <summary>名前でプリセットを当てる(ツール用)。見つかれば true。</summary>
        public static bool ApplyPreset(Material material, string name)
        {
            foreach (Preset[] row in new[] { Presets, CharacterSurfacePresets, EnvironmentPresets, SurfacePresets, AdditivePresets, FinishPresets })
                foreach (Preset p in row)
                    if (p.Name == name) { p.Apply(material); Apply(material); return true; }
            return false;
        }

        /// <summary>描画モードに合わせて、ブレンド・ZWrite・描画順・キーワード・パスの有効/無効を揃える。</summary>
        private static readonly string[] LiteOff =
        {
            "_SHADOW_RAMP", "_GALAXY_FX", "_DISSOLVE", "_DEPTH_RIM", "_CREVICE_AO", "_CONTACT_SHADOW", "_FACE_SDF", "_ANIME", "_TRIPLANAR", "_NORMALMAP", "_METALLICGLOSSMAP",
            "_EMISSION2", "_SHADOW2ND", "_GLOSSY", "_ADDLIGHT", "_MATCAP", "_SHADOW3RD", "_ANISOTROPY", "_BACKLIGHT", "_MATCAP2", "_NORMALMAP2", "_LAYER1", "_LAYER2", "_LAYER3",
            "_HAIR_SHADOW", "_GLITTER", "_MICRO", "_REFRACTION", "_NEAR_FADE", "_NET_DENT", "_SSS", "_SHEER",
        };

        private static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on) material.EnableKeyword(keyword); else material.DisableKeyword(keyword);
        }

        public static void Apply(Material material)
        {
            int mode = Mathf.RoundToInt(material.GetFloat("_RenderMode"));
            bool transparent = mode == 2;
            bool cutout = mode == 1;
            material.SetFloat("_SrcBlend", (float)(transparent ? BlendMode.SrcAlpha : BlendMode.One));
            material.SetFloat("_DstBlend", (float)(transparent ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            material.SetFloat("_ZWrite", transparent ? 0f : 1f);
            material.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            if (material.HasProperty("_AlphaToMask")) material.SetFloat("_AlphaToMask", cutout ? 1f : 0f); // 切り抜きの縁を MSAA でなめらかに
            if (cutout) material.EnableKeyword("_ALPHATEST_ON"); else material.DisableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", transparent ? "Transparent" : cutout ? "TransparentCutout" : "Opaque");
            int baseQueue = (int)(transparent ? RenderQueue.Transparent : cutout ? RenderQueue.AlphaTest : RenderQueue.Geometry);
            bool stencilReader = material.GetFloat("_StencilComp") == (float)CompareFunction.NotEqual && !transparent;
            int offset = material.HasProperty("_QueueOffset") ? Mathf.RoundToInt(material.GetFloat("_QueueOffset")) : 0;
            // 顔の肌は先に描く。後だと、顔の後ろに隠れる髪・頭の中まで全部塗ることになる
            bool faceFirst = !transparent && !stencilReader && offset == 0 && (material.GetFloat("_FaceShading") > 0f || material.GetFloat("_FaceSphere") > 0f);
            material.renderQueue = baseQueue + (stencilReader ? 1 : 0) + offset - (faceFirst ? 10 : 0); // ステンシルで「透かす」側は書き込む側の後に、重ねた文字・デカールは「描画順のずらし」ぶん後に描く
            // テクスチャが入っているときだけ使う機能(入っていなければ計算しない)
            SetKeyword(material, "_SHADOW_RAMP", material.GetTexture("_ShadowRampTex") != null);
            // ランプの部位分け・ハイライトのランプはキーワードを増やさず値で切り替える(切り替えでコンパイルが走らない)
            if (material.HasProperty("_RampIdOn")) material.SetFloat("_RampIdOn", material.GetTexture("_RampIdMap") != null ? 1f : 0f);
            if (material.HasProperty("_ShadeMapOn")) material.SetFloat("_ShadeMapOn", material.GetTexture("_ShadeMap") != null ? 1f : 0f);
            if (material.HasProperty("_SpecularRampOn")) material.SetFloat("_SpecularRampOn", material.GetTexture("_SpecularRampTex") != null ? 1f : 0f);
            // トグル式の機能(プリセットやスクリプトから値だけ変えたときも、キーワードを合わせる)
            SetKeyword(material, "_GALAXY_FX", material.GetFloat("_UseFx") > 0.5f);
            SetKeyword(material, "_DISSOLVE", material.GetFloat("_UseDissolve") > 0.5f);
            if (material.HasProperty("_DissolveNoiseTexOn")) material.SetFloat("_DissolveNoiseTexOn", material.GetTexture("_DissolveNoise") != null ? 1f : 0f); // テクスチャを入れたらそれで消す
            SetKeyword(material, "_DEPTH_RIM", material.GetFloat("_DepthRim") > 0.5f);
            if (material.HasProperty("_CreviceAO")) SetKeyword(material, "_CREVICE_AO", material.GetFloat("_CreviceAO") > 0.5f);
            if (material.HasProperty("_ContactShadow")) SetKeyword(material, "_CONTACT_SHADOW", material.GetFloat("_ContactShadow") > 0.5f);
            SetKeyword(material, "_FACE_SDF", material.GetFloat("_UseFaceSdf") > 0.5f);
            if (material.HasProperty("_AnimeMode")) SetKeyword(material, "_ANIME", material.GetFloat("_AnimeMode") > 0.5f);
            SetKeyword(material, "_TRIPLANAR", material.GetFloat("_UseTriplanar") > 0.5f);
            SetKeyword(material, "_NORMALMAP", material.GetTexture("_BumpMap") != null);
            SetKeyword(material, "_METALLICGLOSSMAP", material.GetTexture("_MetallicGlossMap") != null);
            SetKeyword(material, "_EMISSION2", material.GetTexture("_Emission2Map") != null);
            // 値が「効かない」機能は外す(計算もビルドもしない)
            SetKeyword(material, "_FACE", material.GetFloat("_FaceShading") > 0f || material.GetFloat("_FaceSphere") > 0f);
            SetKeyword(material, "_SHADOW2ND", material.GetColor("_Shade2Tint").a > 0f);
            SetKeyword(material, "_GLOSSY", material.GetFloat("_Metallic") > 0f || material.GetFloat("_Smoothness") > 0f || (material.HasProperty("_ClearCoat") && material.GetFloat("_ClearCoat") > 0f) || (material.HasProperty("_VelvetColor") && material.GetColor("_VelvetColor").a > 0f));
            SetKeyword(material, "_ADDLIGHT", material.GetFloat("_AdditionalLightStrength") > 0f);
            SetKeyword(material, "_SPECULAR", material.GetColor("_SpecularColor").a > 0f);
            SetKeyword(material, "_RIMLIGHT", material.GetColor("_RimColor").a > 0f || (material.HasProperty("_RimOppositeColor") && material.GetColor("_RimOppositeColor").a > 0f));
            SetKeyword(material, "_MATCAP", material.GetTexture("_MatCapTex") != null && material.GetColor("_MatCapColor").a > 0f);
            SetKeyword(material, "_COLORADJUST", Mathf.Abs(material.GetFloat("_HueShift")) > 1e-4f || Mathf.Abs(material.GetFloat("_Saturation") - 1f) > 1e-4f || Mathf.Abs(material.GetFloat("_Brightness") - 1f) > 1e-4f || Mathf.Abs(material.GetFloat("_Gamma") - 1f) > 1e-4f);
            SetKeyword(material, "_SHADOW3RD", material.GetColor("_Shade3Tint").a > 0f);
            SetKeyword(material, "_ANISOTROPY", material.GetColor("_AnisoColor").a > 0f || (material.HasProperty("_Aniso2Color") && material.GetColor("_Aniso2Color").a > 0f));
            SetKeyword(material, "_BACKLIGHT", material.GetColor("_BackLightTint").a > 0f);
            SetKeyword(material, "_MATCAP2", material.GetTexture("_MatCap2Tex") != null && material.GetColor("_MatCap2Color").a > 0f);
            SetKeyword(material, "_NORMALMAP2", material.GetTexture("_Bump2Map") != null);
            Color emission = material.GetColor("_EmissionColor"), emission2 = material.GetColor("_Emission2Color");
            SetKeyword(material, "_EMISSION", emission.maxColorComponent > 0f || (material.GetTexture("_Emission2Map") != null && emission2.maxColorComponent > 0f));
            // 発光があればライトマップへ焼く(既定の EmissiveIsBlack のままだと、焼くときに Meta パスの発光が使われない)
            material.globalIlluminationFlags = material.IsKeywordEnabled("_EMISSION") ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            for (int i = 1; i <= 3; i++) SetKeyword(material, "_LAYER" + i, material.GetTexture($"_Layer{i}Tex") != null);
            SetKeyword(material, "_HAIR_SHADOW", material.GetFloat("_HairShadowReceive") > 0f);
            SetKeyword(material, "_EYE", material.GetFloat("_UseEye") > 0.5f);
            if (material.HasProperty("_MicroKind")) SetKeyword(material, "_MICRO", material.GetFloat("_MicroKind") > 0.5f && material.GetFloat("_MicroStrength") > 0f);
            SetKeyword(material, "_GLITTER", material.GetColor("_GlitterTint").a > 0f);
            SetKeyword(material, "_REFRACTION", transparent && material.GetFloat("_RefractionStrength") > 0f);
            SetKeyword(material, "_NEAR_FADE", material.GetFloat("_UseNearFade") > 0.5f);
            if (material.HasProperty("_UseNetDent")) SetKeyword(material, "_NET_DENT", material.GetFloat("_UseNetDent") > 0.5f);
            if (material.HasProperty("_UseSss")) SetKeyword(material, "_SSS", material.GetFloat("_UseSss") > 0.5f && material.GetColor("_SssColor").a > 0f);
            if (material.HasProperty("_UseSheer")) SetKeyword(material, "_SHEER", material.GetFloat("_UseSheer") > 0.5f && material.GetFloat("_SheerAmount") > 0f);
            if (material.HasProperty("_LiteMode") && material.GetFloat("_LiteMode") > 0.5f)
                foreach (string keyword in LiteOff) material.DisableKeyword(keyword);
            material.SetShaderPassEnabled("SRPDefaultUnlit", !transparent && material.GetFloat("_OutlineWidth") > 0f); // 輪郭線(太さ 0 なら描画そのものをしない)
            material.SetShaderPassEnabled("ShadowCaster", !transparent);
            material.SetShaderPassEnabled("DepthOnly", !transparent);
            material.SetShaderPassEnabled("DepthNormals", !transparent);
            GalaxyToonDepthRequest.Add(material);
        }
    }
}
