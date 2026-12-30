// 髪の光の帯(天使の輪の作り方 5): 頭の中心から見た角度で帯を置き、毛束ごとの形で切る。
// 頭の向きと中心は GalaxyToonFace が入れる(入っていなければ出さない)。
#ifndef GALAXY_TOON_HAIR_BAND_INCLUDED
#define GALAXY_TOON_HAIR_BAND_INCLUDED

float GalaxyBandHash(float n) { return frac(sin(n * 127.1 + 3.7) * 43758.5453); }

void GalaxyApplyHairBand(inout half3 color, Varyings input, half3 albedo, half3 normal, half3 viewDir, half3 lightDir,
    half3 lightColor, half lit1, half hairWet, half hairClump)
{
    if (_RingBandCenter.w < 0.5) return;

    float3 up = _RingBandUp.xyz, forward = _RingBandForward.xyz;
    float3 right = cross(up, forward);
    float3 p = input.positionWS - _RingBandCenter.xyz - up * _RingBandOffset.x - forward * _RingBandOffset.y;
    float roll = radians(_RingBandAngle);
    float3 tiltedUp = up * cos(roll) + right * sin(roll);
    float3 tiltedRight = right * cos(roll) - up * sin(roll);
    float3 q = float3(dot(p, tiltedRight), dot(p, tiltedUp), dot(p, forward));
    float3 view = float3(dot(viewDir, tiltedRight), dot(viewDir, tiltedUp), dot(viewDir, forward));
    float3 geom = normalize(input.normalWS);

    float2 dir = q.xz / max(length(q.xz), 1e-4);
    float2 front = normalize(lerp(view.xz / max(length(view.xz), 1e-4), float2(0, 1), _RingBandHeadLock) + float2(0, 1e-4));
    float around = atan2(dir.x * front.y - dir.y * front.x, dot(dir, front));

    // 高さ: 頭の中心から見上げる角度(-1〜1 = 真下〜真上)
    float height = atan2(q.y, max(length(q.xz), 1e-4)) * (2.0 / PI);
    float center = _RingBandShift + asin(clamp(view.y, -1.0, 1.0)) * (2.0 / PI) * _RingBandViewFollow * 0.5
        - _RingBandArch * (1.0 - cos(around)) * 0.35;
    float d = height - center + dot(normal - geom, tiltedUp) * _RingBandNormal * 0.5;

    // 毛束: 頭のまわりを等分し、面の向きで実際の束の凹凸に寄せる
    float count = max(round(_RingBandDensity), 1.0);
    float2 relief = float2(dot(geom, tiltedRight), dot(geom, forward));
    float2 strandDir = normalize(dir + relief * _RingBandStrand * 0.6 + float2(0, 1e-4));
    float warp = (GalaxyValueNoise2(strandDir * count * 0.13 + 31.7) - 0.5) * _RingBandIrregular * 2.4;
    float su = atan2(strandDir.x, strandDir.y) / (2.0 * PI) * count + warp;
    float id = floor(su);
    float f = su - id;
    id -= count * floor(id / count);
    float suWidth = count / (2.0 * PI) * length(fwidth(strandDir));
    float r1 = GalaxyBandHash(id), r2 = GalaxyBandHash(id + 171.0), r3 = GalaxyBandHash(id + 389.0);

    float wave;
    float half0 = _RingBandThickness * 0.5;
    float amp = _RingBandSway * 0.3;
    if (_RingBandStyle < 0.5h) wave = 0.5 - 0.5 * cos(2.0 * PI * f);
    else if (_RingBandStyle < 1.5h) wave = 1.0 - abs(2.0 * f - 1.0);
    else wave = r1;
    // 毛束が 1 画素より細くなる遠くでは、平均の形に寄せる
    float detail = saturate(1.5 - suWidth * 2.0);
    if (_RingBandStyle >= 2.5h) { d -= amp * (f - 0.5) * 2.0 * detail; wave = 0.5; }
    wave = lerp(0.5, wave, detail);
    float vary = _RingBandIrregular * detail;
    float top = half0 * (1.0 + (r1 - 0.5) * vary) + amp * (wave - 0.5);
    float bottom = half0 * (1.0 + (r2 - 0.5) * vary * 1.8) + amp * (pow(max(wave, 1e-4), 1.0 + _RingBandTip * 3.0) - 0.5) * 1.5;

    float aa = max(fwidth(height), 1e-4);
    float span = half0 * 2.0;
    float topSoft = _RingBandBlurTop * span + aa;
    float bottomSoft = _RingBandBlurBottom * span * 1.3 + aa;
    float band = (1.0 - smoothstep(top - topSoft * 0.7, top + topSoft * 0.3, d)) * smoothstep(-bottom - bottomSoft * 0.5, -bottom + bottomSoft * 0.5, d);

    float edge = 1.0 - abs(2.0 * f - 1.0);
    float cut = _RingBandGap * 0.75 * lerp(1.0, r3 * 1.7, _RingBandIrregular) + _RingBandTip * 0.8 * saturate(-d / max(bottom + bottomSoft * 0.5, 1e-3));
    float cutSoft = 0.18 + suWidth * 2.0;
    band *= lerp(1.0 - _RingBandGap * 0.4, smoothstep(cut - cutSoft, cut + 1e-3, edge), detail);

    // 横に回り込むほど消す・内側を向いた面には出さない
    float range = lerp(PI * 1.3, PI * 0.22, _RingBandSideFade);
    if (_RingBandSideFade > 0.001h) band *= 1.0 - smoothstep(range * 0.5, range, abs(around));
    float3 outward = p / max(length(p), 1e-4);
    band *= smoothstep(-0.05, 0.3, dot(geom, outward));

    // 光: 帯の場所と形は変えず、光が回り込んだ分だけ暗くする
    half facing = (half)smoothstep(-0.35, 0.45, dot(outward, (float3)lightDir));
    half light = lerp(1.0h, facing, _RingBandLightFollow) * lerp(lit1, 1.0h, _RingBandShadowKeep);

    float2 maskUV = _RingBandMaskUV > 0.5h ? input.uv2.xy : input.uv;
    half4 maskTex = SAMPLE_TEXTURE2D(_RingBandMask, sampler_linear_repeat, maskUV);
    half mask = _RingBandMaskChannel > 3.5h ? dot(maskTex.rgb, half3(0.2126h, 0.7152h, 0.0722h)) : maskTex[(uint)_RingBandMaskChannel];
    if (_RingBandMaskInvert > 0.5h) mask = 1.0h - mask;

    half3 tint = _AnisoColor.rgb;
    if (_RingBandVertical > 0.5h) tint *= lerp(_RingBandTopColor.rgb, _RingBandBottomColor.rgb, (half)saturate(0.5 - d / max(top + bottom + bottomSoft, 1e-3)));
    if (_RingBandHorizontal > 0.5h)
    {
        half h = (half)saturate(0.5 - around / (PI * 0.9));
        tint *= h < 0.5h ? lerp(_RingBandLeftColor.rgb, _RingBandMidColor.rgb, smoothstep(0.0h, 1.0h, h * 2.0h)) : lerp(_RingBandMidColor.rgb, _RingBandRightColor.rgb, smoothstep(0.0h, 1.0h, h * 2.0h - 1.0h));
    }
    half3 base = albedo / max(max(albedo.r, max(albedo.g, albedo.b)), 0.05h);
    tint *= lerp(half3(1, 1, 1), base, _RingBandBaseMix);

    half amount = (half)band * mask * light * _AnisoColor.a * lerp(1.0h, hairClump, hairWet);
    half3 glow = tint * lightColor * amount;
    if (_RingBandBlend < 0.5h) color += glow;
    else if (_RingBandBlend < 1.5h) color += glow * (1.0h - saturate(color));
    else if (_RingBandBlend < 2.5h) color *= 1.0h + glow * 2.0h;
    else color = lerp(color, tint * lightColor, saturate(amount));
}

#endif
