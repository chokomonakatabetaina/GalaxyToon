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
- [Water (Galaxy Water)](water.md) — A surface characters can enter: ripples, foam, underwater view, bodies that get wet and dry

## Editor Tools

- [Editor Tools](editor-tools.md) — every tool in the `Tools > GalaxyToon` menu (migrating from other shaders, finding eyes and cheeks, SDF shadow maps, and more)

## Changes in 1.0.5

**New**

- **Water sample scene**: move a monkey in a snowy hot spring, jump, and splash water on a scarecrow. The camera moves from underwater to high above → [Water](water.md#sample-scene)
- **Throwing water**: `GalaxyWater.Throw` throws water. The parts it hits get wet, the water runs down, drops fall, and the body dries over time. `HitBody` is raised on a hit → [Water](water.md#script)
- **Drip Size on Galaxy Water**: size of the drops falling from a wet body → [Water](water.md)
- **Waterfall shader** `GalaxyShader/Waterfall` → [Water](water.md#waterfall)
- **Finish presets**: Hair Head Band (Wave), Hair Head Band (Peak), Eyes Cornea, Face Gloom, Full Cel, Anime One-Step Shadow, Manga Halftone, Manga Hatching, Hand-Drawn Line, Glowing Outline, Contact / Self Shadow, Dark Lining → [Presets](presets.md)
- **Cloth and environment presets**: Clothes Satin, Clothes Denim, Clothes Knit, Iridescence (Aurora), Starry Cloth, Rubber / Tire, Ceramic, Gold, Copper, Snow, Ice → [Presets](presets.md)

**Menu and Inspector cleanup**

- Removed two shader-development checks and Feature Usage Report from the menu. Clean Up All Materials prints the same report to the Console when it finishes
- Removed the three VRM-to-Prefab items from the menu. A VRM that carries GalaxyToon settings still becomes a prefab automatically on import → [Editor Tools](editor-tools.md)
- Removed Fingerprint Strength from the Inspector. Materials that already use it look the same

**Fixed**

- Using the lighting menu during play no longer raises an error from marking the scene as changed

## Changes in 1.0.4

**New properties**

- **Head Band mode of the angel ring**: drawn from the head position and direction, so it stays continuous across separate hair strands → [Highlight, Rim, Emission](shader-highlight.md)
- **Galaxy Water**: a water surface characters can enter; submerged parts get wet and dry afterwards → [Water](water.md)
- **Cornea**: a clear bulge makes the iris look sunken and reflects the surroundings and the light → [Face, Eyes, Hair](shader-face-hair.md)
- **Close-up detail**: skin texture, cloth yarns, hair strands, and iris fibers appear only when the camera gets close → [Highlight, Rim, Emission](shader-highlight.md#close-up-detail)
- **Back Face Color / Shade the Back Faces**: give the lining of a cape or skirt its own color, or push it to the shadow side → [Basic, Lighting, Shadow](shader-basic.md)
- **Bumps in the Shadow Border**: keep the shadow shape smooth while normal maps still affect highlights → [Basic, Lighting, Shadow](shader-basic.md)
- **Edge Light Mask**, and **Screen / Replace** for the second MatCap → [Highlight, Rim, Emission](shader-highlight.md)
- **Dirt, rust, and soak patterns on UV**: the pattern stays on the body of a skinned character → [Wet, Sweat, Liquid, Dirt](shader-surface-fx.md)
- **Highlights from additional lights**, and support for URP **Rendering Layers / Light Cookies** (fur too) → [Basic, Lighting, Shadow](shader-basic.md)
- **Fur**: receives the character shadow, Volume, back light, additional lights, and cast shadows like the body does → [Fur](shader-fur.md)
- **Rust**: procedural rust that spreads in patches, without textures. Areas covered by rust or dirt lose metallic reflection and gloss → [Wet, Sweat, Liquid, Dirt](shader-surface-fx.md)
- **Metal and vehicle presets**: Polished Metal, Car Paint, Ship Hull, Aircraft Skin, Rusted Metal, Dirty Metal, Rust → [Presets](presets.md)
- **Character surface presets**: including Dark Armor, Realistic Skin, and Realistic Hair → [Presets](presets.md)
- **Illustration Mode** (FullCel, Anime) → [Basic, Lighting, Shadow](shader-basic.md#anime-shading)
- **Detail Normal Emboss / Use Max Brightness / Lit-Side Form Shading** → [Basic, Lighting, Shadow](shader-basic.md)
- **Orbiting Sparkle** → [Face, Eyes, Hair](shader-face-hair.md)
- **Hair Map Strand Color / the Vertex Ring mode of the angel ring / Hair Highlight Gradation** → [Highlight, Rim, Emission](shader-highlight.md)
- **Shadow Ambient Lift** → [Toon Plus](shader-toon-plus.md)
- **Galaxy Toon Anime Lines / Galaxy Toon Scene Look** → [Screen Effects, Audio, Volume](rendering.md)
- **Export and Build Lighting JSON / Create a GalaxyToon Prefab from a VRM** → [Editor Tools](editor-tools.md)
- **Galaxy Toon Effects**: can drive blush lines and face gloom

**Rendering fixes** (existing materials may look different)

- Materials that receive additional lights and use a highlight or gloss (including the environment and metal presets) now also show highlights from point and spot lights
- Scenes that use Rendering Layers / Light Cookies: lights excluded by layer no longer reach the character, and cookie patterns now appear on it
- "Additional Light Max Brightness" no longer shifts bright colored lights toward yellow or white
- Stepped reflections and baked light no longer show green or purple bands that are not in the source
- Manga hatching, halftone, and shadow patterns: no more stair-stepping or moiré, and deeper shadows get denser ink
- Outlines now follow the body's light color, color adjustment, Volume, and glowing dissolve edge
- Face: rim and back light no longer cover the whole face in profile, and the nose line no longer appears just from looking down
- "MatCap View Fix" no longer flips the MatCap upside down
- Rain drops, sweat, scratches, rust, glitter, fur, and starry sky no longer shimmer at a distance. Rain running down walls no longer breaks up far from the world origin
- Starry sky: stars now drift as the camera turns, deeper layers more (the star layout also changes; at Starry Parallax 0 they do not drift)
- Shade Color Map: color adjustment (hue, saturation, brightness, gamma) now also applies to the shadow color
- Eye caustic: follows the character light when one is placed, and no longer jumps sides when the light is near the camera
- Fur: light above "Max Brightness" keeps its color instead of turning white (same as the body)
- "Per meter" patterns (dirt, rust, shadow pattern, and so on) keep the stated density on scaled objects
- Refraction no longer picks up the color of objects in front of the glass
- Foam: removed the single stray bubble that stayed where there is no foam
- Fixed depth-based effects and screen effects with orthographic cameras and single-pass VR
- Fixed the body, outline, shadow, and other passes failing to compile in Android and Quest builds
- Fixed the screen effects (**Galaxy Screen Line / Glow / Paint**) not showing in built apps
- Depth Rim, Crevice AO, and Contact Shadow now work on a plain URP Renderer with just **Depth Texture** on (they used to need a feature such as Hair Shadow added to the Renderer)
- In the editor, characters no longer show in cyan while the shader compiles. Only the first time after importing or updating, the editor waits until compilation finishes (about 40 seconds per variant)
- See-Through Bangs: the bangs copy now uses the same layer as the hair (the bangs no longer go missing with a character-only camera)
- light color turning white at the brightness cap, the SDF face shadow vanishing under light from above, jagged character shadows on the cheek, grainy contact shadow borders, outline width with orthographic cameras, a line at the edge of see-through bangs
- **Character shadow**: defaults changed to resolution 4096 and softness 4

**Behavior fixes**

- See-Through Bangs: removing the component no longer loses the hair material; the original is put back
- See-Through Bangs: swapping the hair material on the same mesh now updates the see-through bangs
- See-Through Bangs: rebuilding the hair no longer piles up unused materials
- **Galaxy Teleport**: an outfit swap with an empty Outgoing list no longer makes the new outfit vanish too
- **Galaxy Teleport**: stopping or replaying midway no longer leaves sparks emitting
- **Galaxy Teleport**: stopping midway no longer leaves parts with non-GalaxyToon materials hidden
- **Galaxy Toon Light**: when its Target character is destroyed, the light no longer falls on every character. A disabled light stays off when you edit it in the Inspector
- **Galaxy Toon Scene Look**: enabling a new one before removing the old one now keeps the new values
- **Outfit changes**: clothes, hair and faces added or swapped later now get wetness, sweat and blush (**Galaxy Toon Effects**), hair sway and the face direction within one second
- **Galaxy Toon Effects**: switching `overrideMaterials` during play now takes effect at once
- **Galaxy Toon Hair Sway**: turning it off puts the hair back in place
- See-Through Bangs with hair sway: the bangs and their roots no longer drift apart by one frame
- **Galaxy Toon Fur**: a per-character light (Target) now lights the fur too, and teleporting no longer stretches the fur
- **Galaxy Tears**: swapping the face no longer throws errors, and characters without eye bones no longer log a warning every frame
- **Galaxy Sticky Strings**: changing `spread` and `breakLength` during play now takes effect
- Rain splashes: FBX models with a scale such as 100 no longer emit far too many splashes
- Rain splashes: swapping or removing a mesh during play no longer throws errors every frame
- See-Through Bangs: duplicating a character during play no longer draws the bangs twice. A warning is logged when the hair mesh has Read/Write off, because the bangs cannot fade in a built app
- **Galaxy Toon Face**: the head position and direction no longer stay behind after the component is turned off
- **Galaxy Toon Hair Sway**: works on characters whose model is loaded later
- **Galaxy Tears**: tears no longer stop part-way on dense face meshes
- **Galaxy Screen Line / Glow / Paint**: now show with stacked cameras (Overlay) while post-processing is off, and when Intermediate Texture on the Renderer is set to Auto
- Emission: baked lightmaps now receive light from emission (for existing materials, change any one setting in the Inspector to apply this)
- Dissolve: a direction of (0, 0, 0) no longer hides the whole object

**Editor tool fixes**

- **Migration, Ramp Editor, SDF Shadow Map, Thickness Map, Normal Map**: choosing another character with the window still open no longer overwrites the files of the previous character
- **Migration**: the original materials are no longer overwritten when their own folder is chosen as the destination. URP Lit materials with a Metallic Map no longer lose their metallic look
- **Normal Map**: asks before overwriting a file with the same name
- **Adding Hair Shadow / Volume to the Renderer**: two Renderers with the same name both get the feature
- Inspector: the texture **Off** button now works for every texture (it did nothing for 12 of them, such as the shade texture and the hair map)

**Performance**

- Materials that do not receive cast shadows skip the cast shadow map, and surfaces facing away from the light skip the character shadow map
- Skips unused textures (packed mask, ramp ID map, hidden layers), reflections at strength 0, dissolve at amount 0, and foam where there are no bubbles
- **Galaxy Paint**: no longer reads the same pixels twice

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
