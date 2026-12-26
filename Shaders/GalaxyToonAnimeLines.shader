// アニメ調の画面処理。
// Pass 0: 内側の線。深度の差（重なり：襟・髪の束・スカートの段）と、法線の差（折れ目）で線を描く。線の色は手前の色を暗く・鮮やかにした色（黒い線にしない）。
// Pass 1: ディフュージョン。明るい所をぼかして薄く重ねる（アニメの撮影処理の柔らかい光。ブルームとは別）。
Shader "Hidden/GalaxyToon/AnimeLines"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

        float _LineWidth;        // 線の太さ（ピクセル）
        float _DepthThreshold;   // 深度の差のしきい値（奥行きに対する割合）
        float _NormalThreshold;  // 法線の差のしきい値（1 - dot）
        float _LineStrength;     // 線の濃さ
        float _CreaseStrength;   // 折れ目の線の濃さ
        float _LineDarken;       // 線の色の明るさ（手前の色に掛ける）
        float _LineSaturate;     // 線の色の鮮やかさ
        float _MaxDepth;         // これより奥（背景）は線を描かない（m）
        float _GlowStrength;     // ディフュージョンの強さ
        float _GlowRadius;       // ディフュージョンの広がり（ピクセル）
        float _GlowThreshold;    // ディフュージョンが始まる明るさ
        float _DistanceFalloff;  // 遠くで細くする量（0 = いつも同じ太さ、1 = 2m より遠いほど距離に反比例して細く）
        float _ShadowThick;      // 影側を太く、光の当たる側を細くする量
        float _GalaxyHasFinalDepth; // 半透明のあとのカメラの深度（_GalaxyFinalDepth）があるか
        TEXTURE2D_X_FLOAT(_GalaxyFinalDepth);

        // 深度のテクスチャ（不透明だけ）より手前に、半透明（深度を書く）の物があるか（あれば、その下の線は描かない）
        bool CoveredByTransparent(float2 uv)
        {
            if (_GalaxyHasFinalDepth < 0.5)
            {
                return false;
            }

            float scene = SampleSceneDepth(uv);
            float final = SAMPLE_TEXTURE2D_X(_GalaxyFinalDepth, sampler_PointClamp, uv).r;
            #if UNITY_REVERSED_Z
                return final > scene + 1e-6;
            #else
                return final < scene - 1e-6;
            #endif
        }

        float Eye(float2 uv)
        {
            float raw = SampleSceneDepth(uv);
            return unity_OrthoParams.w > 0.5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw, _ZBufferParams); // 正投影の深度は、もともと奥行きに比例している
        }

        half3 Saturate(half3 c, half amount)
        {
            half l = dot(c, half3(0.299h, 0.587h, 0.114h));
            return max(0.0h, lerp(l.xxx, c, amount));
        }
        ENDHLSL

        Pass
        {
            Name "AnimeLines"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                // 半透明の髪などが手前にある所は、その下の線を描かない
                if (CoveredByTransparent(uv))
                {
                    return color;
                }

                float dc = Eye(uv);
                // 太さ：距離（2m を基準に、遠いほど細く・近いほど太く。0.35〜1.8 倍）と、明るさ（暗い＝影側ほど太く）
                float distanceScale = clamp(pow(2.0 / max(dc, 0.05), _DistanceFalloff), 0.35, 1.8);
                half darkness = 1.0h - saturate(dot(color.rgb, half3(0.299h, 0.587h, 0.114h)) * 1.15h);
                float shadowScale = lerp(1.0, lerp(0.6, 1.6, darkness), _ShadowThick);
                float2 px = _BlitTexture_TexelSize.xy * max(0.5, _LineWidth * distanceScale * shadowScale);

                // 十字の4点
                float2 offsets[4] = { float2(px.x, 0), float2(-px.x, 0), float2(0, px.y), float2(0, -px.y) };
                float nearest = dc;
                float2 nearestUv = uv;
                float depthEdge = 0;
                float creaseEdge = 0;
                float3 nc = SampleSceneNormals(uv);
                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    float2 o = uv + offsets[i];
                    float d = Eye(o);
                    if (d < nearest)
                    {
                        nearest = d;
                        nearestUv = o;
                    }

                    // 重なり：手前（小さい方）に対して、奥行きの割合で差が大きい（遠くほど許す）
                    float diff = abs(d - dc) / max(min(d, dc), 0.05);
                    depthEdge = max(depthEdge, smoothstep(_DepthThreshold, _DepthThreshold * 1.6, diff));
                    // 折れ目：法線の向きの差
                    float3 n = SampleSceneNormals(o);
                    creaseEdge = max(creaseEdge, smoothstep(_NormalThreshold, _NormalThreshold * 1.5, 1.0 - saturate(dot(n, nc))));
                }

                // 背景どうし（キャラのいない所）は描かない
                if (nearest > _MaxDepth)
                {
                    return color;
                }

                float edge = saturate(depthEdge * _LineStrength + creaseEdge * _CreaseStrength);
                // 線の色：手前の側の色を暗く・鮮やかに（アニメの色トレス）
                half3 nearColor = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, nearestUv).rgb;
                half3 lineColor = Saturate(nearColor, _LineSaturate) * _LineDarken;
                color.rgb = lerp(color.rgb, lineColor, edge);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "AnimeDiffusion"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                // 2つの輪で 16 点をぼかす（明るい所だけ）
                half3 sum = 0;
                half weight = 0;
                [unroll]
                for (int ring = 1; ring <= 2; ring++)
                {
                    float r = _GlowRadius * ring * 0.5;
                    [unroll]
                    for (int k = 0; k < 8; k++)
                    {
                        float a = (k + ring * 0.5) * 0.785398;
                        float2 o = uv + float2(cos(a), sin(a)) * r * _BlitTexture_TexelSize.xy;
                        half3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, o).rgb;
                        half l = dot(c, half3(0.299h, 0.587h, 0.114h));
                        half w = 1.0h / ring;
                        sum += c * saturate((l - _GlowThreshold) / max(1e-3h, 1.0h - _GlowThreshold)) * w;
                        weight += w;
                    }
                }

                half3 glow = sum / max(weight, 1e-3h);
                // スクリーン合成（白飛びさせずに柔らかく明るく）。1 を超える光（HDR）には足さない（ふつうの式だと、明るい所ほど暗く・黒くなる）
                color.rgb += glow * _GlowStrength * (1.0h - saturate(color.rgb));
                return color;
            }
            ENDHLSL
        }
    }
}
