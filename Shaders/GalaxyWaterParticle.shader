// 水の粒: しぶき・しずく・泡・雨の筋・湯気・光の粒。Particle System のマテリアルに使う。
Shader "GalaxyShader/WaterParticle"
{
    Properties
    {
        [Enum(Drop, 0, Bubble, 1, Streak, 2, Mist, 3, Glow, 4, Lump, 5)] _Kind("種類 (しずく・泡・雨の筋・湯気・光の粒・投げた水)", Float) = 0
        [HDR] _Color("色", Color) = (1, 1, 1, 1)
        _Lit("光の色を受ける", Range(0, 1)) = 0.6
        _SoftDepth("物との境目をぼかす距離 (m)", Range(0, 2)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "GalaxyWaterCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _Kind;
            half _Lit;
            half _SoftDepth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = i.color;
                o.uv = i.uv * 2.0 - 1.0;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.uv);
                half3 light = lerp(half3(1, 1, 1), GetMainLight().color + SampleSH(float3(0, 1, 0)), _Lit);
                half4 c = _Color * i.color;
                half alpha;
                half3 add = 0;
                if (_Kind < 0.5h)
                {
                    alpha = (half)(smoothstep(1.0, 0.8, r) * lerp(0.35, 0.9, smoothstep(0.35, 0.9, r)));
                    add = (half)smoothstep(0.34, 0.18, length(i.uv - float2(-0.3, 0.35)));
                    alpha = max(alpha, add.x);
                }
                else if (_Kind < 1.5h)
                {
                    alpha = (half)(smoothstep(1.0, 0.88, r) * lerp(0.12, 0.8, smoothstep(0.55, 0.92, r)));
                    add = (half)smoothstep(0.3, 0.12, length(i.uv - float2(-0.35, 0.4)));
                    alpha = max(alpha, add.x * 0.9h);
                }
                else if (_Kind < 2.5h)
                {
                    alpha = (half)(smoothstep(1.0, 0.0, abs(i.uv.x)) * smoothstep(1.0, 0.2, abs(i.uv.y)));
                }
                else if (_Kind > 4.5h)
                {
                    // 投げた水: 粒ごとに形の違う、ちぎれたかたまり(頂点の色 R = 形の番号)
                    float2 at = i.uv * 1.5 + i.color.r * 61.0;
                    float2 e = float2(0.12, 0);
                    float n0 = GalaxyWaterNoise(at), nx = GalaxyWaterNoise(at + e.xy), ny = GalaxyWaterNoise(at + e.yx);
                    float body = 1.0 - r - (n0 - 0.3) * 0.75;
                    float2 slope = (float2(nx, ny) - n0) / e.x * 0.75 + i.uv / max(r, 0.05) * r;
                    half rim = (half)smoothstep(0.35, 0.02, body);
                    add = (half)(smoothstep(0.78, 0.97, dot(normalize(float3(slope, 0.55)), normalize(float3(-0.5, 0.7, 0.6)))) * 0.9);
                    alpha = (half)smoothstep(0.0, 0.1, body) * max(lerp(0.05h, 0.26h, rim), add.x * 0.8h);
                    c.rgb = _Color.rgb * lerp(half3(0.62, 0.8, 0.9), half3(1, 1, 1), rim);
                }
                else if (_Kind > 3.5h)
                {
                    alpha = (half)(smoothstep(0.28, 0.12, r) + pow(saturate(1.0 - r), 2.5) * 0.5);
                }
                else
                {
                    float t = _Time.y;
                    float n = GalaxyWaterNoise(i.positionWS.xy * 1.7 + float2(t * 0.1, -t * 0.22)) * 0.6 + GalaxyWaterNoise(i.positionWS.zy * 3.9 - float2(t * 0.13, t * 0.3)) * 0.4;
                    alpha = (half)(saturate(1.0 - r * r) * smoothstep(0.2, 0.85, n));
                }
                if (_SoftDepth > 0.001h && unity_OrthoParams.w < 0.5)
                {
                    float scene = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                    alpha *= (half)saturate((scene + TransformWorldToView(i.positionWS).z) / _SoftDepth);
                }
                return half4(MixFog(c.rgb * light + add * 0.8h, (half)InitializeInputDataFog(float4(i.positionWS, 1.0), 0.0)), saturate(alpha * c.a));
            }
            ENDHLSL
        }
    }
}
