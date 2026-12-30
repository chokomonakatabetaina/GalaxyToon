// 滝: 岩の上を流れて落ちる水の膜。落ちるほど空気を含んで白くなり、すじに分かれる。URP の Opaque Texture をオンにして使う。
// メッシュの値: uv.x=横(0〜1) uv.y=流れ始めてからの秒数 uv2.x=何枚目の膜か
//               頂点カラー R=宙に浮いている量 B=岩や水面に当たった泡 A=不透明さ
Shader "GalaxyShader/Waterfall"
{
    Properties
    {
        _Color("水の色", Color) = (0.7, 0.9, 0.95, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "GalaxyWaterCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 layer : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = float3(i.uv, i.layer.x);
                o.color = i.color;
                return o;
            }

            // 流れのすじ。縦は時間なので、速い所ほど長く伸びる
            float Strand(float2 p)
            {
                return GalaxyWaterNoise(p * float2(17.0, 5.0)) * 0.42 + GalaxyWaterNoise(p * float2(43.0, 8.0) + 7.3) * 0.33 + GalaxyWaterNoise(p * float2(118.0, 13.0) + 3.1) * 0.25;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float air = i.color.r, foamy = i.color.b, layer = i.uv.z;
                float2 p = float2(i.uv.x + layer * 3.7, i.uv.y - _Time.y * (1.0 + layer * 0.06));
                p.x += (GalaxyWaterNoise(float2(i.uv.x * 6.0, p.y * 2.0)) - 0.5) * 0.05 * air;
                float s = Strand(p), across = Strand(p + float2(0.006, 0)) - s, along = Strand(p + float2(0, 0.025)) - s;

                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 flat = normalize(i.normalWS);
                float3 side = normalize(cross(flat, float3(0, 0.6, 0.8)));
                float3 n = normalize(flat + side * across * 3.2 - cross(side, flat) * along * 1.6);
                half3 bend = (half3)TransformWorldToViewDir(n - flat);
                if (dot(n, view) < 0.0) n = -n;

                half white = (half)saturate(smoothstep(0.62 - air * 0.2 - foamy * 0.32, 0.8 - air * 0.12 - foamy * 0.2, s) * (0.25 + 0.75 * max(air, foamy)) + foamy * 0.25);
                float holes = lerp(0.0, 0.53 + layer * 0.06, air) + layer * 0.28 * (1.0 - air);
                half cover = (half)smoothstep(holes - 0.1, holes + 0.06, s + foamy * 0.15);
                float edge = i.uv.x + (s - 0.5) * 0.12;
                half ends = (half)(smoothstep(0.0, 0.07, edge) * smoothstep(1.0, 0.93, edge) * smoothstep(0.0, 0.25, i.uv.y));

                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS) + bend.xy * 0.035 / max(i.positionCS.w * 0.35, 0.5);
                half3 through = SampleSceneColor(screen) * lerp(half3(0.9, 0.97, 1.0), _Color.rgb, 0.35h * (half)air);
                Light sun = GetMainLight();
                half3 sky = SampleSH(float3(0, 1, 0));
                half fresnel = 0.04h + 0.7h * pow(1.0h - saturate((half)dot(n, view)), 4.0h);
                half spec = pow(saturate((half)dot(n, normalize(view + sun.direction))), 90.0h);
                half3 surface = sky * 1.15h * fresnel;
                half3 foam = (sun.color * 0.55h + sky * 0.75h) * lerp(_Color.rgb, half3(1, 1, 1), 0.6h);
                surface = lerp(surface, foam, white * 0.92h) + sun.color * spec * 0.8h;
                // 透けて見える後ろには霧がもう掛かっているので、水の色にだけ掛ける
                half see = (1.0h - fresnel) * (1.0h - white * 0.92h);
                surface = MixFogColor(surface, unity_FogColor.rgb * (1.0h - see), (half)InitializeInputDataFog(float4(i.positionWS, 1.0), 0.0));
                return half4(through * see + surface, saturate(cover * ends * i.color.a * lerp(0.96h, 0.75h, (half)layer)));
            }
            ENDHLSL
        }
    }
}
