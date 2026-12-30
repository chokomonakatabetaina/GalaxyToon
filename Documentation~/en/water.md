# Water (Galaxy Water)

A water surface characters can enter. Add **GalaxyToon > Galaxy Water** to an empty GameObject; its height becomes the surface.
Turn on **Depth Texture** and **Opaque Texture** in the URP asset.

## What it does

- **Surface**: refraction, depth-based water color, caustics, reflection, sun glints, foam where objects touch, rain rings.
- **Character motion**: when a Humanoid character moves, ripples, wakes, foam and splashes appear where the body crosses the surface. No setup needed.
- **Wetness**: only the body parts that were submerged (16 parts: thighs, shins, hands, and so on) get wet. Out of the water they dry in this order: drops, gloss, darkened cloth. Works with `GalaxyShader/Toon` materials.
- **Underwater**: when the camera goes under, water color, light shafts and caustics on the bottom are applied. Water runs down the lens just after surfacing.

## Main settings

| Item | Description |
|---|---|
| Size / Ripple Area / Ripple Center | Ripples and foam appear only inside the ripple area. A larger area is coarser |
| Water Color / Murk / Absorption | Higher murk hides the bottom |
| Wave Height, Scale, Speed | Wind waves |
| Flow | Direction and speed the character moves; for in-place walk animations, the water moves backwards |
| Rain | Rain rings, and wets the whole character |
| Wet Strength / Wet Margin | How strongly, and how far above the surface, the body gets wet |
| Base Wet | Wets the whole body without entering the water |
| Dry Seconds | Time until fully dry. 0 = never dries |

To change the surface color or reflection, create a `GalaxyShader/Water` material and assign it to Surface Material.
Set **水たまり** (Puddle) on that material to 1 to use it as a wet layer over a wooden or stone floor. (The `GalaxyShader/Water` material shows its properties in Japanese.)

## Script

```csharp
var water = GalaxyToon.GalaxyWater.Active;
water.Disturb(position, 0.1f, -0.03f, 0.3f);              // Ripple from an object (radius m, height m, foam)
water.foamSources.Add(new Vector4(x, z, 0.5f, 1f));       // Constant foam, such as under a waterfall
water.Dry();                                              // Dry at once
```

For floating objects, rain and steam, use `GalaxyShader/WaterParticle` and `GalaxyWaterHeight(xz)` in `GalaxyWaterCommon.hlsl`.

## Limits

- One water surface per scene.
- Up to 4 characters can be wet at the same time.
- Reflections show only what is on screen; elsewhere the sky color is used.
- Transparent things below the water line (materials in Transparent render mode, particles) are not visible from above the water. The bubble particles show only while the camera is underwater.
