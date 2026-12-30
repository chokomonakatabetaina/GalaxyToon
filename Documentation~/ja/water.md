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
| Drip Size | 濡れた体から落ちるしずくの大きさ（倍） |

水面の色や映り込みは、マテリアル `GalaxyShader/Water` を作って **Surface Material** に入れると変えられます。
そのマテリアルの **水たまり** を 1 にすると、板や石の床に重ねる濡れた面になります。

## サンプルシーン

`Samples/GalaxyToon_WaterSample.unity` を開いて再生し、画面を一度クリックすると、温泉のサルを動かせます。

| 操作 | 動き |
|---|---|
| WASD | 移動。水では浮いて泳ぎ、岸へ上がると乾いていきます |
| スペース | ジャンプ |
| クリック | その場所へ水をかける。藁のカカシに当たると、濡れて色が濃くなり、しずくが落ち、25 秒ほどで乾きます |
| ホイール | カメラのズーム。いちばん寄ると水の中、引くと水の上から全体が見えます |

サルは Humanoid ではないので、波紋・しぶき・濡れは `Runtime/GalaxyToonSampleSwimmer.cs` がスクリプトで出しています。動物・舟・ボールなどを水に入れるときの見本になります。
カカシは Humanoid なので、濡れ・しずく・乾きは **Galaxy Water** がそのまま扱います。サルは `water.Throw` を呼んでいるだけです。

## 滝

`GalaxyShader/Waterfall` は、岩の上を流れて落ちる水の膜です。落ちるほど白くなり、すじに分かれます。
サンプルシーンの滝は、岩の形に沿うメッシュを `Editor/GalaxyToonSampleSceneCreator.Water.cs` の `FallMesh` が作っています。水面の泡としぶきは `Runtime/GalaxyToonSampleWaterfall.cs` が出します。

## スクリプト

```csharp
var water = GalaxyToon.GalaxyWater.Active;
water.Disturb(position, 0.1f, -0.03f, 0.3f);              // 物が落ちた波紋（半径 m・高さ m・泡）
water.foamSources.Add(new Vector4(x, z, 0.5f, 1f));       // 滝つぼなど、泡を出し続ける所
water.Dry();                                              // すぐに乾かす
water.Throw(from, to, 1f);                                // 水をかける（1 = 手おけ 1 杯）。当たった部位が濡れる
water.HitBody += (animator, position, velocity) => { };   // かけた水がキャラに当たった
```

水に浮く物・雨・湯気には `GalaxyShader/WaterParticle` と、`GalaxyWaterCommon.hlsl` の `GalaxyWaterHeight(xz)` が使えます。

## 制限

- 水面は 1 つの場面に 1 枚です。
- 同時に濡れるのは 4 人までです。
- **描画モード** が「完全セル」「アニメ」のマテリアルには、濡れは出ません。
- 映り込みは、画面に写っている物だけです。無い所は空の色になります。
- 水面より下にある半透明の物（描画モードが半透明のマテリアル・パーティクル）は、水の上からは見えません。泡の粒は、カメラが水中にあるときだけ見えます。
