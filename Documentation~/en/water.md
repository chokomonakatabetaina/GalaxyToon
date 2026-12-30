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
| Drip Size | Size of the drops falling from a wet body (multiplier) |

To change the surface color or reflection, create a `GalaxyShader/Water` material and assign it to Surface Material.
Set **水たまり** (Puddle) on that material to 1 to use it as a wet layer over a wooden or stone floor. (The `GalaxyShader/Water` material shows its properties in Japanese.)

## Sample scene

Open `Samples/GalaxyToon_WaterSample.unity`, press Play, and click the screen once.

| Input | Action |
|---|---|
| WASD | Move the monkey. It floats and swims in the water, and dries after walking ashore |
| Space | Jump |
| Click | Splash water at that point. When it hits the straw scarecrow, the straw gets darker, drops fall, and it dries in about 25 seconds |
| Mouse wheel | Zoom. Closest is underwater; farthest shows the whole pool from above |

The monkey is not a Humanoid, so `Runtime/GalaxyToonSampleSwimmer.cs` makes its ripples, splashes, and wetness from a script. Use it as an example for animals, boats, balls, and so on.
The scarecrow is a Humanoid, so **Galaxy Water** handles its wetness, drops, and drying. The monkey only calls `water.Throw`.

## Waterfall

`GalaxyShader/Waterfall` is a sheet of water that runs over rock and falls. It turns white and splits into strands as it falls.
In the sample scene, `FallMesh` in `Editor/GalaxyToonSampleSceneCreator.Water.cs` builds a mesh that follows the rocks, and `Runtime/GalaxyToonSampleWaterfall.cs` makes the foam and splashes on the water.

## Script

```csharp
var water = GalaxyToon.GalaxyWater.Active;
water.Disturb(position, 0.1f, -0.03f, 0.3f);              // Ripple from an object (radius m, height m, foam)
water.foamSources.Add(new Vector4(x, z, 0.5f, 1f));       // Constant foam, such as under a waterfall
water.Dry();                                              // Dry at once
water.Throw(from, to, 1f);                                // Splash water (1 = one bucket); the parts it hits get wet
water.HitBody += (animator, position, velocity) => { };   // Thrown water hit a character
```

For floating objects, rain and steam, use `GalaxyShader/WaterParticle` and `GalaxyWaterHeight(xz)` in `GalaxyWaterCommon.hlsl`.

## Limits

- One water surface per scene.
- Up to 4 characters can be wet at the same time.
- Wetness does not show on materials whose Illustration Mode is FullCel or Anime.
- Reflections show only what is on screen; elsewhere the sky color is used.
- Transparent things below the water line (materials in Transparent render mode, particles) are not visible from above the water. The bubble particles show only while the camera is underwater.
