// GalaxyToon  Author: @matechagame
// GalaxyShader/ToonFur: ファー(毛並み)。GalaxyToonFur が同じメッシュを何層も重ねて描く(シェル法)。
// 各層は法線方向へ少し浮かせ、UV のマスごとに1本の毛(上の層ほど細く・少なく)を切り抜く。根元は暗く、毛先は明るく。
// 重力・動きで毛先がなびく(_FurForce)。光・落ち影・Volume・後ろの光は GalaxyShader/Toon と同じ物を同じ名前の項目で受けるので、体と毛の明るさがそろう。
Shader "GalaxyShader/ToonFur"
{
    Properties
    {
        [MainTexture] _BaseMap("毛の色 (テクスチャ)", 2D) = "white" {}
        [MainColor] _BaseColor("毛の色", Color) = (1, 1, 1, 1)
        _Cutoff("テクスチャの透明部分を切る (A のしきい値)", Range(0, 1)) = 0.5
        [NoScaleOffset] _FurMask("毛の生える所 (R。白=生える)", 2D) = "white" {}
        _FurLength("毛の長さ (cm)", Range(0, 10)) = 1.5
        _FurDensity("毛の密度 (UV 1 あたりの本数)", Range(10, 2000)) = 400
        _FurThickness("毛の太さ", Range(0.1, 1)) = 0.5
        _FurGravity("重力で垂れる", Range(0, 1)) = 0.3
        _FurRootDark("根元の暗さ", Range(0, 1)) = 0.5
        _FurTipColor("毛先の色 (A=混ぜる強さ)", Color) = (1, 1, 1, 0.3)
        _Shade1Tint("影の色", Color) = (0.82, 0.76, 0.85, 1)
        _Shade1Edge("影の境界", Range(0, 1)) = 0.5
        _Shade1Soft("影のぼかし", Range(0, 1)) = 0.15
        [HDR] _RimColor("毛先の縁の光 (A=強さ)", Color) = (1, 1, 1, 0.3)
        [Enum(CharacterLight, 0, SceneMainLight, 1)] _LightSource("主光源", Float) = 0
        _AmbientStrength("環境光の強さ", Range(0, 1)) = 0
        _AdditionalLightStrength("追加ライトの強さ", Range(0, 1)) = 0
        _CastShadowAmount("ほかの物の影を受ける", Range(0, 1)) = 0
        _LightFloor("明るさの下限", Range(0, 1)) = 0.05
        _LightCeiling("明るさの上限", Range(0, 10)) = 1
        [HideInInspector] _FurShell("層 (0=根元 1=毛先。GalaxyToonFur が入れる)", Float) = 0
        [HideInInspector] _FurForce("なびく向き (ワールド。GalaxyToonFur が入れる)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest+10" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN // 影のぼかしの段は無し(毛のざらつきで縁が隠れる)
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma dynamic_branch_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_FurMask); SAMPLER(sampler_linear_repeat);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff;
                half _FurLength;
                half _FurDensity;
                half _FurThickness;
                half _FurGravity;
                half _FurRootDark;
                half4 _FurTipColor;
                half4 _Shade1Tint;
                half _Shade1Edge;
                half _Shade1Soft;
                half4 _RimColor;
                half _LightSource;
                half _AmbientStrength;
                half _AdditionalLightStrength;
                half _CastShadowAmount;
                half _LightFloor;
                half _LightCeiling;
                half _FurShell;
                float4 _FurForce;
            CBUFFER_END

            #include "GalaxyToonGlobals.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; half fogFactor : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            float2 Hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float t = _FurShell;
                float len = _FurLength * 0.01;
                // 法線方向へ浮かせ、毛先ほど重力・動きの向きへ曲がる(t^2)
                positionWS += normalWS * (len * t);
                positionWS += (float3(0, -1, 0) * _FurGravity + _FurForce.xyz) * (len * t * t);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.normalWS = normalWS;
                o.positionWS = positionWS;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            /// 毛の切り抜き(正=残す): マスごとに1本。高さがランダムで、層が上がるほど細く、届かない毛は消える。weight=この密度の毛の断面積の割合
            float FurStrand(float2 uv, float density, float weight, float t, half mask)
            {
                float2 p = uv * density;
                float2 cell = floor(p);
                float2 rnd = Hash22(cell);
                float2 center = 0.2 + 0.6 * Hash22(cell + 7.3);
                float height = (0.4 + 0.6 * rnd.x) * mask;
                float radius = _FurThickness * 0.5 * (1.0 - t * 0.85) * (0.6 + 0.4 * rnd.y) * sqrt(weight);
                return min(height - t, radius - length(frac(p) - center));
            }

            /// キャラ専用のシャドウマップの影(1=光 0=影)。毛のざらつきで縁が隠れるので 1 回だけ比べる(本体の 16 回は、層の数だけ掛かって重い)
            half FurCharacterShadow(float3 positionWS, half3 normal)
            {
                if (_GalaxyCharShadowParams.w < 0.5) return 1.0h;
                float texel = _GalaxyCharShadowParams.y / max(length(_GalaxyCharShadowMatrix[0].xyz), 1e-5);
                float4 coord = mul(_GalaxyCharShadowMatrix, float4(positionWS + normal * max(0.005, texel * 4.0), 1.0));
                coord.xyz /= max(coord.w, 1e-5);
                if (any(coord.xy < 0) || any(coord.xy > 1)) return 1.0h;
                return lerp(1.0h, (half)SAMPLE_TEXTURE2D_SHADOW(_GalaxyCharShadowMap, sampler_LinearClampCompare, coord.xyz), (half)_GalaxyCharShadowParams.x);
            }

            /// 追加ライト(点光源・スポット)の明るさ。影1の境界で切り、N・L で落とす(本体と同じ)
            half3 FurAdditionalLights(float3 positionWS, half3 normal, float4 positionCS)
            {
                half3 sum = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0; // LIGHT_LOOP_BEGIN(クラスターライティング)がこの名前を読む
                    inputData.positionWS = positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
                    uint pixelLightCount = GetAdditionalLightsCount();
                    #define FUR_ADD_LIGHT(i) { Light light = GalaxyToonAdditionalLight(i, positionWS); half ndl = dot(normal, light.direction); \
                        sum += GalaxyScaleLight(light.color, light.distanceAttenuation * smoothstep(_Shade1Edge - _Shade1Soft * 0.5h, _Shade1Edge + _Shade1Soft * 0.5h, ndl * 0.5h + 0.5h) * saturate(ndl), 10.0h); } // 10 は本体の「追加ライトの明るさの上限」の初期値
                    #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++) FUR_ADD_LIGHT(dirIndex)
                    #endif
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        FUR_ADD_LIGHT(lightIndex)
                    LIGHT_LOOP_END
                #endif
                return sum;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // 毛のマスが画面で 6 画素より細かくなったら、密度を半分ずつ粗くする(毛の太さはマスの 1/4 ほど。画素ごとに別の毛を拾うと、遠くで砂嵐のようにちらつく)。
                // 段の間は 2 つの密度を混ぜる。縦横で変化の小さい方で決めるので、近くの輪郭(面が寝ている所)は粗くならない
                float2 dx = ddx(input.uv) * _FurDensity, dy = ddy(input.uv) * _FurDensity;
                float cellsPerPixel = abs(dx.x * dy.y - dx.y * dy.x) / max(max(length(dx), length(dy)), 1e-6);
                float level = log2(max(cellsPerPixel * 6.0, 1.0));
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(albedo.a - _Cutoff);
                float t = _FurShell;
                half mask = SAMPLE_TEXTURE2D(_FurMask, sampler_linear_repeat, input.uv).r;
                float density = _FurDensity * exp2(-floor(level));
                clip(max(FurStrand(input.uv, density, 1.0 - frac(level), t, mask), FurStrand(input.uv, density * 0.5, frac(level), t, mask)));

                // トゥーンの明るさ(キャラ専用ライトがあればそれ)
                Light main = GetMainLight();
                half3 lightDir = main.direction; half3 lightColor = GalaxyLightLayerOff(main.layerMask) ? 0.0h : main.color;
                if (_LIGHT_COOKIES) lightColor *= SampleMainLightCookie(input.positionWS);
                if (_LightSource < 0.5h && dot(GalaxyToonLightDir(), GalaxyToonLightDir()) > 1e-4) { lightDir = normalize(GalaxyToonLightDir()); lightColor = GalaxyToonLightColor(); }
                half3 normal = normalize(input.normalWS);
                lightColor += SampleSH(half3(0, 0, 0)) * _AmbientStrength;
                lightColor = max(lightColor * min(1.0h, _LightCeiling / max(max(lightColor.r, lightColor.g), max(lightColor.b, 1e-3h))), _LightFloor); // 上限では色味を保って暗くする(本体と同じ)
                half lambert = saturate(dot(normal, lightDir) * 0.5h + 0.5h) * FurCharacterShadow(input.positionWS, normal);
                UNITY_BRANCH if (_CastShadowAmount > 0.0h && !GalaxyLightLayerOff(main.layerMask))
                    lambert *= lerp(1.0h, GetMainLight(TransformWorldToShadowCoord(input.positionWS), input.positionWS, half4(1, 1, 1, 1)).shadowAttenuation, _CastShadowAmount);
                half lit = smoothstep(_Shade1Edge - _Shade1Soft * 0.5h, _Shade1Edge + _Shade1Soft * 0.5h, lambert);
                lit = lerp(lit, 1.0h, _GalaxyShadeFade);
                UNITY_BRANCH if (_AdditionalLightStrength > 0.0h)
                {
                    lightColor += FurAdditionalLights(input.positionWS, normal, input.positionCS) * _AdditionalLightStrength;
                    lightColor *= min(1.0h, _LightCeiling / max(max(lightColor.r, lightColor.g), max(lightColor.b, 1e-3h))); // 足した後の明るさも上限まで(本体と同じ)
                }
                half3 color = lerp(albedo.rgb * _Shade1Tint.rgb, albedo.rgb, lit);
                color = lerp(color, _FurTipColor.rgb, t * t * _FurTipColor.a);       // 毛先の色
                color *= lerp(1.0h - _FurRootDark, 1.0h, t);                          // 根元は暗い(毛の重なりの影)
                half3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                half rim = pow(saturate(1.0h - dot(normal, viewDir)), 3.0h) * t * _RimColor.a;
                color = color * lightColor + _RimColor.rgb * rim * lightColor;
                // 後ろからの光: 本体の縁の光が、毛の所で途切れないように
                half backEdge = pow(saturate(1.0h - abs(dot(normal, viewDir))), 1.5h) * saturate(dot(normal, (half3)normalize(_GalaxyBackLightDir.xyz + float3(0, 1e-5, 0))) + 0.2h);
                color += lerp(half3(1, 1, 1), albedo.rgb, 0.5h) * _GalaxyBackLightColor.rgb * (_GalaxyBackLightColor.a * smoothstep(0.3h, 0.36h, backEdge));
                color = GalaxyVolumeApply(color, lit);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
