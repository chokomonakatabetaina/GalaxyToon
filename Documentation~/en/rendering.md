# Screen Effects, Audio, Volume

[Documentation index](README.md)

Features that work outside the material (added in 1.0.2). To add a Renderer Feature, select the **Universal Renderer Data** you use and click **Add Renderer Feature** in the Inspector.

- [Galaxy Screen Line](#galaxy-screen-line)
- [Galaxy Glow](#galaxy-glow)
- [Galaxy Paint](#galaxy-paint)
- [Galaxy Character Shadow](#galaxy-character-shadow)
- [Galaxy Toon Volume](#galaxy-toon-volume)
- [Galaxy Audio React](#galaxy-audio-react)
- [Galaxy Toon Light (per character)](#galaxy-toon-light-per-character)
- [Galaxy Toon Anime Lines (Inner Lines and Diffusion)](#galaxy-toon-anime-lines-inner-lines-and-diffusion)
- [Galaxy Toon Scene Look (Applying Exported Lighting)](#galaxy-toon-scene-look-applying-exported-lighting)
- [Motion Vectors](#motion-vectors)

---

## Galaxy Screen Line

Draws silhouette lines and inner lines (fingers, overlaps, part borders) on screen from depth and normal differences. Lines sit outside the silhouette, so characters don't look thinner. Works together with the extruded outline.

| Property | Description |
|---|---|
| Thickness | Line width |
| Depth Threshold | Silhouette lines: a line where the neighbor is closer by this ratio (depth difference ÷ depth) |
| Normal Threshold | Inner lines: a line where the normal difference (1 − dot) exceeds this |
| Strength | Line opacity |
| Darken | Color multiplier on the line. Lower = darker |
| Max Distance | No lines beyond this distance (m) |
| Object Lines | Also draws lines where the object (the material's object ID `_ObjectId`) changes, e.g. where clothes overlap the body |

> Uses the camera depth and normal textures.

## Galaxy Glow

Softly blooms only the bright areas. Tunable separately from Bloom.

| Property | Description |
|---|---|
| Threshold | Areas brighter than this glow (brightest color channel) |
| Softness | Smoothness of the threshold |
| Intensity | Glow strength |
| Spread | Glow spread (pixels) |
| Character Depth | Areas farther than this from the camera (m, the background) don't glow. 0 = whole screen |

## Galaxy Paint

Smooths out uneven paint (Kuwahara filter) and steps the brightness, without changing hue. Intended for backgrounds.

| Property | Description |
|---|---|
| Radius | Smoothing radius (1–4) |
| Levels | Number of brightness steps. 0 = no stepping |
| Strength | Effect strength |

## Galaxy Character Shadow

A high-resolution shadow map in a tight area around the characters. Self-shadows from bangs, fingers, collars, and chins come out crisp. **Galaxy Toon Light** (the dedicated character light) also casts shadows. Applies to characters with **Galaxy Toon Face**.

| Property | Description |
|---|---|
| Resolution | Shadow map size (pixels). Default 4096 (since 1.0.4) |
| Strength | Shadow darkness |
| Softness | Shadow edge blur (pixels). Default 4 (since 1.0.4) |
| Depth Bias / Normal Bias | Offsets that prevent self-shadow artifacts (multiples of the texel size) |

## Galaxy Toon Volume

With **Add Override > GalaxyToon > Galaxy Toon** on a Volume, you can change rim, shadow, color, and outline width for all characters per scene or time of day. Also add **Galaxy Toon Volume Feature** to the Renderer (**Tools > GalaxyToon > Volume を有効にする** / Enable Volume does it for you). In the sample scene, the buttons on the right switch presets (Off, Default, Sunset, Night, Pastel, Crisp).

| Property | Description |
|---|---|
| Rim | Rim strength multiplier |
| Rim Tint | Color multiplied onto the rim (white = unchanged) |
| Lit Tint | Color multiplied onto the lit side (white = unchanged) |
| Shadow Darken | Extra darkening on the shadow side |
| Shadow Tint | Color multiplied onto the shadow side (white = unchanged) |
| Night | Night ramp amount. Only affects materials with the day/night ramp turned on |
| Saturation | Saturation (-1 = gray, +1 = double) |
| Brightness | Brightness (-1 to +1) |
| Outline Width | Outline width multiplier |

For materials that should not be affected (such as eyes), turn off **Volume Receive** in Toon Plus.

The **Time-of-Day Presets** buttons at the top of the Inspector (Default, Sunrise, Day, Sunset, Night, Rainy) fill in the lit, shadow, and rim colors, night amount, saturation, and brightness at once (outline width is left as is). From a script, call it on the `GalaxyToonVolume` taken from the Volume Profile: `if (profile.TryGet(out GalaxyToonVolume volume)) volume.ApplyPreset(GalaxyToonTimeOfDay.Sunset);`

## Galaxy Audio React

Measures the playing audio in low, mid, and high bands and writes the global `_GalaxyAudio` (x = low, y = mid, z = high, w = all). Pick a band in the material's Toon Plus section and raise "Audio Emission" and the others to pulse glow and line width with the sound.

| Property | Description |
|---|---|
| Source | The audio source to measure. Empty = everything you hear |
| Gain | Level multiplier (match it to the song volume) |
| Attack / Release | How fast the level rises / falls |
| Low Max / Mid Max | Low/mid and mid/high band borders (Hz) |

## Galaxy Toon Light (per character)

Since 1.0.2, putting a character in **Target** lights only that character (light direction, color, and brightness per character). Empty = all characters. **Night** is the day/night ramp mix amount (Ramp Day / Night in Toon Plus).

## Galaxy Toon Anime Lines (Inner Lines and Diffusion)

Add it to an object in the scene to draw inner lines and diffusion every time a Game camera renders. It does not change the Renderer asset (no Renderer Feature is needed).

| Setting | Description |
|---|---|
| Lines | Draws inner lines |
| Line Width / Line Strength | Width and strength of the lines |
| Crease Strength | Strength of lines from normal differences (creases) |
| Depth Threshold / Normal Threshold | Thresholds of depth and normal difference that produce a line |
| Line Darken / Line Saturate | Line color: how much the front color is darkened and saturated |
| Glow Strength / Glow Radius / Glow Threshold | Diffusion (bright areas blurred and layered thinly): strength, blur size, and brightness threshold |
| Max Depth / Distance Falloff | Maximum distance for lines in meters (nothing is drawn beyond it), and how much lines thin out far away |
| Shadow Thick | How much lines thicken on the shadow side and thin on the lit side |

## Galaxy Toon Scene Look (Applying Exported Lighting)

Applies the ambient light and backlight from export time to the scene. Removing or disabling it restores the previous state. It is added to the objects created by [Lighting JSON](editor-tools.md#export-and-build-lighting-json) and [prefabs from a VRM](editor-tools.md#create-a-galaxytoon-prefab-from-a-vrm).

| Setting | Description |
|---|---|
| Ambient Mode / Ambient Light / Ambient Intensity | Kind, color, and strength of ambient light |
| Ambient Probe | Spherical harmonics of the ambient light (27 values). Empty = keep the scene's |
| Back Light Dir / Back Light Color | Direction and color of the backlight |
| Shade Fade | How faint the shadow color is (0 = as the material, 1 = no shadow) |
| Light Level | Brightness that light colors are normalized to (0 = not normalized) |
| Light Ceiling Off | Removes the max brightness cap |


## Motion Vectors

A **MotionVectors** pass is included for TAA, STP, and motion blur. Shapes moved by hair sway, soft touch, wet shrink, and so on go straight into the motion vectors, so moving characters don't smear.
