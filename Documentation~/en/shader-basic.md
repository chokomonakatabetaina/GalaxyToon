# Shader: Basic, Lighting, Shadow

[Documentation index](README.md)

Sections of `GalaxyShader/Toon` for color, surface, lighting, and shadows.

- [Basic](#basic)
- [Color Adjustment](#color-adjustment)
- [Metallic, Smoothness, Reflection](#metallic-smoothness-reflection)
- [Triplanar](#triplanar)
- [Lighting](#lighting)
- [Shadow](#shadow)
- [Anime Shading](#anime-shading)

---

## Basic

Section **Basic (Color / Normal)**: base color and surface bumps.

| Setting | Description |
|---|---|
| Main Texture | Base color texture. Alpha is used as opacity in Cutout and Transparent modes |
| Main Color | Color multiplied with the texture. Alpha is opacity |
| Normal Map | Texture describing the direction of bumps. Shading, highlights, and rim follow the bumps |
| Normal Strength | How strongly the normal map applies (0–2) |
| Detail Normal Map | A second normal map with fine bumps layered on the first. Can be tiled finely |
| Detail Normal Strength | How strongly the detail normal map applies (0–2) |
| Detail Normal Emboss | Brightens and darkens the fine bumps of the detail normal map according to the light direction (0–2). Weave and grain stay visible away from the shadow border |
| Bumps in the Shadow Border | At 1, bumps also shape the shadow. At 0, the shadow shape stays smooth and bumps show only in highlights, rim, and reflections. Lower it when the shadow border looks jagged |
| Back Face Color | Gives surfaces seen from behind their own color (cape or skirt lining) when Render Face draws back faces. Alpha is strength; 0 is the same as the front |
| Shade the Back Faces | Pushes surfaces seen from behind (inside of a skirt, inside of back hair) to the shadow side |
| Occlusion (AO Map) | Darkness of crevices and overlaps. Darker areas fall into shadow more easily |
| Occlusion Strength | How strongly the AO map applies |
| Crevice AO | Uses the camera depth texture to darken the inside of crevices and overlaps. Follows the pose and camera (needs **Depth Texture** in the URP Asset) |
| Crevice Strength / Radius | Effect strength and search radius (cm) |
| Lite Toon Mode | When ON, only color, shadow, face, eye, rim, highlight, emission, and outline are computed. Other features are skipped even if their values are set (for distant characters or crowds; added in 1.0.3) |

> If you have no normal map, create one from the main texture with **Tools > GalaxyToon > ノーマルマップを作る** (Create Normal Map).

## Color Adjustment

Changes the colors without repainting the texture. Turns on when any value differs from its default.

| Setting | Description |
|---|---|
| Hue Shift | Rotates the hue (-0.5 to 0.5; ±0.5 gives the opposite color) |
| Saturation | 0 = grayscale, 1 = unchanged, 2 = vivid |
| Brightness | 0 = black, 1 = unchanged |
| Gamma | Changes the midtones. 1 = unchanged |

## Metallic, Smoothness, Reflection

Section **Metallic / Smoothness / Reflection**. The values mean the same as URP's Metallic and Smoothness. Turns on when Metallic or Smoothness is above 0.

| Setting | Description |
|---|---|
| Metallic | 0 = non-metal, 1 = metal. The more metallic, the darker the base color and the more reflections take on the base color |
| Smoothness | 0 = rough, 1 = glossy. The glossier, the smaller and sharper the highlight and reflection |
| Metallic / Smoothness Map | R = metallic, A = smoothness (same layout as URP) |
| Reflection Strength | Strength of reflection probe reflections |
| Reflection Steps | How many bands reflections are split into. 0 = smooth; more steps look more toon-like |

## Triplanar

Section **Triplanar (No UVs Needed)**. Projects the texture from three world axes onto models without UVs (buildings, rocks) or with stretched UVs.

| Setting | Description |
|---|---|
| Triplanar | When ON, the main texture is applied in world space instead of by UV |
| Triplanar Tiling | Repeats per meter |
| Triplanar Edge Sharpness | How the three projections blend. Higher values give sharper seams |

## Lighting

Which light illuminates the material and the brightness range.

| Setting | Description |
|---|---|
| Main Light | **CharacterLight**: the character light from `GalaxyToonLight` (the scene's main light if none is placed)<br>**SceneMainLight**: the scene's main light<br>**BakedLightAndShadowOnly**: only lightmap light and cast shadows (for baked environments) |
| Min Brightness | Never darker than this. Prevents pitch-black results in dark scenes |
| Max Brightness | Never brighter than this. Prevents blown-out highlights |
| Use Max Brightness | When OFF, brightness is not capped (ON by default). The cap lowers the whole color while keeping the hue of the light |
| Ignore Light Color | At 1, the light color is made grayscale and only its brightness is used |
| Ambient Strength | How much scene ambient light (Skybox / Ambient) is added |
| Additional Light Strength | How much point and spot lights are added. At 0, additional lights are not computed |
| Baked Light Steps | How many bands lightmap light is split into. 0 = smooth |
| Fill Light Color | Slightly brightens only the camera-facing part of the shadow side (keeps the light/shadow shape). A is the strength |

- Cast shadows are always read from the scene main light's shadow map, regardless of the Main Light setting.
- Additional lights are cut into lit / unlit at the Shadow 1 border, which gives a toon-like look. Materials that use Specular or Smoothness also show highlights from additional lights.
- URP **Rendering Layers** (choose which lights affect this character) and **Light Cookies** (light patterns such as sunlight through leaves or a window) are supported.

## Shadow

Splits lighting into up to three shadow steps.

### Stepped Shadows

| Setting | Description |
|---|---|
| Shadow 1 Color | Color of the first shadow step. Alpha is opacity |
| Shadow 1 Border | Where the shadow starts. Higher values give a wider shadow |
| Shadow 1 Blur | Blur of the border. 0 = crisp |
| Lit-Side Form Shading | Keeps the shadow steps and adds a smooth gradient on the lit side following the surface direction (0–1). Gives volume to cheeks and round surfaces |
| Shadow 2 Color / Border / Blur | Second shadow step. Turns on when the color alpha is above 0 |
| Shadow 3 Color / Border / Blur | Third shadow step. Turns on when the color alpha is above 0 |
| Shadow Strength Mask | Darker R gives weaker shadows. Paint areas that should not get shadows |
| Shade Color Map | A hand-painted shadow color image. When set, the color inside the shadow comes from this image instead of base x shadow color (a hue-shifted shade, not just a darker base) |
| Shadow Bias Mask | R shifts the shadow border. Gray (0.5) = unchanged, whiter = less shadow, blacker = more shadow. Use it to shape shadows by hand (cheeks, under the nose) |
| Shadow Bias Mask Strength | How much the mask shifts the border |
| Receive Shadows from Other Objects | How much shadow cast by other objects (or itself) is received |
| Skirt Shadow Receive | Shades the inside of a skirt and the legs just below the hem. The skirt shape comes from a script ([Shape Changes and Script Inputs](shader-shape.md#skirt-shadow)) |
| Shadow Terminator Fade | Keeps low-poly facets from showing up as bands in the cast shadow. 0 = off |
| Border Anti-aliasing | Reduces jaggies on shadow borders |

### Shadow Pattern / Manga Shadow

| <img src="../Images/75_Shadow_Pattern.png" width="240" alt="Shadow Pattern"> | <img src="../Images/76_Hatching.png" width="240" alt="Hatching"> | <img src="../Images/77_Halftone.png" width="240" alt="Halftone"> |
|---|---|---|
| Shadow Pattern | Hatching | Halftone |

| Property | Description |
|---|---|
| Shadow Pattern Strength / Color / Density / Width | Diagonal lines stuck to the model inside shadows. Darker shadow = thicker lines; they follow the body as it moves |
| Manga Style | Fill (flat color), Hatching (diagonal lines; cross lines in darker areas), or Halftone (bigger dots where darker). Drawn in screen space |
| Manga Spacing / Angle | Spacing on screen (px) and angle (degrees) |
| Manga Width | Hatching line width as a fraction of the spacing |

### Ramp

Defines shadow colors with a gradient image. When a texture is assigned, the ramp replaces the stepped shadows.

| Setting | Description |
|---|---|
| Shadow Ramp | Gradient image: left = darkest, right = lit |
| Ramp Rows | How many gradients (one per body part) are stacked vertically in the image |
| Ramp Row | Which row to use when there is no part ID map (0 = top) |
| Part ID Map | R selects the row per pixel (0 = top … 1 = bottom) |

> Create a ramp template with **Tools > GalaxyToon > ランプのひな形を作る** (Create Ramp Templates) (four rows from the top: skin / hair / clothes / metal). Repaint it in an image editor.

## Anime Shading

Section **Anime Shading (Japanese Anime Style)**. Turns on with the **Anime Shading** toggle; when OFF, the look is unchanged.

| Setting | Description |
|---|---|
| Illustration Mode | **Standard**: normal rendering<br>**FullCel**: shows the painted colors as they are. No lighting, shadows, reflections, or fog (layers and dissolve still apply)<br>**Anime**: adds a single shadow step from the main light to the painted colors. Materials using the SDF face shadow use its border |
| Anime Shadow Threshold | For the Anime mode. Position of the shadow border (-1 to 1) |
| Anime Shadow Strength | For the Anime mode. Strength of the shadow. Its color comes from Shadow Hue Shift / Saturation / Brightness below |
| Anime Key Light Color Influence | For the Anime mode. How much the main light color tints the result (0–1) |
| Anime Shading | ON / OFF |
| Crisp Shadow Edges | Makes shadow borders thin like cel shading |
| Shadow Hue Shift | Rotates the shadow hue. - toward blue-violet, + toward reddish |
| Shadow Saturation | Saturation of the shadow color derived from the base color |
| Shadow Brightness | Brightness of the shadow color. Lower is darker |
| Shadow Edge Color | Color of a thin band at the shadow border (e.g. a red terminator line on skin). Alpha is strength |
| Shadow Edge Color Width | Width of the band |
| Keep Painted Colors | Keeps painted colors from being dulled by uneven lighting |
| Remove Fine Bumps | Weakens normal maps for flat fills |
| Remove Fine Texture Detail | Evens out dirt and unevenness in the texture into flat colors |
| Detail Removal Strength | Blur strength used to even out detail (mip level) |
| Remove Realistic Gloss / Reflections | Removes realistic metallic, gloss, and reflection |

The setting for a constant screen-space outline width is under [Outline](shader-outline-dissolve.md#outline).
