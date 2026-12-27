# Shader: Face, Eyes, Hair

[Documentation index](README.md)

Sections of `GalaxyShader/Toon` for the face, eyes, cheeks, and hair.

- [Face](#face)
- [Eyes](#eyes)
- [Blush](#blush)
- [Hair Tip Gradient](#hair-tip-gradient)
- [Hair Sway](#hair-sway)
- [Hair Shadow](#hair-shadow)
- [Stencil](#stencil)

---

## Face

Removes small shadows around the nose and cheeks for clean, anime-like face shading.

| Setting | Description |
|---|---|
| Flatten Face Shading | Bends normals toward the front of the face to remove small shadows (0–1) |
| Shade Face as a Sphere | Bends normals toward a sphere around the head for round, smooth shading (0–1) |
| Sphere Toward Cylinder | Removes the vertical part of the sphere normal, moving it toward a cylinder. The face shadow moves less when light comes from above or below (0–1; only with Shade Face as a Sphere; added in 1.0.3) |
| Use SDF Face Shadow | When ON, the shadow shape for each light angle comes from an SDF shadow map |
| SDF Face Shadow | The SDF shadow map. R = shadow border with light from the right, G = from the left |
| SDF Pitch | How much the shadow shape changes when the sun is high or low |
| SDF Ignore Cast Shadow | Reduces scene shadows most in front view and restores them in profile. Screen-space contact and self shadows can streak across the cheeks even in profile, so this control reduces them equally from every angle. Set to 1 to remove them or 0 for full strength. Hair shadows and the character shadow map remain independent. |

### How to use

1. Add **GalaxyToonFace** to the character root. The head bone direction is passed to the face material every frame, so shading follows when the head turns.
2. Set Flatten Face Shading to about 0.8 (the **Face** preset does this).
3. For SDF face shadows, create a shadow map with **Tools > GalaxyToon > SDF 影マップを作る** (Create SDF Shadow Map). The texture is assigned to the material automatically.

> Without `GalaxyToonFace`, the model's +Z axis is treated as the front of the face.

## Eyes

Section **Eyes (Depth / Highlights / Teary / Sparkle)**. Adds depth, highlights, tears, and sparkles to the iris. Works for irises painted in the face texture and for separate iris meshes.

| Setting | Description |
|---|---|
| Use Eye Effects | ON / OFF |
| Iris 1 Area / Iris 2 Area | UV rectangle containing the iris (XY = bottom-left, ZW = top-right). Effects appear only inside the circle inscribed in this rectangle |
| Iris Depth | The iris pattern shifts inward with the view angle, so it looks recessed under the cornea |
| Cornea Bulge | A clear dome in front of the iris bends the view, so the iris looks sunken. The front view does not change. 0 = only the flat shift of Iris Depth |
| Cornea Reflection | The dome reflects the surroundings and a round spot of the main light, which slide toward the rim as the head or light moves |
| Cornea Size | 1 = half of the iris area |
| Gaze Offset | Shifts the iris pattern in XY to move the gaze (in units of the iris radius). The iris edge does not move. Set it from a script to move the eyes (added in 1.0.3) |
| Gaze Offset Limit | Upper limit of the shift (0–1) |
| Eye Highlight Color | Highlight color. Alpha is strength |
| Eye Highlight Position | XY = large highlight, ZW = small highlight (-1 to 1; screen right = +X, up = +Y) |
| Eye Highlight Size | Size of the highlights |
| Teary Eyes | Highlights tremble and a shimmering water light appears below the iris |
| Sparkle Color | Color of the cross-shaped stars. Alpha is strength; 0 = none |
| Sparkle Count | Number of stars |
| Sparkle Speed | How fast they twinkle |
| Orbiting Sparkle | Strength (0–1). One cross-shaped sparkle circles along the edge of the iris. Its speed is Sparkle Speed |
| Iris Radius | Iris size, where 1 = half the iris UV area. Positions the eyelid shadow and caustic |
| Eyelid Shadow Color / Width / Softness | A soft dark band along the top of the iris (A is the strength) |
| Eye Caustic Color / Size | Brightens the bottom of the iris on the side away from the light (A is the strength) |

- Highlights are placed relative to the screen, so they face the same way even if the iris is rotated or mirrored in the texture.
- Select the character and run **Tools > GalaxyToon > 瞳の範囲を探す** (Find Iris Area) to fill in the iris areas automatically.

## Blush

Section **Blush (Embarrassed)**. Tints the cheeks and adds blush lines.

| Setting | Description |
|---|---|
| Blush | Amount (0–1). Can be changed during gameplay with `blush` on `GalaxyToonEffects` |
| Blush Color | Color. Alpha is opacity |
| Cheek Positions | UV of the cheek centers (XY = cheek 1, ZW = cheek 2) |
| Blush Size | Blush radius (UV) |
| Blush Softness | Edge softness |
| Blush Lines | Amount of diagonal hatching |
| Face Gloom | Darkens the base color from the forehead down (a pale, gloomy expression; 0 to 1). The character needs `GalaxyToonFace` |
| Face Gloom Color | Color multiplied with the base color. A is the density |
| Face Gloom Darkest / Fade-Out Height | Height from the head center (cm). The gloom blends smoothly between the two |

Select the character and run **Tools > GalaxyToon > 頬の位置を探す** (Find Cheek Positions) to fill in the cheek positions automatically.

## Hair Tip Gradient

Blends toward another color at the hair tips (whitened or faded tips).

| Item | Description |
|---|---|
| Tip Color | Color at the tips. A = strength (0 = off) |
| Tip Direction | 0 = UV V (root at top), 1 = UV V (root at bottom), 2 = object height (Y; lower = tip) |
| Start / End | Where the gradient starts and where it is strongest (the tip). In meters for height |

## Hair Sway

Sways hair that has no bones, in the shader.

| Setting | Description |
|---|---|
| Hair Sway | Strength (0–2). 0 = no sway |

Add **GalaxyToonHairSway** to the character root and the hair tips softly lag behind as the head turns, the character walks, or stops. Roots stay still; tips move the most.

## Hair Shadow

Section **Hair Shadow (Bangs Cast Shadow on Face)**. Casts bangs shadows onto the face and eyes.

| Setting | Material | Description |
|---|---|---|
| Cast Hair Shadow | Hair | When ON, this hair's shape casts the shadow |
| Receive Hair Shadow | Face, eyes | How much shadow is received. Set to 1 |
| Hair Shadow Length | Face, eyes | How far the shadow is offset toward the light (cm) |
| Hair Shadow Gap | Face, eyes | Gap that keeps hair touching the skin from casting too much shadow (cm) |
| Hair Shadow Softness | Face, eyes | Smooths jagged shadow edges (px) |

### How to use

1. Run **Tools > GalaxyToon > 髪の影を有効にする** (Enable Hair Shadow) to add **GalaxyHairShadowFeature** to the URP Renderer you use (adding it manually with Add Renderer Feature works the same).
2. Apply the preset **Cast Hair Shadow** to hair materials.
3. Apply the preset **Receive Hair Shadow** to face and eye materials.
4. Add **GalaxyToonFace** to the character root.

- A pixel is in shadow if there is hair in front of it at a point shifted slightly toward the light on screen.
- When no character with an active `GalaxyToonFace` exists, the required processing is skipped entirely (zero cost).

## Stencil

Section **Stencil (Show Eyes Through Hair, etc.)**. Shows the eyes and brows through the bangs. Set it up with the buttons inside the section.

| Button | Material | Behavior |
|---|---|---|
| Write (Eyes, Brows) | Eyes, brows | Writes stencil 1. The render queue is unchanged |
| See Through (Hair) | Hair | Does not draw where stencil is 1. Moves the render queue after the eyes (Geometry+1) |
| Off | All | Turns the stencil off |

The stencil skips drawing that part of the hair, so the eyes stay crisp. To make the bangs semi-transparent with a gradient instead, use **Tools > GalaxyToon > 前髪を透過する** (See-Through Bangs, `GalaxyToonSeeThroughBangs`).
