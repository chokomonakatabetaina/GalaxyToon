// 近づくほど現れる細部(肌のしわ・毛穴・指紋、布の糸、髪の毛筋とキューティクル、瞳の繊維)。
// テクスチャを使わずに画素ごとに計算するので、どこまで寄ってもぼやけない。
// どの模様も、周期が数画素より細かくなる距離では平均(1 倍)へ溶けて消える。遠目の絵は変わらず、縞(モアレ)・ちらつきも出ない。
// 大きさは UV に「UV 1 あたりの長さ」(_MicroUvMeters)を掛けた mm で決める。スキンメッシュが動いても模様は面に貼りついたまま。
#ifndef GALAXY_TOON_MICRO_INCLUDED
#define GALAXY_TOON_MICRO_INCLUDED

/// 周期 period の模様が、1 画素 pixel の大きさで見える量(3 画素未満で 0、9 画素以上で 1)
half GalaxyMicroFade(float period, float pixel) { return (half)smoothstep(3.0, 9.0, period / max(pixel, 1e-7)); }

float2 GalaxyMicroHash2(float2 p)
{
    p -= floor(p / 289.0) * 289.0;
    return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453);
}

/// 敷き詰めた多角形。x=境目までの距離(セルの大きさを 1) y=セルの乱数 zw=いちばん近い境目の向き
float4 GalaxyMicroCells(float2 p)
{
    float2 cell = floor(p), f = p - cell;
    float2 nearest = 0, nearestCell = 0;
    float best = 8.0;
    [unroll] for (int j = -1; j <= 1; j++)
    [unroll] for (int i = -1; i <= 1; i++)
    {
        float2 o = float2(i, j);
        float2 r = o + 0.15 + 0.7 * GalaxyMicroHash2(cell + o) - f;
        float d = dot(r, r);
        if (d < best) { best = d; nearest = r; nearestCell = o; }
    }
    float edge = 8.0;
    float2 toEdge = 0;
    [unroll] for (int y = -1; y <= 1; y++)
    [unroll] for (int x = -1; x <= 1; x++)
    {
        float2 o = float2(x, y);
        float2 r = o + 0.15 + 0.7 * GalaxyMicroHash2(cell + o) - f;
        float2 between = r - nearest;
        float gap = dot(between, between);
        if (gap <= 1e-4) continue;
        between *= rsqrt(gap);
        float d = dot(0.5 * (nearest + r), between);
        if (d < edge) { edge = d; toEdge = between; }
    }
    return float4(edge, GalaxyMicroHash2(cell + nearestCell).x, toEdge);
}

/// 0〜1 の smoothstep の値(x)と傾き(y)
float2 GalaxyMicroStep(float from, float to, float x)
{
    float t = saturate((x - from) / (to - from));
    return float2(t * t * (3.0 - 2.0 * t), 6.0 * t * (1.0 - t) / (to - from));
}

/// 毛穴・汗腺のくぼみ。セルに 1 つずつ。x=深さ(0=平ら 1=底) yz=深さの傾き
float3 GalaxyMicroPores(float2 p, float radius, float amount)
{
    float2 cell = floor(p), f = p - cell - 0.5;
    float2 h = GalaxyMicroHash2(cell + 17.0);
    f -= (h - 0.5) * 0.6;
    float d = max(length(f), 1e-4);
    float2 s = GalaxyMicroStep(radius * 0.35, radius, d);
    return float3(1.0 - s.x, -s.y * f / d) * step(frac(h.x * 7.31 + h.y * 3.17), amount);
}

/// 指紋: 指の腹の中心からの位置 q(mm。+y が指先)での、隆線の番号
float GalaxyMicroRidgePhase(float2 q, float seed)
{
    q += (float2(GalaxyValueNoise2(q * 0.22 + seed), GalaxyValueNoise2(q * 0.22 + seed + 31.7)) - 0.5) * 1.6;
    q.x += q.y * q.y * 0.03;
    // 芯より上は弧、下は芯から垂れる線に沿う(蹄の形)。根元へいくほど横の線へ移る
    float below = min(q.y, 0.0);
    float loop = length(float2(q.x, max(q.y, 0.0) * 0.85)) + below * below * 0.02;
    float arch = -q.y * 0.9 + 3.0 + abs(q.x) * 0.35;
    return lerp(loop, arch, smoothstep(3.5, 7.5, -q.y));
}

/// 肌の凹凸の傾き。mm=面の上の位置 px=1 画素の大きさ(mm) axis=指先の向き fade: x=きめ・毛穴 y=角質 z=指紋。cavity=くぼみの濃さ
float2 GalaxyMicroSkinSlope(float2 mm, float px, float2 pad, float2 axis, half padMask, float seed, float3 fade, out half cavity)
{
    float2 slope = 0;
    cavity = 0;
    half open = (1.0h - padMask) * (half)fade.x;
    if (open > 0.0h)
    {
        // きめ: 斜めに伸びた多角形の溝。所々で深さが変わる
        float2 warp = float2(GalaxyValueNoise2(mm * 0.35), GalaxyValueNoise2(mm * 0.35 + 9.3)) * 1.4;
        const float2x2 turn = float2x2(0.82, 0.57, -0.57, 0.82);
        const float2 stretch = float2(0.62, 1.05);
        float4 cells = GalaxyMicroCells(mul(turn, mm + warp) * stretch);
        float amount = 0.35 + 0.65 * GalaxyValueNoise2(mm * 0.5 + 4.0);
        float2 groove = GalaxyMicroStep(0.0, 0.11, cells.x) * amount;
        float3 pore = GalaxyMicroPores(mm / 2.3, 0.075, 0.62);
        slope -= (mul(cells.zw * stretch, turn) * groove.y * 0.030 + pore.yz * (0.08 / 2.3)) * open;
        cavity += (half)((amount - groove.x) * 0.07 + pore.x * 0.40) * open;
    }
    if (fade.y > 0.0)
    {
        // 角質の細かい網目。溝は 1 画素より細くしない(ちらつきを防ぐ)
        float4 cells = GalaxyMicroCells(mm / 0.19 + GalaxyValueNoise2(mm * 6.0) * 0.5);
        float width = max(0.09, px / 0.19 * 1.5);
        float2 groove = GalaxyMicroStep(0.0, width, cells.x);
        float thin = 0.09 / width;
        slope -= cells.zw * groove.y * (0.007 / 0.19) * thin * fade.y;
        cavity += (half)((1.0 - groove.x) * 0.10 * thin * fade.y);
    }
    if (padMask > 0.0h && fade.z > 0.0)
    {
        const float pitch = 0.52;
        float e = max(px, 0.01);
        float phase = GalaxyMicroRidgePhase(pad, seed);
        float2 along = (float2(GalaxyMicroRidgePhase(pad + float2(e, 0), seed), GalaxyMicroRidgePhase(pad + float2(0, e), seed)) - phase) / e;
        float sn, cs;
        sincos(phase / pitch * TWO_PI, sn, cs);
        float2 ridge = GalaxyMicroStep(0.08, 0.72, 0.5 + 0.5 * cs);
        // 汗腺は隆線の山に並ぶ
        float3 pore = GalaxyMicroPores(mm / 0.62, 0.11, 0.8) * smoothstep(0.7, 1.0, ridge.x) * fade.y;
        float2 local = along * (ridge.y * -PI * sn / pitch * 0.075);
        slope += (local.x * float2(axis.y, -axis.x) + local.y * axis - pore.yz * (0.03 / 0.62)) * padMask * fade.z;
        cavity += (half)(((1.0 - ridge.x) * 0.20 + pore.x * 0.45) * padMask * fade.z);
    }
    return slope;
}

/// 布の組織: たて糸が上に出る升目なら 1。0=平織り 1=綾織り 2=繻子織り
float GalaxyMicroOver(float2 cell, float weave)
{
    if (weave < 0.5) return frac((cell.x + cell.y) * 0.5) < 0.25 ? 1.0 : 0.0;
    if (weave < 1.5) return frac((cell.x - cell.y) * 0.25) < 0.5 ? 1.0 : 0.0;
    return frac((cell.x * 2.0 - cell.y) * 0.2 + 0.05) < 0.2 ? 0.0 : 1.0;
}

/// 布の高さ(糸の間隔を 1 として 0〜1)。yarn: x=糸に沿う位置 y=糸の幅方向(-1〜1) z=糸の番号 w=たて糸 1
float GalaxyMicroClothHeight(float2 p, float weave, out float4 yarn)
{
    if (weave > 2.5)
    {
        // メリヤス編み: V 字の目を縦に積む。目の左右の脚は、下の目へかぶさる
        float column = floor(p.x);
        float x = p.x - column - 0.5;
        float side = x < 0.0 ? -1.0 : 1.0;
        float along = p.y * 1.25 - abs(x) * 1.15;
        float row = floor(along), f = along - row - 0.5;
        float a = (abs(x) - 0.25) / 0.27;
        float across = clamp(a + f * 0.35, -1.0, 1.0);
        float h = sqrt(saturate(1.0 - across * across)) * sqrt(saturate(1.0 - f * f * 3.2));
        yarn = float4(f + abs(x) * 0.8, across * side, column * 2.0 + side + row * 0.37, 1.0);
        return h * (0.82 + 0.18 * smoothstep(-0.5, 0.4, f));
    }
    float2 cell = floor(p), f = p - cell - 0.5;
    float here = GalaxyMicroOver(cell, weave);
    float2 s = f < 0.0 ? -1.0 : 1.0;
    float2 t = smoothstep(0.0, 1.0, abs(f) * 2.0) * 0.5;
    float warpLift = lerp(here, GalaxyMicroOver(cell + float2(0, s.y), weave), t.y);
    float weftLift = 1.0 - lerp(here, GalaxyMicroOver(cell + float2(s.x, 0), weave), t.x);
    float2 across = f / 0.47;
    float2 round2 = sqrt(saturate(1.0 - across * across));
    float warp = across.x * across.x < 1.0 ? round2.x * 0.5 + warpLift * 0.5 : 0.0;
    float weft = across.y * across.y < 1.0 ? round2.y * 0.5 + weftLift * 0.5 : 0.0;
    yarn = warp >= weft ? float4(p.y, across.x, cell.x, 1.0) : float4(p.x, across.y, cell.y + 71.0, 0.0);
    return max(warp, weft);
}

/// 糸の中の繊維(撚りの入った細い筋)。0〜1
float GalaxyMicroFiber(float4 yarn)
{
    float angle = asin(clamp(yarn.y, -0.999, 0.999)) * 2.2;
    float wave = GalaxyValueNoise2(float2(yarn.x * 1.7, yarn.z * 3.1)) * 1.5;
    float s = (angle + yarn.x * 1.8 + wave) * 2.6;
    float line1 = abs(frac(s) - 0.5) * 2.0;
    float line2 = abs(frac(s * 2.3 + 0.37) - 0.5) * 2.0;
    return line1 * 0.65 + line2 * 0.35;
}

/// 髪: 流れと直交する位置 across(mm)・沿う位置 along(mm)での 1 本の毛。x=高さ(0〜1) y=毛の乱数 z=毛の中の位置(-1〜1)
float3 GalaxyMicroStrand(float across, float along, float width)
{
    across += (GalaxyValueNoise2(float2(across * 0.6, along * 0.05)) - 0.5) * 1.2;
    float u = across / width;
    float id = floor(u);
    float r = GalaxyMicroHash2(float2(id, 3.0)).x;
    float f = u - id - 0.5 + (GalaxyValueNoise2(float2(along * 0.12, id * 7.7)) - 0.5) * 0.25;
    float a = clamp(f / (0.40 + 0.10 * r), -1.0, 1.0);
    return float3(sqrt(1.0 - a * a) * (0.7 + 0.3 * r), r, a);
}

/// 高さの傾き slope(面の上の向き)に、光が当たる側を明るく・反対側を暗くする量(1=そのまま)。
/// 段の影の計算へ混ぜずに地の色へ掛けるので、アニメ塗りの影の境目は乱れない
half GalaxyMicroRelief(float2 slope, float3 lightTS)
{
    // 正面からの光でも凹凸が読めるように、左上からの弱い光を足す
    float2 dir = lightTS.xy + float2(-0.25, 0.45);
    float lit = dot(-slope, dir) / sqrt(1.0 + dot(slope, slope));
    return (half)(1.0 + clamp(lit, -0.6, 0.6));
}

/// 指の腹 p の中なら、中心からの位置と向きを入れる
void GalaxyMicroPad(float4 p, float2 uv, float id, inout float2 pad, inout float2 axis, inout half padMask, inout float seed)
{
    if (p.w <= 0.0) return;
    float2 d = (uv - p.xy) * _MicroUvMeters.xy * 1000.0;
    float2 up = float2(-sin(p.z), cos(p.z));
    float2 q = float2(dot(d, float2(up.y, -up.x)), dot(d, up)) / p.w * 8.0;
    half m = (half)(1.0 - smoothstep(0.70, 1.0, length(q / float2(8.0, 11.0))));
    if (m <= padMask) return;
    padMask = m; pad = q; axis = up; seed = id;
}

void GalaxyMicroSkin(inout half3 color, float2 mm, float2 uv, float px, float3 lightTS)
{
    // 指の腹(指紋の範囲)を探す
    float2 pad = 0, axis = float2(0, 1);
    half padMask = 0;
    float seed = 0;
    float3 fade = float3(GalaxyMicroFade(0.17, px), GalaxyMicroFade(0.10, px), GalaxyMicroFade(0.52, px) * _MicroPrints);
    if (fade.x + fade.y + fade.z <= 0.0) return;
    UNITY_BRANCH if (fade.z > 0.0)
    {
        // 配列に入れて番号で引くと、GPU の一時メモリに置かれて極端に遅くなる
        GalaxyMicroPad(_MicroPad0, uv, 0.0, pad, axis, padMask, seed);
        GalaxyMicroPad(_MicroPad1, uv, 13.7, pad, axis, padMask, seed);
        GalaxyMicroPad(_MicroPad2, uv, 27.4, pad, axis, padMask, seed);
        GalaxyMicroPad(_MicroPad3, uv, 41.1, pad, axis, padMask, seed);
        GalaxyMicroPad(_MicroPad4, uv, 54.8, pad, axis, padMask, seed);
        GalaxyMicroPad(_MicroPad5, uv, 68.5, pad, axis, padMask, seed);
        GalaxyMicroPad(_MicroPad6, uv, 82.2, pad, axis, padMask, seed);
        GalaxyMicroPad(_MicroPad7, uv, 95.9, pad, axis, padMask, seed);
        GalaxyMicroPad(_MicroPad8, uv, 109.6, pad, axis, padMask, seed);
        GalaxyMicroPad(_MicroPad9, uv, 123.3, pad, axis, padMask, seed);
    }
    half cavity;
    float2 slope = GalaxyMicroSkinSlope(mm, px, pad, axis, padMask, seed, fade, cavity) * _MicroStrength;
    // くぼみは灰色ではなく、血色のある濃い色へ
    half3 deep = color * half3(0.80h, 0.52h, 0.48h);
    color = lerp(color, deep, saturate(cavity * _MicroStrength));
    color *= lerp(half3(1, 1, 1), GalaxyMicroRelief(slope, lightTS), half3(0.62h, 0.85h, 0.88h));
}

void GalaxyMicroCloth(inout half3 color, float2 mm, float px, float3 lightTS, float3 viewTS)
{
    float pitch = 0.55;
    half fade = GalaxyMicroFade(pitch, px);
    if (fade <= 0.0h) return;
    float2 p = mm / pitch;
    float4 yarn;
    // 糸の重なりの奥行き: 視線をたどって、最初に当たる糸の面を探す
    UNITY_BRANCH if (fade > 0.5h)
    {
        float2 dir = -viewTS.xy / max(viewTS.z, 0.3) * (0.55 * _MicroDepth);
        float level = 1.0;
        float2 at = p;
        [loop] for (int i = 0; i < 12; i++)
        {
            if (GalaxyMicroClothHeight(at, _MicroWeave, yarn) >= level) break;
            level -= 1.0 / 12.0;
            at += dir / 12.0;
        }
        p = lerp(p, at, saturate(fade * 2.0h - 1.0h));
    }
    float e = max(px / pitch * 0.75, 0.01);
    float3 heights = 0;
    [loop] for (int k = 2; k >= 0; k--)
        heights += GalaxyMicroClothHeight(p + float2(k == 1, k == 2) * e, _MicroWeave, yarn) * float3(k == 0, k == 1, k == 2);
    float h = heights.x;
    float2 slope = clamp((heights.yz - h) / e, -1.4, 1.4) * 0.55;
    half fiberFade = GalaxyMicroFade(pitch * 0.12, px);
    half fiber = (half)lerp(0.6, GalaxyMicroFiber(yarn), fiberFade);
    half tone = (half)(GalaxyMicroHash2(float2(yarn.z, yarn.w * 5.0)).x - 0.5) * 0.14h;
    half shade = lerp(0.42h, 1.10h, (half)smoothstep(0.05, 0.75, h)) * (1.0h + tone) * (0.76h + 0.40h * fiber);
    shade *= GalaxyMicroRelief(slope, lightTS);
    // すき間は布の色を濃くした色へ(白い布でも灰色に濁らない)
    half3 deep = color * color;
    half3 lit = lerp(deep * 0.8h, color, saturate(shade)) * max(shade, 1.0h);
    color = lerp(color, lit, fade * saturate(_MicroStrength));
}

void GalaxyMicroHair(inout half3 color, float2 mm, float px, float3 lightTS)
{
    // 束 → 毛 1 本 → キューティクル(毛の表面のうろこ)
    const float width = 0.16;
    half bundleFade = GalaxyMicroFade(0.9, px), hairFade = GalaxyMicroFade(width, px), scaleFade = GalaxyMicroFade(0.022, px);
    if (bundleFade <= 0.0h) return;
    float bundle = GalaxyValueNoise2(float2(mm.x * 1.15, mm.y * 0.03)) * 0.65 + GalaxyValueNoise2(float2(mm.x * 2.9, mm.y * 0.06)) * 0.35;
    half shade = 1.0h + (half)(bundle - 0.5) * 0.34h * bundleFade * _MicroStrength;
    if (hairFade > 0.0h)
    {
        float3 strand = GalaxyMicroStrand(mm.x, mm.y, width);
        half body = lerp(0.45h, 1.12h, (half)smoothstep(0.0, 0.8, strand.x));
        half side = 1.0h + (half)(strand.z * clamp(lightTS.x - 0.2, -0.6, 0.6)) * 0.45h;
        half cuticle = 1.0h;
        if (scaleFade > 0.0h)
        {
            float ring = mm.y / 0.03 + strand.z * strand.z * 0.55 + strand.y * 9.0 + (GalaxyValueNoise2(float2(strand.z * 3.0 + strand.y * 40.0, mm.y * 26.0)) - 0.5) * 0.9;
            float edge = frac(ring);
            cuticle = 1.0h - (half)((1.0 - smoothstep(0.0, 0.16, edge)) * 0.42 - (edge - 0.5) * 0.14) * scaleFade;
        }
        half one = body * side * cuticle * (0.90h + 0.20h * (half)strand.y);
        shade *= lerp(1.0h, one, hairFade * saturate(_MicroStrength));
    }
    // 谷は髪の色を濃くした色へ
    color = lerp(color * color, color, saturate(shade)) * max(shade, 1.0h);
}

/// 瞳: 瞳の中の位置(半径 1)で、放射状の繊維・縮れの輪を足す
void GalaxyMicroIris(inout half3 color, GalaxyEyeData eye, float px)
{
    float2 q = eye.deep / max(_EyeIrisRadius, 0.05);
    float r = length(q);
    half inside = (half)(1.0 - smoothstep(0.86, 0.98, r)) * (half)smoothstep(0.02, 0.10, r);
    half fade = GalaxyMicroFade(0.05, px) * inside;
    if (fade <= 0.0h) return;
    // 描いてあるハイライト(白)と瞳孔(黒)はそのまま残す
    half light = max(color.r, max(color.g, color.b)), dark = min(color.r, min(color.g, color.b));
    half painted = (1.0h - smoothstep(0.62h, 0.85h, dark)) * smoothstep(0.03h, 0.16h, light);
    float2 dir = q / max(r, 1e-4);
    float wobble = GalaxyValueNoise3(float3(dir * 6.0, r * 7.0)) - 0.5;
    float turn = wobble * 0.16;
    dir = float2(dir.x - dir.y * turn, dir.y + dir.x * turn);
    float n1 = GalaxyValueNoise3(float3(dir * 17.0, r * 2.6));
    float n2 = GalaxyValueNoise3(float3(dir * 46.0 + 7.0, r * 5.5));
    float n3 = GalaxyValueNoise3(float3(dir * 130.0 + 3.0, r * 17.0));
    half fine = GalaxyMicroFade(0.022, px), finest = GalaxyMicroFade(0.008, px);
    // 値の山だけを細い線にする
    float fiber = pow(1.0 - abs(n1 * 2.0 - 1.0), 3.0) * 0.5
                + pow(1.0 - abs(n2 * 2.0 - 1.0), 3.0) * 0.6 * fine
                + pow(1.0 - abs(n3 * 2.0 - 1.0), 2.0) * 0.4 * finest;
    float ring = r + wobble * 0.08;
    float collar = exp(-pow((ring - 0.42) / 0.035, 2.0));
    half3 warm = lerp(color, half3(1.0h, 0.82h, 0.60h) * max(light, 0.35h), 0.45h);
    half3 detailed = color * (0.72h + 0.18h * (half)n1);
    detailed = lerp(detailed, warm * 1.18h, saturate((half)(fiber * 0.75 + collar * 0.35)));
    color = lerp(color, detailed, fade * painted * saturate(_MicroStrength));
}

/// 細部を地の色へ重ねる。lightDir=主光源の向き
void GalaxyMicroDetail(inout half3 color, float2 uv, GalaxyEyeData eye, half3 normal, float3 tangent, float3 bitangent, half3 viewDir, half3 lightDir)
{
    // 分岐の外で微分を取る
    float2 mm = uv * _MicroUvMeters.xy * 1000.0 / max(_MicroScale, 0.05);
    float px = max(length(ddx(mm)), length(ddy(mm)));
    float2 local = eye.deep / max(_EyeIrisRadius, 0.05);
    float irisPx = max(length(ddx(local)), length(ddy(local)));
    float3 lightTS = float3(dot(lightDir, tangent), dot(lightDir, bitangent), dot(lightDir, normal));
    float3 viewTS = float3(dot(viewDir, tangent), dot(viewDir, bitangent), dot(viewDir, normal));
    if (_MicroKind < 1.5h) GalaxyMicroSkin(color, mm, uv, px, lightTS);
    else if (_MicroKind < 2.5h) GalaxyMicroCloth(color, mm, px, lightTS, viewTS);
    else if (_MicroKind < 3.5h)
    {
        // 毛の流れ: 天使の輪と同じ向き
        bool alongU = _AnisoDirection < 0.5h;
        GalaxyMicroHair(color, alongU ? mm.yx : mm, px, alongU ? lightTS.yxz : lightTS);
    }
    else if (_EYE && eye.inside > 0.0h) GalaxyMicroIris(color, eye, irisPx);
}
#endif
