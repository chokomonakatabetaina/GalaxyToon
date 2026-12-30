#ifndef GALAXY_TOON_GLOBALS_INCLUDED
#define GALAXY_TOON_GLOBALS_INCLUDED

// GalaxyToon: 本体(GalaxyShader/Toon)とファー(GalaxyShader/ToonFur)の両方が読む、シーン全体の値。
// マテリアルの値(UnityPerMaterial)は、シェーダーごとに違うのでここに置かない。

// GalaxyToonLight が毎フレーム設定する「キャラ専用の固定ライト」。未設定(0)ならシーンのメインライトを使う。
float4 _AdvToonLightDir;
half4 _AdvToonLightColor;
// キャラ 1 体だけのライト(GalaxyToonLight の「対象」。Renderer ごとの MaterialPropertyBlock で入る。xyz=向き w=夜の量。0 ならグローバルの値)
float4 _GalaxyLocalLightDir;
half4 _GalaxyLocalLightColor;
bool GalaxyHasLocalLight() { return dot(_GalaxyLocalLightDir.xyz, _GalaxyLocalLightDir.xyz) > 1e-4; }
/// キャラ専用の固定ライトの向き(キャラ 1 体だけのライトがあればそちら。0 なら未設定)
float3 GalaxyToonLightDir() { return GalaxyHasLocalLight() ? _GalaxyLocalLightDir.xyz : _AdvToonLightDir.xyz; }
half3 GalaxyToonLightColor() { return GalaxyHasLocalLight() ? _GalaxyLocalLightColor.rgb : _AdvToonLightColor.rgb; }
// 後ろからの光(逆光のリム。グローバル。使う側のスクリプトが設定。a=0 なら何もしない)。xyz=光の来る向き(ワールド)
float4 _GalaxyBackLightDir;
half4 _GalaxyBackLightColor; // rgb=色 a=強さ
// 水に入って濡れた体(GalaxyWater が Renderer ごとに入れる。中身は GalaxyToonWet.hlsl)。x=部位の始まり y=部位の数 z=濡れの強さ w=いま水に入っている
float4 _GalaxyWetBody;
half _GalaxyShadeFade; // 影をどれだけ薄くするか(ビューアの影の強さ。0=そのまま 1=影なし)

// キャラ専用のシャドウマップ(Galaxy Character Shadow Feature が入れる)。x=濃さ y=1 画素の大きさ z=ぼかし w=使うか
TEXTURE2D_SHADOW(_GalaxyCharShadowMap);
float4x4 _GalaxyCharShadowMatrix;
float4 _GalaxyCharShadowParams;

// Volume でまとめて調整(Galaxy Toon Volume Feature が、カメラごとに Volume の値を入れる。入っていなければ 0 = 何もしない)
float4 _GalaxyVolumeA; // x=リムの倍率 - 1 y=影を暗くする量 z=彩度(-1〜1) w=明るさの倍率 - 1
float4 _GalaxyVolumeB; // rgb=影の色 - 1(白 = 0) w=輪郭線の太さの倍率 - 1
float4 _GalaxyVolumeC; // rgb=光の側の色 - 1(白 = 0) w=夜の量
float4 _GalaxyVolumeD; // rgb=リムの色 - 1(白 = 0)

/// Volume の調整: 影の側を影の色で染めて暗くし、彩度・明るさを変える(lit は光の当たり具合 0〜1)
half3 GalaxyVolumeApply(half3 color, half lit)
{
    half shade = 1.0h - saturate(lit);
    color *= lerp(1.0h + (half3)_GalaxyVolumeC.rgb, (1.0h + (half3)_GalaxyVolumeB.rgb) * (1.0h - (half)_GalaxyVolumeA.y), shade);
    half luma = dot(color, half3(0.2126h, 0.7152h, 0.0722h));
    color = lerp(luma.xxx, color, 1.0h + (half)_GalaxyVolumeA.z);
    return max(color * (1.0h + (half)_GalaxyVolumeA.w), 0.0h);
}

/// 光の色を scale 倍する。いちばん明るい成分が limit を超えないように、色味を保って抑える(掛けた後の値で測ると、灯りのすぐ近くで 16 ビットの値があふれて黒い点になる)
half3 GalaxyScaleLight(half3 color, half scale, half limit) { return color * min(scale, limit / max(max(color.r, color.g), max(color.b, 1e-3h))); }

/// Rendering Layers で、この物から外したライトか。URP の機能がオフの間はマスクに古い値が残るので、キーワードで見分ける(ビルドでは URP が使う方だけを残すので、組み合わせは増えない)
bool GalaxyLightLayerOff(uint layerMask)
{
    #if defined(_LIGHT_LAYERS)
        return (layerMask & GetMeshRenderingLayer()) == 0;
    #else
        return false;
    #endif
}

#if defined(UNIVERSAL_REALTIME_LIGHTS_INCLUDED) // Lighting.hlsl を先に読むパス(本体・ファー)だけ
/// 追加ライト1つ。URP の Rendering Layers で外したライトは 0、Light Cookie の模様は光の色に掛ける
Light GalaxyToonAdditionalLight(uint lightIndex, float3 positionWS)
{
    Light light = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
    if (GalaxyLightLayerOff(light.layerMask)) light.color = 0;
    if (_LIGHT_COOKIES)
    {
        #if USE_CLUSTER_LIGHT_LOOP
            light.color *= SampleAdditionalLightCookie(lightIndex, positionWS);
        #else
            light.color *= SampleAdditionalLightCookie(GetPerObjectLightIndex(lightIndex), positionWS);
        #endif
    }
    return light;
}
#endif

#endif
