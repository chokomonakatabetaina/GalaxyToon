// 水面: 屈折・水の色・集光模様・映り込み・日の光のきらめき・泡・雨の輪。水中から見上げた面も描く。
// URP の Depth Texture と Opaque Texture をオンにして使う。波紋と光の値は GalaxyWater が入れる。
Shader "GalaxyShader/Water"
{
    Properties
    {
        _Refraction("屈折の強さ", Range(0, 2)) = 1
        _DetailStrength("さざ波の強さ", Range(0, 2)) = 1
        _DetailScale("さざ波の細かさ (1m あたり)", Range(0.5, 20)) = 5
        _ReflectionStrength("映り込みの強さ", Range(0, 2)) = 1
        _FresnelPower("映り込みの出方 (大きいほど斜めだけ)", Range(1, 8)) = 4
        [HDR] _SkyTop("映り込みの空 上", Color) = (0.35, 0.55, 0.8, 1)
        [HDR] _SkyHorizon("映り込みの空 地平線", Color) = (0.8, 0.85, 0.9, 1)
        [HDR] _AccentA("映り込みの色むら 1 (A=強さ。木や花の映り込み)", Color) = (0.55, 0.45, 0.95, 0.5)
        [HDR] _AccentB("映り込みの色むら 2 (A=強さ)", Color) = (0.75, 0.8, 0.25, 0.4)
        [HDR] _SunColor("日の光のきらめき (A=強さ)", Color) = (1, 0.97, 0.9, 1)
        _SunSharp("きらめきの鋭さ", Range(16, 2000)) = 380
        [HDR] _FoamColor("泡の色 (A=強さ)", Color) = (1, 1, 1, 1)
        _FoamScale("泡の細かさ (1m あたり)", Range(2, 60)) = 22
        _ContactFoam("物との境目の線の太さ (cm)", Range(0, 10)) = 1.2
        _Puddle("水たまり (0=水面 1=床にできた水たまり)", Range(0, 1)) = 0
        _PuddleScale("水たまりの大きさ (1m あたり)", Range(0.2, 8)) = 1.6
        _PuddleAmount("水たまりの広さ", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "GalaxyWater"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "GalaxyWaterCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half _Refraction;
            half _DetailStrength;
            float _DetailScale;
            half _ReflectionStrength;
            half _FresnelPower;
            half4 _SkyTop;
            half4 _SkyHorizon;
            half4 _AccentA;
            half4 _AccentB;
            half4 _SunColor;
            half _SunSharp;
            half4 _FoamColor;
            float _FoamScale;
            half _ContactFoam;
            half _Puddle;
            float _PuddleScale;
            half _PuddleAmount;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                if (_Puddle < 0.5h) o.positionWS.y = GalaxyWaterHeight(o.positionWS.xz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            float EyeDepth(float raw) { return unity_OrthoParams.w > 0.5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw, _ZBufferParams); }

            float3 WorldAt(float2 uv, float raw)
            {
                #if !UNITY_REVERSED_Z
                    raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                return ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
            }

            float2 NoiseSlope(float2 p)
            {
                const float e = 0.12;
                float c = GalaxyWaterNoise(p);
                return float2(GalaxyWaterNoise(p + float2(e, 0)) - c, GalaxyWaterNoise(p + float2(0, e)) - c) / e;
            }

            float3 WaterNormal(float2 xz, float fade, out float foam)
            {
                float e = max(_GalaxyWaterSimArea.w, 0.01) * 1.5;
                float c = GalaxyWaterHeight(xz);
                float2 slope = float2(GalaxyWaterHeight(xz + float2(e, 0)) - c, GalaxyWaterHeight(xz + float2(0, e)) - c) / e;
                float t = _GalaxyWaterPlane.z * _GalaxyWaterWave.z;
                float2 p = (xz + _GalaxyWaterFlow.xy) * _DetailScale;
                float2 detail = NoiseSlope(p + float2(t * 0.5, t * 0.31)) * 0.5 + NoiseSlope(p * 2.17 - float2(t * 0.62, -t * 0.4)) * 0.3 + NoiseSlope(p * 0.43 + float2(-t * 0.2, t * 0.24)) * 0.5;
                slope += detail * 0.11 * _DetailStrength * fade;
                // 雨: 落ちた所から広がる輪
                UNITY_BRANCH if (_GalaxyWaterCaustic.w > 0.001)
                {
                    [unroll] for (int k = 0; k < 2; k++)
                    {
                        float2 q = xz * (k == 0 ? 4.0 : 6.3) + k * 11.7;
                        float2 cell = floor(q);
                        float2 rnd = GalaxyWaterHash2(cell + k * 31.0);
                        float life = frac(_GalaxyWaterPlane.z * 0.9 + rnd.x);
                        float seed = GalaxyWaterHash(cell + floor(_GalaxyWaterPlane.z * 0.9 + rnd.x) * 7.1);
                        float2 v = q - cell - (0.3 + 0.4 * GalaxyWaterHash2(cell + seed * 13.0));
                        float dist = length(v);
                        float ring = (dist - life * 0.45) * 26.0;
                        float amp = step(seed, _GalaxyWaterCaustic.w) * (1.0 - life) * exp(-ring * ring * 0.35) * step(dist, 0.5);
                        slope += v / max(dist, 1e-3) * sin(ring * 1.6) * amp * 0.7 * fade;
                    }
                }
                float2 uv = GalaxyWaterSimUV(xz);
                foam = SAMPLE_TEXTURE2D_LOD(_GalaxyWaterSim, sampler_GalaxyWaterSim, uv, 0).b * GalaxyWaterSimFade(uv);
                return normalize(float3(-slope.x, 1.0, -slope.y));
            }

            half3 Sky(float3 dir)
            {
                half h = saturate(dir.y);
                half3 sky = lerp(_SkyHorizon.rgb, _SkyTop.rgb, pow(h, 0.55h));
                // 木や花の映り込み: 地平線に近い所の色のかたまり
                float2 p = float2(atan2(dir.x, dir.z) * 5.0, h * 7.0);
                p += (GalaxyWaterNoise(p * 2.7) - 0.5) * 1.1;
                half a = smoothstep(0.35h, 0.85h, (half)GalaxyWaterNoise(p + 3.1)) * _AccentA.a;
                half b = smoothstep(0.4h, 0.9h, (half)GalaxyWaterNoise(p * 1.3 + 21.7)) * _AccentB.a;
                half low = 1.0h - smoothstep(0.35h, 0.95h, h);
                sky = lerp(sky, _AccentA.rgb, a * low);
                return lerp(sky, _AccentB.rgb, b * low);
            }

            /// 画面の深度より p がどれだけ奥か(画面の外は uv=-1)
            float ReflectGap(float3 p, out float2 uv)
            {
                float4 clip = TransformWorldToHClip(p);
                uv = clip.xy / max(clip.w, 1e-4) * 0.5 + 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1.0 - uv.y;
                #endif
                if (clip.w <= 0.0 || any(uv < 0.0) || any(uv > 1.0)) { uv = -1.0; return -1.0; }
                return -TransformWorldToView(p).z - EyeDepth(SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_CameraDepthTexture, uv, 0).r);
            }

            /// 画面に写っている物の映り込み(無い所は w=0)
            half4 ScreenReflect(float3 origin, float3 dir)
            {
                const int steps = 20;
                float len = 0.05, last = 0.0;
                [loop] for (int i = 0; i < steps; i++)
                {
                    float2 uv;
                    float behind = ReflectGap(origin + dir * len, uv);
                    if (uv.x < 0.0) break;
                    if (behind > 0.0 && behind < len * 0.45 + 0.08)
                    {
                        float near = last, far = len;
                        [unroll] for (int k = 0; k < 5; k++)
                        {
                            float mid = (near + far) * 0.5;
                            float2 at;
                            if (ReflectGap(origin + dir * mid, at) > 0.0) { far = mid; uv = at; } else near = mid;
                        }
                        float2 edge = min(uv, 1.0 - uv);
                        return half4(SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, uv, 0).rgb, saturate(min(edge.x, edge.y) * 10.0));
                    }
                    last = len;
                    len *= 1.3;
                }
                return 0;
            }

            half Bubbles(float2 xz, half amount)
            {
                float t = _GalaxyWaterPlane.z;
                float2 p = (xz + _GalaxyWaterFlow.xy) * _FoamScale;
                p += (float2(GalaxyWaterNoise(p * 0.35 + t * 0.3), GalaxyWaterNoise(p * 0.35 + 9.0 - t * 0.25)) - 0.5) * 2.4;
                float d = sqrt(GalaxyWaterCell(p, t * 0.6));
                half net = smoothstep(0.42h, 0.68h, (half)d);
                half fine = smoothstep(0.3h, 0.75h, (half)GalaxyWaterNoise(p * 2.3 + t * 0.2));
                half body = max(net, smoothstep(0.55h, 1.0h, amount) * fine);
                return saturate(body * smoothstep(0.02h, 0.45h, amount) * 1.2h);
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float3 toCamera = GetWorldSpaceViewDir(i.positionWS);
                float dist = length(toCamera);
                float3 V = unity_OrthoParams.w > 0.5 ? -GetViewForwardDir() : toCamera / max(dist, 1e-4);
                bool below = V.y < 0.0;
                float fade = 1.0 / (1.0 + dist * dist * 0.012);
                float foam;
                float3 N = WaterNormal(i.positionWS.xz, fade, foam);
                float eye = -TransformWorldToView(i.positionWS).z;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 light = sun.color;

                if (_Puddle > 0.5h)
                {
                    float2 q = i.positionWS.xz * _PuddleScale;
                    float shape = GalaxyWaterNoise(q) * 0.55 + GalaxyWaterNoise(q * 2.7 + 5.0) * 0.3 + GalaxyWaterNoise(q * 7.0 + 1.7) * 0.15;
                    half pool = (half)smoothstep(1.0 - _PuddleAmount, 1.0 - _PuddleAmount + 0.035, shape + 0.1);
                    half damp = (half)smoothstep(0.86 - _PuddleAmount, 1.1 - _PuddleAmount, shape + 0.1);
                    N = normalize(lerp(float3(0, 1, 0), N, 0.12 * pool));
                    float3 R = reflect(-V, N);
                    half4 hit = ScreenReflect(i.positionWS + float3(0, 0.004, 0), R);
                    half3 refl = lerp(Sky(R), hit.rgb, hit.a);
                    half fresnel = lerp(0.18h, 1.0h, pow(1.0h - saturate(dot(N, V)), 3.0h)) * _ReflectionStrength;
                    half sparkle = pow(saturate(dot(N, normalize(V + sun.direction))), _SunSharp) * _SunColor.a * sun.shadowAttenuation;
                    half alpha = saturate(damp * 0.42h + pool * saturate(fresnel));
                    half3 wet = refl * pool * fresnel + _SunColor.rgb * light * sparkle * pool;
                    return half4(MixFog(wet / max(alpha, 0.05h), (half)InitializeInputDataFog(float4(i.positionWS, 1.0), 0.0)), alpha);
                }

                // 屈折: 水の厚みの分だけ、後ろの景色をずらして引く
                float rawHere = SampleSceneDepth(uv);
                float thickHere = max(EyeDepth(rawHere) - eye, 0.0);
                float3 nVS = TransformWorldToViewDir(N * float3(1, 0, 1));
                float2 offset = nVS.xy * _Refraction * 0.55 * saturate(thickHere * 1.6) / max(eye, 0.6);
                float2 ruv = saturate(uv + offset);
                float raw = SampleSceneDepth(ruv);
                if (EyeDepth(raw) < eye) { ruv = uv; raw = rawHere; }
                half3 scene = SampleSceneColor(ruv);
                float3 floorWS = WorldAt(ruv, raw);

                half contact = 0;
                if (_ContactFoam > 0.001h)
                {
                    float3 hereWS = WorldAt(uv, rawHere);
                    float gap = length(hereWS - i.positionWS);
                    contact = 1.0h - (half)smoothstep(0.35, 1.0, gap / (_ContactFoam * 0.01 * (1.0 + eye * 0.25) * (0.7 + 0.6 * GalaxyWaterNoise(i.positionWS.xz * 40.0))));
                }

                half3 color;
                if (!below)
                {
                    float path = min(length(floorWS - i.positionWS), 40.0);
                    half3 through = GalaxyWaterTransmit(path);
                    half shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(floorWS));
                    half caustic = (half)GalaxyWaterCausticsAt(floorWS, sun.direction) * shadow;
                    scene += (scene * 2.4h + 0.05h) * light * caustic * saturate(1.1h - Luminance(scene)) * exp(-(half)max(_GalaxyWaterPlane.x - floorWS.y, 0.0) * 0.35h);
                    half3 ambient = SampleSH(float3(0, 1, 0));
                    half3 body = _GalaxyWaterShallow.rgb * (ambient + light * 0.35h * lerp(0.6h, 1.0h, sun.shadowAttenuation));
                    half murk = 1.0h - exp(-(half)path * _GalaxyWaterShallow.a);
                    color = lerp(scene * through, body, murk);

                    float3 R = reflect(-V, N);
                    R.y = abs(R.y);
                    half4 hit = ScreenReflect(i.positionWS + N * 0.01, R);
                    half3 refl = lerp(Sky(R), hit.rgb, hit.a);
                    half fresnel = lerp(0.03h, 1.0h, pow(1.0h - saturate(dot(N, V)), _FresnelPower));
                    color = lerp(color, refl, saturate(fresnel * _ReflectionStrength));

                    float3 H = normalize(V + sun.direction);
                    half spec = pow(saturate(dot(N, H)), _SunSharp);
                    color += _SunColor.rgb * light * (smoothstep(0.25h, 0.6h, spec) * 1.6h + spec * 0.4h) * _SunColor.a * sun.shadowAttenuation;

                    half white = max(Bubbles(i.positionWS.xz, foam), contact * 0.85h) * _FoamColor.a;
                    half3 foamLit = _FoamColor.rgb * (ambient * 0.8h + light * lerp(0.35h, 0.85h, sun.shadowAttenuation));
                    color = lerp(color, foamLit, saturate(white));
                }
                else
                {
                    // 水中から見上げた面: 真上は外が見え、斜めは底が映る(全反射)
                    float3 down = -N;
                    half cosine = saturate(dot(V, down));
                    float3 R = reflect(-V, down);
                    R.y = -abs(R.y);
                    half4 hit = ScreenReflect(i.positionWS + down * 0.01, R);
                    half3 ambient = SampleSH(float3(0, 1, 0));
                    half3 body = _GalaxyWaterShallow.rgb * (ambient + light * 0.45h);
                    half3 mirror = lerp(body, hit.rgb * GalaxyWaterTransmit(1.2), hit.a);
                    half window = smoothstep(0.62h, 0.74h, cosine);
                    half3 outside = lerp(scene, _SkyTop.rgb, 0.25h);
                    color = lerp(mirror, outside, window);
                    half glint = pow(saturate(dot(refract(-V, down, 1.33), sun.direction)), 60.0h) * window;
                    color += _SunColor.rgb * light * glint * _SunColor.a;
                    color += light * smoothstep(0.1h, 0.5h, foam) * 0.25h + contact * 0.3h * light;
                }
                return half4(MixFog(color, (half)InitializeInputDataFog(float4(i.positionWS, 1.0), 0.0)), 1);
            }
            ENDHLSL
        }
    }
}
