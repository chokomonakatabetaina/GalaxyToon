# 水（Galaxy Water）

キャラが入れる水面です。空の GameObject に **GalaxyToon > Galaxy Water** を付けると、その高さが水面になります。
URP アセットの **Depth Texture** と **Opaque Texture** をオンにしてください。

## できること

- **水面**：底の屈折、深さによる水の色、集光模様、映り込み、日の光のきらめき、物との境目の泡、雨の輪。
- **キャラの動き**：Humanoid のキャラが動くと、体が水面を横切る所から波紋・航跡・泡・しぶきが出ます。設定は要りません。
- **濡れ**：浸かった部位（腿・すね・手など 16 か所）だけが濡れます。水から出ると、しずく → つや → 布の濃さ の順に乾きます。`GalaxyShader/Toon` のマテリアルに効きます。
- **水中**：カメラが水に入ると、水の色・光の筋・底の集光模様に変わります。水面から出た直後は、レンズを水が流れます。

## 主な項目

| 項目 | 説明 |
|---|---|
| Size / Ripple Area / Ripple Center | 水面の広さ・波紋を計算する広さ・波紋の中心。波紋・泡は Ripple Area の中だけに出ます。広いほど粗くなります |
| Water Color / Murk / Absorption | 水の色・濁り・1m で吸われる光。Murk を上げると底が見えなくなります |
| Wave Height / Wave Scale / Wave Speed | 風の波の高さ・細かさ・速さ |
| Flow | キャラが進む向きと速さ。その場で歩くモーションのとき、水を後ろへ流します |
| Rain | 雨の輪と、キャラの全身の濡れ |
| Wet Strength / Wet Margin | 浸かった所を濡らす強さ / 水面より上まで濡れる高さ |
| Base Wet | 水に入らなくても全身を濡らす量（雨のあと・湯上がり） |
| Dry Seconds | すっかり乾くまでの時間（秒）。0 で乾きません |

水面の色や映り込みは、マテリアル `GalaxyShader/Water` を作って **Surface Material** に入れると変えられます。
そのマテリアルの **水たまり** を 1 にすると、板や石の床に重ねる濡れた面になります。

## スクリプト

```csharp
var water = GalaxyToon.GalaxyWater.Active;
water.Disturb(position, 0.1f, -0.03f, 0.3f);              // 物が落ちた波紋（半径 m・高さ m・泡）
water.foamSources.Add(new Vector4(x, z, 0.5f, 1f));       // 滝つぼなど、泡を出し続ける所
water.Dry();                                              // すぐに乾かす
```

水に浮く物・雨・湯気には `GalaxyShader/WaterParticle` と、`GalaxyWaterCommon.hlsl` の `GalaxyWaterHeight(xz)` が使えます。

## 制限

- 水面は 1 つの場面に 1 枚です。
- 同時に濡れるのは 4 人までです。
- 映り込みは、画面に写っている物だけです。無い所は空の色になります。
- 水面より下にある半透明の物（描画モードが半透明のマテリアル・パーティクル）は、水の上からは見えません。泡の粒は、カメラが水中にあるときだけ見えます。
