// GalaxyWater が毎フレーム入れる値と、水面の高さ・集光模様。水面・水中・波の計算・水に浮く物が読む。
#ifndef GALAXY_WATER_COMMON_INCLUDED
#define GALAXY_WATER_COMMON_INCLUDED

float4 _GalaxyWaterPlane;   // x=水面の高さ y=水がある z=時間 w=底の高さ
float4 _GalaxyWaterArea;    // xy=中心(xz) zw=大きさの半分
float4 _GalaxyWaterSimArea; // xy=中心(xz) z=1/大きさ w=1 画素の大きさ(m)
float4 _GalaxyWaterWave;    // x=高さ(m) y=細かさ z=速さ w=波紋の高さの倍率
float4 _GalaxyWaterFlow;    // xy=流れた距離(m)
float4 _GalaxyWaterCaustic; // x=強さ y=細かさ z=速さ w=雨の量
half4 _GalaxyWaterShallow;  // rgb=水の色 a=濁り
half4 _GalaxyWaterAbsorb;   // rgb=1m あたりの吸収
TEXTURE2D(_GalaxyWaterSim); SAMPLER(sampler_GalaxyWaterSim); // r=波紋の高さ g=1 つ前 b=泡

float2 GalaxyWaterHash2(float2 p)
{
    p = frac(p * float2(0.1031, 0.1030) + 0.137);
    p += dot(p, p.yx + 33.33);
    return frac((p.xx + p.yx) * p.yy * 1.7);
}

float GalaxyWaterHash(float2 p)
{
    float3 q = frac(p.xyx * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float GalaxyWaterNoise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(GalaxyWaterHash(i), GalaxyWaterHash(i + float2(1, 0)), f.x), lerp(GalaxyWaterHash(i + float2(0, 1)), GalaxyWaterHash(i + float2(1, 1)), f.x), f.y);
}

float2 GalaxyWaterSimUV(float2 xz) { return (xz - _GalaxyWaterSimArea.xy) * _GalaxyWaterSimArea.z + 0.5; }

/// 波紋の計算の範囲の端で 0 になる重み
float GalaxyWaterSimFade(float2 uv)
{
    float2 e = min(uv, 1.0 - uv);
    return saturate(min(e.x, e.y) * 12.0);
}

/// 風の波(波紋を含まない)
float GalaxyWaterAmbient(float2 xz)
{
    float2 p = (xz + _GalaxyWaterFlow.xy) * _GalaxyWaterWave.y;
    float t = _GalaxyWaterPlane.z * _GalaxyWaterWave.z;
    float h = sin(dot(p, float2(0.86, 0.51)) * 2.1 + t * 1.3) * 0.38
        + sin(dot(p, float2(-0.42, 0.91)) * 3.3 + t * 1.7) * 0.26
        + sin(dot(p, float2(0.97, -0.24)) * 5.3 - t * 2.1) * 0.16;
    h += (GalaxyWaterNoise(p * 1.4 + float2(t * 0.35, -t * 0.2)) - 0.5) * 0.7;
    return h * _GalaxyWaterWave.x;
}

float GalaxyWaterHeight(float2 xz)
{
    float2 uv = GalaxyWaterSimUV(xz);
    float ripple = SAMPLE_TEXTURE2D_LOD(_GalaxyWaterSim, sampler_GalaxyWaterSim, uv, 0).r * GalaxyWaterSimFade(uv);
    return _GalaxyWaterPlane.x + GalaxyWaterAmbient(xz) + ripple * _GalaxyWaterWave.w;
}

bool GalaxyWaterInside(float2 xz) { float2 d = abs(xz - _GalaxyWaterArea.xy); return _GalaxyWaterPlane.y > 0.5 && d.x < _GalaxyWaterArea.z && d.y < _GalaxyWaterArea.w; }

float GalaxyWaterCell(float2 p, float t)
{
    float2 i = floor(p), f = p - i;
    float best = 8.0;
    for (int y = -1; y <= 1; y++)
    for (int x = -1; x <= 1; x++)
    {
        float2 g = float2(x, y);
        float2 o = GalaxyWaterHash2(i + g);
        o = 0.5 + 0.45 * sin(t + 6.2831 * o);
        float2 r = g + o - f;
        best = min(best, dot(r, r));
    }
    return best;
}

/// 集光模様(水面の凹凸が集めた光の網目)。0〜およそ 1.5
float GalaxyWaterCaustics(float2 xz)
{
    float t = _GalaxyWaterPlane.z * _GalaxyWaterCaustic.z;
    float2 p = (xz + _GalaxyWaterFlow.xy) * _GalaxyWaterCaustic.y;
    p += (float2(GalaxyWaterNoise(p * 0.7 + t * 0.2), GalaxyWaterNoise(p * 0.7 + 17.0 - t * 0.17)) - 0.5) * 1.1;
    float a = GalaxyWaterCell(p, t);
    float b = GalaxyWaterCell(p * 1.31 + 7.3, t * 1.13 + 2.0);
    float web = min(a, b);
    return smoothstep(0.1, 0.5, web) * 0.35 + smoothstep(0.24, 0.46, web) * 1.5;
}

/// その点に届く集光模様の明るさ(光の向きに沿って水面まで戻した場所で引く)
float GalaxyWaterCausticsAt(float3 positionWS, float3 lightDir)
{
    float depth = _GalaxyWaterPlane.x - positionWS.y;
    float2 at = positionWS.xz + lightDir.xz / max(lightDir.y, 0.25) * depth;
    float2 uv = GalaxyWaterSimUV(at);
    // 波紋の凹凸でも光が寄る
    float s = _GalaxyWaterSimArea.w * _GalaxyWaterSimArea.z * 2.0;
    float c = SAMPLE_TEXTURE2D_LOD(_GalaxyWaterSim, sampler_GalaxyWaterSim, uv, 0).r;
    float around = SAMPLE_TEXTURE2D_LOD(_GalaxyWaterSim, sampler_GalaxyWaterSim, uv + float2(s, 0), 0).r + SAMPLE_TEXTURE2D_LOD(_GalaxyWaterSim, sampler_GalaxyWaterSim, uv - float2(s, 0), 0).r
        + SAMPLE_TEXTURE2D_LOD(_GalaxyWaterSim, sampler_GalaxyWaterSim, uv + float2(0, s), 0).r + SAMPLE_TEXTURE2D_LOD(_GalaxyWaterSim, sampler_GalaxyWaterSim, uv - float2(0, s), 0).r;
    float lens = clamp((c * 4.0 - around) * 25.0 * GalaxyWaterSimFade(uv), -0.5, 1.5);
    float web = GalaxyWaterCaustics(at) + lens;
    return max(web, 0.0) * _GalaxyWaterCaustic.x * smoothstep(0.0, 0.12, depth);
}

/// 水の中を length(m) 進んだ光: 透ける割合
half3 GalaxyWaterTransmit(float length) { return (half3)exp(-_GalaxyWaterAbsorb.rgb * length); }

#endif
