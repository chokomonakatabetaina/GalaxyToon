# Presets

[Documentation index](README.md) / [Inspector](inspector.md)

The buttons under **Presets** in the Inspector. Pressing one fills in values suited to that body part or material.

- Textures do not change. The main color changes only for presets whose look depends on it (Tears / Drops, Gem, PET Bottle, Water, Gold, Copper, Snow, Ice).
- Render Mode changes only for presets that require Transparent or Cutout (Tears / Drops, Gem, Lace, Ice, ...).
- Feel free to adjust the values afterwards.

---

## Character

Basic settings per body part. Start character materials here.

| Preset | Contents |
|---|---|
| Skin | Soft single shadow (reddish), weak rim, thin outline |
| Face | Same colors as skin, removes small shadows on the face (Flatten Face Shading 0.8). Add `GalaxyToonFace` to the character to follow the head direction |
| Hair | Crisp two-step shadow, an angel ring along the strands, thin rim, outline. If the ring runs vertically, switch the anisotropic highlight direction |
| Clothes | Cloth-like two-step shadow, thin rim, outline. No gloss |
| Metal | Strong highlight and rim, dark shadow. Put a metal sphere texture in MatCap to look even more metallic |
| Face Parts | Eyes, teeth, tongue, eyelashes, etc. Almost no shadow and no outline |

## Character Surfaces

| Preset | Material and controls |
|---|---|
| Soft Face Shadow | Warm cheek shadows. Adjust Lit-Side Form Shading for the cheek gradient and set both cheek UV positions for blush. |
| Silver Hair Sheen | Broad and narrow highlights on a silver base. Match the anisotropic direction to the hair UVs and adjust Hair Highlight Gradation for a softer band. |
| Amber Iris | Set the iris UV rectangles for the upper lid shadow and golden reflection. Apply over Soft Face Shadow when the eyes share the face material. |
| Dark Armor | Start with a charcoal base. Adjust the light-facing edge under Rim Light and the reflected surroundings under Metallic / Smoothness / Reflection. |
| Realistic Skin | Smooth shadow without steps, red bleed at the shadow border, skin translucency. Thin outline close to the base color |
| Realistic Hair | Smooth shadow, thin gloss that breaks along the strands, bright tips. Outline close to the base color |

The face receives URP main-light shadows. For independent control over fringe shadow length and softness, enable the hair shadow Renderer Feature described in [Face and hair](shader-face-hair.md).

## Character Finish

Adds a feature without changing other values.

| Preset | Material | Contents |
|---|---|---|
| Cast Hair Shadow | Hair | This hair casts bangs shadows on the face and eyes |
| Receive Hair Shadow | Face, eyes | Hair shadows fall according to the light direction (length 1.2 cm) |
| Eyes Crisp | Face, eyes | Adds depth and a large and a small highlight to the iris |
| Eyes Teary | Face, eyes | Teary eyes. Highlights tremble and water shimmer ripples below the iris |
| Eyes Sparkle | Face, eyes | Cross-shaped stars twinkle in the eyes |
| Embarrassed | Face | Cheeks turn slightly red with diagonal blush lines |
| Glitter | Costumes, props | Tiny mirror flakes twinkle with the light and view direction. Limit where it appears with the Glitter Mask |
| Fade When Close | Hair, body | Dithers out when the camera is closer than 30 cm and disappears at 10 cm, so you don't see inside when a close camera clips into the model |
| Skin SSS (Warm Bleed & Translucency) | Skin | A warm band bleeds along the shadow border, and ears, nose tips, and fingertips glow red in back light |
| Stockings (Sheer) | Legs, sheer cloth | Skin shows through in front; the fiber color gets denser toward the edges |
| Clear Coat (Dual Gloss) | Enamel, armor, leather | Keeps the base and adds a sharp second reflection on top |
| Velvet (Soft Fuzz) | Brushed fabric | The fabric softly whitens toward the edges |
| Hair Dual Angel Ring | Hair | A broad ring and a thin ring wave along the strands |
| Anime Shading | All | Japanese anime style. Shadow colors are derived from the base color, borders are crisp, and outlines keep a constant screen width. For skin, a positive Shadow Hue Shift gives reddish shadows |
| Hair Head Band (Wave) | Hair | An angel ring that follows the head direction, cut into rounded strands. Stays continuous across separate hair strands (needs `GalaxyToonFace`) |
| Hair Head Band (Peak) | Hair | A crisp angel ring with sharply pointed lower tips (needs `GalaxyToonFace`) |
| Eyes Cornea | Face, eyes | Adds a clear bulge. The iris looks sunken, and the surroundings and the light are reflected |
| Face Gloom | Face | The face darkens from the forehead down, for a pale or depressed expression (needs `GalaxyToonFace`) |
| Full Cel | All | Draws only the painted colors and the outline, without shadow or highlight. Set Illustration Mode back to Standard to undo |
| Anime One-Step Shadow | All | Adds a single crisp shadow step to the painted colors. The shadow color is derived from the base color. Set Illustration Mode back to Standard to undo |
| Manga Halftone | All | Fills shadows with halftone dots that grow in deeper shadow. The dot color is Shadow 1 Color |
| Manga Hatching | All | Fills shadows with hatching, and cross-hatching in deep shadow. The line color is Shadow 1 Color |
| Hand-Drawn Line | All | The outline wobbles slightly like a hand-drawn line and takes a deeper version of the base color |
| Glowing Outline | All | The outline glows regardless of lighting, with streaks flowing upward. The color is Outline Glow Color |
| Contact / Self Shadow | All | Adds thin shadows where fingers and collars touch, and shadows under the chin and from the arms onto the body (turn on Depth Texture in URP) |
| Dark Lining | Skirts, capes, hair | Draws both sides and shades the inside. The lining color is Back Face Color |

- Hair shadows require `GalaxyHairShadowFeature` in URP (add it with **Tools > GalaxyToon > 髪の影を有効にする** (Enable Hair Shadow)).
- The iris area and cheek positions can be set automatically with **Tools > GalaxyToon > 瞳の範囲を探す** (Find Iris Area) and **頬の位置を探す** (Find Cheek Positions).

## Skin / Cloth Surface

Overwrites only the surface look and keeps the current shadow, highlight, and other values.

| Preset | Contents |
|---|---|
| Skin Sweat | Sweat droplets on skin (sweat 0.7) |
| Skin Wet | The whole skin gets wet, darker and shiny (wet 1) |
| Skin Liquid (White) | White liquid flows down in streaks (liquid 0.6). Change the color with Liquid Color |
| Skin Rain | Skin in the rain. Water does not soak in; drops bead up and run off |
| Tears / Drops | Clear water for tears, water drops, and raindrops. Transparent, double-sided, sharp highlight and rim light, receives no shadows. For `GalaxyTears` and string materials |
| Gem (Refraction) | Gems, crystals, thick glass. Transparent; the background is distorted with rainbow dispersion and small facets sparkle |
| Clothes Soft | Soft fabric (cotton, knit). Blurry shadow, no gloss |
| Clothes Latex | Latex and enamel. Crisp shadow, small sharp highlight, strong edge shine and reflection |
| Clothes Leather | Leather (jackets, boots, belts). Slightly wide highlight, weak reflection, solid shadow |
| Clothes Satin | Satin and silk. A smooth sheen stretched along the weave. Set its direction with Anisotropic Direction |
| Clothes Denim | Denim and thick twill. A diagonal weave appears up close. No gloss |
| Clothes Knit | Knitted sweaters and scarves. Stitches appear up close. Blurry shadow, softly whitened edges |
| Iridescence (Aurora) | A rainbow film whose color changes with the view angle (aurora fabric, hologram, soap bubble) |
| Starry Cloth | Stars and nebulae appear inside the fabric. Limit where they appear with the Starry Mask. Suits dark fabric |
| Clothes Wet | Clothes wet from rain or water. The color sinks deep and the fabric loses volume and clings to the body (shrink 0.4 cm) |
| Hair Wet | Rain-soaked hair. Hair clumps into strands (wet hair), loses volume (0.4 cm), and gradually darkens |
| Leather Wet | Rain-soaked leather. Absorbs a little water and deepens in color, and gets surface gloss sooner than cloth. Does not shrink |

The amounts can be changed during gameplay with `wet` / `sweat` / `liquid` / `rain` on `GalaxyToonEffects`.

## Add (on top of current)

Adds only the effect and keeps other values. Can be stacked (Sweat + Wet, etc.).

| Preset | Contents |
|---|---|
| Sweat | Adds sweat droplets (sweat 0.7, not flowing) |
| Flowing Sweat | Sweat droplets slowly flow down (sweat 0.7, flow speed 0.3) |
| Liquid | Adds white liquid streaks (liquid 0.6) |
| Flowing Liquid | Liquid streaks drip downward (liquid 0.6, drip speed 0.5) |
| Sticky | Adds thick, sticky, translucent liquid (viscosity 0.9, slow drip). Use `GalaxyStickyStrings` to pull strings |
| Wet | Makes everything wet (wet 1) |
| Foam | Adds white foam. It slowly slides down, bubbles merge, and they pop and shrink (foam 0.7) |
| Rain | Ripples spread on upward faces, drops run down vertical faces, and everything gets wet |
| Rain Soak | Concrete, stone, and fabric absorb water and darken in patches. Little gloss |
| Dirt / Soot | Soot stains stick to the body and remove gloss (dirt 0.5) |
| Mud | Brown mud splashes (dirt 0.45) |
| Rust | Red rust on iron. It spreads in patches; rusted areas become rough and stop reflecting (rust 0.5) |
| Scratches | Thin scratches. The lighter base color shows as lines with a slight dent (scratch 0.5) |
| Teleport (Vanish) | A glowing line rises from the feet and erases what it passes. Animate Dissolve Amount 0 → 1 |
| Teleport (Appear) | Appears with a glowing line. Animate Dissolve Amount 1 → 0 |

Add `GalaxyTeleport` to play the teleport automatically (outfit swaps are supported too).

## Environment

For buildings and props. Receives the scene's main light, ambient light, additional lights, and shadows from other objects. No outline. The **Wood Grain, Raw Wood, PET Bottle, Lace, and Water** buttons are in the **Skin / Cloth Surface** row of the Inspector.

| Preset | Contents |
|---|---|
| Wood Grain | Varnished or waxed wood (floors, furniture, instruments). Streaky gloss along the grain and weak reflection |
| Raw Wood | Unfinished wood (lumber, boards, crates). No gloss or reflection, soft shadow |
| Metal | Bare metal (pipes, handrails, machines). Metallic 1, smoothness 0.7 |
| Painted Metal | Painted metal (doors, lockers, walls). Metallic 0, smoothness 0.5 |
| Concrete | Concrete, stone, floors. No gloss, soft shadow. Turn on Triplanar if there are no UVs |
| Plastic | Small plastic props. Metallic 0, smoothness 0.65, white highlight |
| PET Bottle | Thin clear plastic. Transparent and double-sided, sharp highlight and white glowing edges. The content color comes from Main Color (A) |
| Clear Plastic | Colored plastic such as light covers. Transparent with strong reflection and rim light. Show it lit with Emission Color |
| Glass | Windows and lenses. Transparent with strong reflection at smoothness 0.95 |
| Diamond | Gems and crystals. Mirror-like reflection, sharp highlight, strong rim light |
| Water | Water surfaces and puddles. Transparent with distortion behind and mirror-like reflection. Rain ripples slowly spread on upward faces (set Rain to 0 to stop them) |
| Lace | Lace and mesh. Holes are cut out with the texture alpha (Cutout), double-sided, no gloss |
| Paper | Paper and cardboard. No gloss or reflection, soft and light shadow |
| Light Panel | Lights, monitors, signs. Lighter shadow and an emission color. Lights up the surroundings when lightmaps are baked |
| Magma | Lava and molten metal. Red-orange emission slowly pulses. The emission shape comes from the bright parts of the texture |
| Building Wall | Matte paint for exterior and interior walls. Smoothness 0.2, soft shadow |
| Polished Metal | Polished stainless steel, chrome, plating. Metallic 1, smoothness 0.92, smooth reflection without steps |
| Car Paint | Car body. A clear varnish layer (clear coat 1) over the color layer; the sky and surroundings reflect smoothly |
| Ship Hull | Painted steel plates of ships and boats. Low gloss, with rust and grime (rust 0.42, dirt 0.35) |
| Aircraft Skin | Airplane fuselage. Dull aluminum gloss with light grime and fine scratches (dirt 0.15, scratch 0.15) |
| Rusted Metal | Abandoned iron. Red rust spreads over bare metal (rust 0.65) |
| Dirty Metal | Well-used machines and tools. Soot and fine scratches on bare metal (dirt 0.5, scratch 0.3) |
| Rubber / Tire | Tires, rubber hoses, shoe soles. A dull, wide, blurry gloss |
| Ceramic | Tableware, vases, tiles. Soft shadow under the sharp gloss of a clear glaze |
| Gold | Gold and brass. Also sets the main color to gold |
| Copper | Copper and bronze. Also sets the main color to copper |
| Snow | Piled snow. Soft bluish shadow with finely sparkling grains. Also sets the main color to white |
| Ice | Ice and icicles. Transparent with distortion behind and white glowing edges. Set the color and transparency with Main Color (A) (turn on Opaque Texture in URP) |

## Reset

| Button | Contents |
|---|---|
| Reset All but Basic | Keeps the Basic section (main texture, Main Color, normal maps), Render Mode, and Render Face, and resets everything else to defaults (other textures such as ramps, MatCaps, and masks are removed) |
