# GalaxyToon ドキュメント(日本語)

日本語 | [English](../en/README.md)

GalaxyToon の機能を、画面ごと・機能ごとに説明します。導入方法とかんたんな使い方は、リポジトリトップの [README](../../README.md) を見てください。

## Inspector

- [Inspector の使い方](inspector.md) — 描画モード、プリセット、検索、テクスチャの見比べ、初期化
- [プリセット一覧](presets.md) — 全プリセットの内容

## シェーダー `GalaxyShader/Toon`

| ページ | 見出し |
|---|---|
| [基本・ライト・影](shader-basic.md) | 基本(色・立体感) / 色調補正 / 金属・つや・映り込み / トライプラナー / ライト / 影 / アニメ塗り |
| [顔・瞳・髪](shader-face-hair.md) | 顔 / 瞳 / 頬染め / 髪の揺れ / 髪の影 / ステンシル |
| [ハイライト・リム・発光](shader-highlight.md) | ハイライト・マットキャップ / 異方性ハイライト / 逆光ライト / リムライト / ラメ・屈折 / 発光 / レイヤー 1〜3 |
| [濡れ・汗・液体・汚れ](shader-surface-fx.md) | 濡れ / 汗 / 液体 / 泡 / 雨 / 汚れ・傷 |
| [輪郭線・ディゾルブ・透け](shader-outline-dissolve.md) | 輪郭線 / ディゾルブ / カメラが近いと透ける |
| [肌・布の質感](shader-skin-cloth.md) | SSS / ストッキング / 網タイツの食い込み / クリアコート・ベルベット |
| [トゥーンの強化](shader-toon-plus.md) | 光・影・リム・遠近・頂点カラー・接地影・星空・鼻線・パック型マスク・音 |
| [形を変える・スクリプトから渡す値](shader-shape.md) | ふくらむ / 脚に押される布 / 触れるとへこむ / スカートの影 / 後ろからの光 / 平面化 |

## シェーダー `GalaxyShader/ToonFur`

- [ファー](shader-fur.md)

## 画面の効果・音・Volume

- [画面の効果・音・Volume](rendering.md) — Galaxy Screen Line / Glow / Paint / Character Shadow / Toon Volume / Audio React

## エディタツール

- [エディタツール](editor-tools.md) — `Tools > GalaxyToon` メニューの全ツール(ほかのシェーダーからの移行、瞳・頬の自動検出、SDF 影マップなど)

## 1.0.3 の変更

- **機能の切り替えを動的分岐に**: 機能を足してもコンパイル待ちが増えず、ビルドしたアプリで機能を切り替えても描画が消えません。
- **ビルドしたアプリから使えるツール**: プリセット・移行・瞳と頬の検出・SDF 影マップ・厚みマップの計算を Runtime へ移しました → [エディタツール](editor-tools.md#ビルドしたアプリから使う)
- **軽いトゥーンモード** → [基本・ライト・影](shader-basic.md)
- **球を円柱へ寄せる / 視線のずらし / 顔のかげり** → [顔・瞳・髪](shader-face-hair.md)
- **リムを画面の向きへ寄せる** → [ハイライト・リム・発光](shader-highlight.md)
- **輪郭線の発光** → [輪郭線・ディゾルブ・透け](shader-outline-dissolve.md)
- **Volume の Rim Tint / Lit Tint / Night、時間帯のプリセット** → [画面の効果・音・Volume](rendering.md)
- **移行**: MToon の影テクスチャを写す。MToon10 の影の境界の換算を修正
- **前髪を透過する**: 再生中に髪を替えても作り直す
- **ツールの英語表示**: ノーマルマップ・SDF 影マップ・厚みマップ・ランプ編集の窓が英語表示に対応。Inspector で英語名が無かった項目にも英語名を追加
- **ヘルプ**: ツールの窓の画面を追加 → [エディタツール](editor-tools.md)
