// 水に入って濡れた体: 部位(骨の筒)ごとの濡れ具合を GalaxyWater が入れる。乾くときは、しずく → つや → 布の濃さ の順に消える。
#ifndef GALAXY_TOON_WET_INCLUDED
#define GALAXY_TOON_WET_INCLUDED

CBUFFER_START(GalaxyWetParts)
float4 _GalaxyWetFrom[64]; // xyz=付け根(ワールド) w=太さ(m)
float4 _GalaxyWetTo[64];   // xyz=先
float4 _GalaxyWetAt[64];   // 付け根から先まで 4 か所の濡れ(0〜1)
float4 _GalaxyWetPlane;    // x=水面の高さ y=水面より上まで濡れる高さ
CBUFFER_END

struct GalaxyWetResult
{
    half dark;   // 水を吸って濃くなる量
    half gloss;  // 水の膜のつや
    float4 drops; // しずく(GalaxyDropShape と同じ並び)
};

/// その点の濡れ具合(近い部位ほど強く混ぜる)
float GalaxyWetAmount(float3 p)
{
    int start = (int)_GalaxyWetBody.x;
    int end = min(start + (int)_GalaxyWetBody.y, 64);
    float sum = 0.0, weight = 1e-6;
    [loop] for (int i = start; i < end; i++)
    {
        float3 a = _GalaxyWetFrom[i].xyz, ab = _GalaxyWetTo[i].xyz - a;
        float t = saturate(dot(p - a, ab) / max(dot(ab, ab), 1e-6));
        float3 v = p - a - ab * t;
        float d = max(sqrt(dot(v, v)) - _GalaxyWetFrom[i].w, 0.0) + 0.012;
        float w = d * d;
        w = 1.0 / (w * w);
        float4 at = _GalaxyWetAt[i];
        float k = t * 3.0;
        sum += lerp(lerp(lerp(at.x, at.y, saturate(k)), at.z, saturate(k - 1.0)), at.w, saturate(k - 2.0)) * w;
        weight += w;
    }
    return sum / weight;
}

/// 流れ落ちるしずく: 下(重力)の向きに近い UV の軸に沿って、列ごとに違う速さで粒が落ち、後ろに細い水の筋を引く
float4 GalaxyWetRuns(float2 uv, float2 down, float cells, half amount)
{
    float2 axis = abs(down.x) > abs(down.y) ? float2(sign(down.x), 0) : float2(0, sign(down.y));
    float2 p = float2(dot(uv, axis.yx) * cells * 0.6, dot(uv, axis) * cells * 0.12);
    float column = floor(p.x);
    float2 rnd = GalaxyHash22(float2(column, 5.7 + axis.x * 3.0 + axis.y));
    float y = p.y - _Time.y * (0.05 + 0.16 * rnd.y) + rnd.x * 11.0;
    float2 rnd2 = GalaxyHash22(float2(column, floor(y)));
    if (rnd2.x > amount * 0.55) return 0;
    float f = frac(y);
    float dx = frac(p.x) - 0.5 - 0.22 * sin(p.y * 9.0 + rnd.x * 20.0);
    float4 head = GalaxyDropShape(float2(dx / 0.24, (0.8 - f) * 5.0 / 0.24));
    float trail = saturate(1.0 - abs(dx) / 0.09) * smoothstep(0.1, 0.75, f) * step(f, 0.8) * 0.45;
    head.x = max(head.x, trail);
    return head;
}

GalaxyWetResult GalaxyWet(float2 uv, float3 positionWS)
{
    GalaxyWetResult o;
    float n = GalaxyValueNoise2(uv * 23.0) * 0.6 + GalaxyValueNoise2(uv * 71.0 + 3.0) * 0.4;
    float wet = GalaxyWetAmount(positionWS);
    // 水面のすぐ上は、部位の値を待たずにくっきり濡らす
    float above = positionWS.y - _GalaxyWetPlane.x;
    float edge = _GalaxyWetBody.w * smoothstep(_GalaxyWetPlane.y + 0.02, _GalaxyWetPlane.y - 0.02, above + (n - 0.5) * 0.09);
    // 乾くふちはむらになる
    wet = max(saturate(wet + (n - 0.5) * 0.5 * wet * (1.0 - wet) * 2.0), edge) * _GalaxyWetBody.z;
    o.dark = (half)smoothstep(0.0, 0.45, wet);
    o.gloss = (half)smoothstep(0.12, 0.7, wet);

    float2 uvx = ddx(uv), uvy = ddy(uv);
    float2 wy = float2(ddx(positionWS.y), ddy(positionWS.y));
    float uvPixel = max(length(uvx), length(uvy));
    float meterPixel = max(length(ddx(positionWS)), length(ddy(positionWS)));
    // 粒の大きさは、UV の大きさによらず肌の上でおよそ 5mm
    float cells = exp2(round(log2(max(100.0 * meterPixel / max(uvPixel, 1e-7), 1.0))));
    half bead = (half)smoothstep(0.25, 0.95, wet);
    o.drops = 0;
    UNITY_BRANCH if (bead > 0.01h && above > 0.0 - 1e3 * (1.0 - _GalaxyWetBody.w))
    {
        float det = uvx.x * uvy.y - uvx.y * uvy.x;
        float2 grad = float2(wy.x * uvy.y - wy.y * uvx.y, wy.y * uvx.x - wy.x * uvy.x) * (det < 0.0 ? -1.0 : 1.0);
        float detail = GalaxyFxDetail(0.24, uvPixel * cells);
        float4 beads = GalaxySweatDroplets(uv, cells, 0.24, 0.42h * bead, 0.0h);
        float4 runs = GalaxyWetRuns(uv, -grad, cells, bead);
        o.drops = (runs.x > beads.x ? runs : beads) * detail;
    }
    return o;
}

#endif
