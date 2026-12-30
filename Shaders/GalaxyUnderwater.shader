// 水中の見え方: 水に入ったカメラの画面全体に、水の色・光の筋・集光模様・ゆらぎを掛ける。水から出た直後はレンズを水が流れる。
Shader "Hidden/GalaxyToon/Underwater"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            Name "GalaxyUnderwater"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "GalaxyWaterCommon.hlsl"

            float4 _UnderwaterParams; // x=レンズの水 y=光の筋 z=ゆらぎ w=境目の太さ(m)

            float3 WorldAt(float2 uv, float raw)
            {
                #if !UNITY_REVERSED_Z
                    raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                return ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
            }

            half3 Scene(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, saturate(uv)).rgb; }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float t = _GalaxyWaterPlane.z;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                #if UNITY_REVERSED_Z
                    float3 nearWS = WorldAt(uv, 1.0);
                #else
                    float3 nearWS = WorldAt(uv, 0.0); // WorldAt が -1〜1 に直す(UNITY_NEAR_CLIP_VALUE を渡すと二重になる)
                #endif
                float above = nearWS.y - GalaxyWaterHeight(nearWS.xz);
                bool inside = GalaxyWaterInside(nearWS.xz);
                bool under = inside && above < 0.0;

                // レンズを流れる水: 縦に伸びた筋と粒で景色を曲げる
                half lens = 0;
                UNITY_BRANCH if (_UnderwaterParams.x > 0.001 && !under)
                {
                    float2 p = float2(uv.x * aspect, uv.y);
                    float n = GalaxyWaterNoise(float2(p.x * 9.0, p.y * 1.6 + t * 1.3)) * 0.65 + GalaxyWaterNoise(float2(p.x * 23.0, p.y * 4.0 + t * 2.1)) * 0.35;
                    float nx = GalaxyWaterNoise(float2(p.x * 9.0 + 0.25, p.y * 1.6 + t * 1.3)) * 0.65 + GalaxyWaterNoise(float2(p.x * 23.0 + 0.25, p.y * 4.0 + t * 2.1)) * 0.35;
                    float ny = GalaxyWaterNoise(float2(p.x * 9.0, p.y * 1.6 + 0.2 + t * 1.3)) * 0.65 + GalaxyWaterNoise(float2(p.x * 23.0, p.y * 4.0 + 0.2 + t * 2.1)) * 0.35;
                    lens = smoothstep(0.75 - _UnderwaterParams.x * 0.6, 0.95 - _UnderwaterParams.x * 0.6, n);
                    uv += float2(n - nx, n - ny) * lens * 0.22;
                }

                if (under)
                    uv += float2(sin(uv.y * 21.0 + t * 1.9) + sin(uv.y * 9.0 - t * 1.1), cos(uv.x * 17.0 + t * 1.5)) * 0.0011 * _UnderwaterParams.z;

                half3 color = Scene(uv);
                if (lens > 0.001h) color += lens * 0.05h;

                Light sun = GetMainLight();
                half3 ambient = SampleSH(float3(0, 1, 0));
                if (under)
                {
                    float3 end = WorldAt(uv, SampleSceneDepth(uv));
                    float3 ray = end - nearWS;
                    float len = length(ray);
                    ray /= max(len, 1e-4);
                    float bottom = len;
                    // 水面で切る
                    if (ray.y > 1e-4) len = min(len, -above / ray.y);
                    bool hitsScene = len >= bottom - 0.02;
                    len = min(len, 60.0);
                    half3 through = GalaxyWaterTransmit(len);
                    half murk = 1.0h - exp(-(half)len * (_GalaxyWaterShallow.a * 0.8h + 0.02h));
                    half3 body = _GalaxyWaterShallow.rgb * (ambient + sun.color * 0.5h);
                    if (hitsScene)
                    {
                        float depthBelow = max(_GalaxyWaterPlane.x - end.y, 0.0);
                        half shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(end));
                        half caustic = (half)GalaxyWaterCausticsAt(end, sun.direction) * shadow;
                        color += (color * 2.4h + 0.05h) * sun.color * caustic * saturate(1.1h - Luminance(color)) * exp(-(half)depthBelow * 0.35h);
                    }
                    color = lerp(color * through, body, murk);

                    // 光の筋
                    float jitter = InterleavedGradientNoise(i.positionCS.xy, 0);
                    half shaft = 0;
                    float reach = min(len, 6.0);
                    [loop] for (int k = 0; k < 14; k++)
                    {
                        float3 p = nearWS + ray * (reach * (k + jitter) / 14.0);
                        float d = _GalaxyWaterPlane.x - p.y;
                        float2 at = p.xz + sun.direction.xz / max(sun.direction.y, 0.25) * d;
                        at += _GalaxyWaterFlow.xy;
                        float s = GalaxyWaterNoise(at * 3.2 + t * 0.35) * GalaxyWaterNoise(at * 5.7 - t * 0.27);
                        shaft += (half)(smoothstep(0.28, 0.75, s) * exp(-max(d, 0.0) * 0.5));
                    }
                    shaft *= reach / 14.0;
                    color += sun.color * lerp(half3(1, 1, 1), _GalaxyWaterShallow.rgb, 0.5h) * shaft * _UnderwaterParams.y * 0.55h;
                }

                // 水面がレンズを横切る線
                if (inside)
                {
                    float band = max(_UnderwaterParams.w, 1e-4);
                    half meniscus = 1.0h - (half)smoothstep(0.0, 1.0, abs(above) / band);
                    half3 lift = lerp(_GalaxyWaterShallow.rgb, half3(1, 1, 1), 0.55h) * (ambient * 0.6h + sun.color * 0.35h);
                    color = lerp(color, lerp(Scene(uv + float2(0, meniscus * 0.03)), lift, 0.45h), meniscus * 0.85h);
                }
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
