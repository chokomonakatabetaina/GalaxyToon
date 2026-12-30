// 波紋と泡の計算(GalaxyWater が使う)。r=高さ g=1 つ前の高さ b=泡
Shader "Hidden/GalaxyToon/WaterSim"
{
    Properties { _MainTex("Tex", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define MAX_POINTS 48
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            float4 _SimPoints[MAX_POINTS];  // xy=場所(UV) z=半径(UV) w=高さ
            float4 _SimPushes[MAX_POINTS];  // xy=動く向きと強さ z=泡
            int _SimCount;
            float4 _SimStep;  // x=伝わる速さ(0〜0.5) y=残る割合 z=泡の残る割合
            float4 _SimShift; // xy=流れ(UV)

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.uv = i.uv; return o; }

            float4 S(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0); }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv + _SimShift.xy;
                float2 e = _MainTex_TexelSize.xy;
                float4 c = S(uv);
                float4 l = S(uv - float2(e.x, 0)), r = S(uv + float2(e.x, 0)), d = S(uv - float2(0, e.y)), u = S(uv + float2(0, e.y));
                float around = l.r + r.r + d.r + u.r;
                float h = c.r + (c.r - c.g) * _SimStep.y + (around - 4.0 * c.r) * _SimStep.x;
                h *= 0.9985;
                float foam = lerp(c.b, (l.b + r.b + d.b + u.b) * 0.25, 0.12) * _SimStep.z;
                // 立った波頭は泡になる
                foam += saturate((abs(h - c.r) - 0.004) * 12.0) * 0.12;
                [loop] for (int k = 0; k < _SimCount; k++)
                {
                    float4 p = _SimPoints[k];
                    float2 q = (i.uv - p.xy) / max(p.z, 1e-5);
                    float w = exp(-dot(q, q) * 1.5);
                    float2 push = _SimPushes[k].xy;
                    h += w * (p.w + dot(q, push));
                    foam += w * _SimPushes[k].z;
                }
                float2 b = min(i.uv, 1.0 - i.uv);
                float edge = saturate(min(b.x, b.y) * 24.0);
                return float4(clamp(h, -0.16, 0.16) * edge, c.r * edge, saturate(foam) * edge, 0);
            }
            ENDHLSL
        }
    }
}
