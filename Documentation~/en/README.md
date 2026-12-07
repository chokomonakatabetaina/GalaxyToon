# GalaxyToon Documentation (English)

[日本語](../ja/README.md) | English

This documentation explains GalaxyToon screen by screen and feature by feature. For installation and basic usage, see the [README](../../README.en.md) at the top of the repository.

Setting names are written as they appear when the Inspector language is set to **English**. Menu items and tool windows are shown in Japanese, so they are written as the Japanese name followed by an English translation, e.g. **瞳の範囲を探す** (Find Iris Area).

## Inspector

- [Inspector](inspector.md) — render mode, presets, search, texture comparison, reset
- [Presets](presets.md) — what every preset sets

## Shader `GalaxyShader/Toon`

| Page | Sections |
|---|---|
| [Basic, Lighting, Shadow](shader-basic.md) | Basic (Color / Normal) / Color Adjustment / Metallic, Smoothness, Reflection / Triplanar / Lighting / Shadow / Anime Shading |
| [Face, Eyes, Hair](shader-face-hair.md) | Face / Eyes / Blush / Hair Sway / Hair Shadow / Stencil |
| [Highlight, Rim, Emission](shader-highlight.md) | Highlight, MatCap / Anisotropic Highlight / Backlight / Rim Light / Glitter, Refraction / Emission / Layers 1–3 |
| [Wet, Sweat, Liquid, Dirt](shader-surface-fx.md) | Wet / Sweat / Liquid / Foam / Rain / Dirt, Scratches |
| [Outline, Dissolve, Near Fade](shader-outline-dissolve.md) | Outline / Dissolve / Fade When Camera Is Close |
| [Skin and Cloth](shader-skin-cloth.md) | SSS / Stockings / Fishnet Dent / Clear Coat, Velvet |
| [Toon Plus](shader-toon-plus.md) | Light, shadow, rim, perspective, vertex colors, contact shadow, starry sky, nose line, packed mask, audio |
| [Shape Changes and Script Inputs](shader-shape.md) | Inflate / Leg Push / Soft Touch / Skirt Shadow / Back Light / Flatten |

## Shader `GalaxyShader/ToonFur`

- [Fur](shader-fur.md)

## Screen Effects, Audio, Volume

- [Screen Effects, Audio, Volume](rendering.md) — Galaxy Screen Line / Glow / Paint / Character Shadow / Toon Volume / Audio React

## Editor Tools

- [Editor Tools](editor-tools.md) — every tool in the `Tools > GalaxyToon` menu (migrating from other shaders, finding eyes and cheeks, SDF shadow maps, and more)

## Changes in 1.0.3

- **Feature switches are now dynamic branches**: adding features does not add compile waits, and switching features in a built app never makes the material disappear.
- **Tools usable from a built app**: presets, migration, eye / cheek detection, SDF shadow map, and thickness map logic moved to Runtime → [Editor Tools](editor-tools.md#using-the-tools-from-a-built-app)
- **Lite Toon Mode** → [Basics, Light, Shadow](shader-basic.md)
- **Sphere Toward Cylinder / Gaze Offset / Face Gloom** → [Face, Eyes, Hair](shader-face-hair.md)
- **Push Rim Toward Screen Direction** → [Highlight, Rim, Emission](shader-highlight.md)
- **Outline Glow** → [Outline, Dissolve, Fade](shader-outline-dissolve.md)
- **Volume Rim Tint / Lit Tint / Night, Time-of-Day Presets** → [Screen Effects, Audio, Volume](rendering.md)
- **Migration**: MToon shade textures are copied; the MToon10 shadow border conversion is fixed
- **See-Through Bangs**: rebuilds when the hair is swapped in Play mode
- **English tool windows**: the Normal Map, SDF Shadow Map, Thickness Map, and Ramp Editor windows now follow the English setting. Properties that had no English name in the Inspector now have one
- **Help**: screenshots of the tool windows → [Editor Tools](editor-tools.md)
