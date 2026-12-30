# Editor Tools

[Documentation index](README.md)

The tools in the **Tools > GalaxyToon** menu. The menus and windows run only in the Editor and are not included in builds (the logic of some tools can also be called from a built app: see [Using the Tools from a Built App](#using-the-tools-from-a-built-app)). Menu items and tool windows are shown in Japanese, so the Japanese label is given with each English name.

| Tool | Menu item | Purpose | File |
|---|---|---|---|
| [Migrate to GalaxyToon](#migrate-to-galaxytoon) | GalaxyToon に移行 | Converts MToon, lilToon, UTS, Lit, and other materials | `GalaxyToonMigrator.cs` |
| [Find Iris Area](#find-iris-area) | 瞳の範囲を探す | Sets the iris UV areas on the face material | `GalaxyToonEyeFinderMenu.cs` |
| [Find Cheek Positions](#find-cheek-positions) | 頬の位置を探す | Sets the cheek UV positions on the face material | `GalaxyToonEyeFinderMenu.cs` |
| [Create Normal Map](#create-normal-map) | ノーマルマップを作る | Creates a normal map from a texture | `GalaxyToonNormalBaker.cs` |
| [Bake Smooth Outline Normals](#bake-smooth-outline-normals) | 輪郭線用のなめらか法線を焼く | Keeps outlines from breaking at corners | `GalaxyToonOutlineNormalBaker.cs` |
| [Create SDF Shadow Map](#create-sdf-shadow-map) | SDF 影マップを作る | Creates SDF shadow maps for the face, hair, or body | `GalaxyToonSdfBaker.cs` |
| [Create Ramp Templates](#create-ramp-templates) | ランプのひな形を作る | Creates shadow / highlight ramp images | `GalaxyToonRampTemplate.cs` |
| [Ramp Editor](#ramp-editor) | ランプを編集・作成する | Builds shadow / highlight ramps from gradients | `GalaxyToonRampTemplate.cs` |
| [Create Thickness Map](#create-thickness-map) | 厚みマップを作る | Builds the SSS thickness mask from the mesh | `GalaxyToonThicknessBaker.cs` |
| [See-Through Bangs](#see-through-bangs) | 前髪を透過する | Adds the see-through bangs component to a character | `GalaxyToonSeeThroughBangsMenu.cs` |
| [Enable Hair Shadow](#enable-hair-shadow) | 髪の影を有効にする | Adds the hair shadow feature to the URP Renderers in use | `GalaxyToonTools.cs` |
| [Enable Volume](#enable-volume) | Volume を有効にする | Adds the Volume feature to the URP Renderers in use | `GalaxyToonTools.cs` |
| [Clean Up All Materials](#clean-up-all-materials) | 全マテリアルの機能を整理 | Removes keywords of unused features | `GalaxyToonTools.cs` |
| [Fix Materials from Older Versions](#fix-materials-from-older-versions) | 前の版のマテリアルを直す | Moves values saved under old property names to the current names | `GalaxyToonTools.cs` |
| [Feature Usage Report](#feature-usage-report) | 使っている機能の一覧 | Prints feature combinations to the Console | `GalaxyToonTools.cs` |
| [Create Sample Scene](#create-sample-scene) | サンプルシーンを作る | Rebuilds the sample scene with one sphere per feature | `GalaxyToonSampleSceneCreator.cs` |
| [Export and Build Lighting JSON](#export-and-build-lighting-json) | ライトを JSON に書き出す・組み立てる | Saves the lighting setup of a scene as JSON and rebuilds it in another scene | `GalaxyToonLightingMenu.cs` |
| [Create a GalaxyToon Prefab from a VRM](#create-a-galaxytoon-prefab-from-a-vrm) | VRM から GalaxyToon の Prefab を作る | Creates materials and a prefab from a VRM that carries GalaxyToon settings | `GalaxyToonVrmImporter.cs` |
| [Shader OFF](#shader-off) | シェーダー OFF | Compares with URP Lit (Ctrl+Shift+T) | `GalaxyToonTools.cs` |
| [Measure Performance](#measure-performance) | 負荷を測る | Measures frame time per feature | `GalaxyToonPerfSweep.cs` |
| [Full Parameter and Light Test](#full-parameter-and-light-test) | 全パラメータ・ライト反映フルテスト実行 | Checks that every feature affects the image | `GalaxyToonParameterTest.cs` |
| [Property Sweep](#property-sweep) | 全項目の総当たりテスト | Finds Inspector properties that have no effect | `GalaxyToonPropertySweep.cs` |
| Create Sample Scene | サンプルシーンを作る | Rebuilds the sample scene (see the [README](../../README.en.md#sample-scene)) | `GalaxyToonSampleSceneCreator.cs` |

For the Inspector (`GalaxyToonGUI.cs` / `GalaxyToonText.cs`), see [Inspector](inspector.md).

---

## Migrate to GalaxyToon

![Migrate to GalaxyToon window](../Images/Tool_Migrate_en.png)

Converts materials from other shaders to `GalaxyShader/Toon` in one go. For a VRM character, select it and run the tool to also set up the face, eyes, outline, and hair shadow.

**How to use**

1. Select a character in the Hierarchy (or materials in the Project window).
2. Open **Tools > GalaxyToon > GalaxyToon に移行 (MToon・lilToon・Lit など)**. The window follows the Inspector language (Japanese / English).
3. Check the materials and body parts in the list. The body part is guessed from the material name; change it if it is wrong.
4. Press **Migrate**. The results are printed to the Console.

**Supported shaders**

| Source shader | What is copied |
|---|---|
| MToon (VRM 0.x / VRM 1.0) | Color, texture, shade color, shading border and blur, normal map, emission, matcap, rim, outline (width, color, mask), render mode, double-sided |
| lilToon | Color, texture, shadows 1–3 (color, border, blur, mask), rim, matcap, emission, outline, render mode, cull |
| UTS (Unity-Chan Toon Shader) | Color, texture, 1st / 2nd shade (color, step, feather), normal map, rim, matcap, emission, outline, render mode |
| URP Lit / Simple Lit / Unlit, Standard | Color, texture, normal map, AO, metallic, smoothness, emission, render mode, cull |
| Others | Color, texture, normal map, and emission only |

**How it works**

- A body-part preset (skin, face, hair, clothes, metal, face parts) is applied first, then the original values are copied on top, so the original shade colors and outlines win.
- MToon and UTS store the shadow color itself, so it is divided by the base color to get GalaxyToon's "color multiplied onto the base".
- Tiny placeholder textures (such as an 8×8 matcap or a flat normal map) and normal maps with a strength of 0 are not copied, so unused features add no cost.
- Part guessing also understands names common in VRM characters (`Face_00_SKIN`, `HairBack_00_HAIR`, `EyeWhite_00_EYE`, `Tops_01_CLOTH`, etc.).

**Settings**

| Setting | Description |
|---|---|
| Overwrite Original Materials | OFF (recommended): creates copies and assigns them to the renderers; the originals are kept<br>ON: changes the shader of the originals. Read-only materials (imported from VRM, etc.) are copied instead |
| Output Folder | Where copies are saved. Existing materials with the same name are updated in place (GUIDs are kept, so references don't break) |
| Add Galaxy Toon Face | Adds `GalaxyToonFace` to the character root |
| Find Eyes and Cheeks | Same as [Find Iris Area](#find-iris-area) and [Find Cheek Positions](#find-cheek-positions) |
| Bake Smooth Outline Normals | Same as [Bake Smooth Outline Normals](#bake-smooth-outline-normals). Baked meshes go into `OutlineNormals/` inside the output folder |
| Set Up Hair Shadow | Applies "Cast Hair Shadow" to hair and "Receive Hair Shadow" to the face and irises, and runs [Enable Hair Shadow](#enable-hair-shadow) |

- Everything can be undone with Undo (Ctrl+Z).
- An MToon shade texture that differs from the main texture is copied as the Shade Color Texture (since 1.0.3). The MToon10 (VRM 1.0) shadow border is converted with the 1.0 formula.
- Anything that cannot be copied (screen-space outline width, lilToon special render modes, etc.) is noted in the Console.
- GalaxyToon materials cannot be exported in a VRM file (the VRM spec only allows MToon and a few others). Migration is for characters used inside Unity.

## Find Iris Area

Finds the irises on the face mesh automatically and sets **Iris 1 Area** and **Iris 2 Area** on the face material. **Use Eye Effects** is turned ON too.

**How to use**

1. Select the character (or the face GameObject) in the Hierarchy.
2. Run **Tools > GalaxyToon > 瞳の範囲を探す (選択中のキャラ)** (Find Iris Area, selected character).
3. The result is printed to the Console.

**How it searches**

- A "mesh island" that fits entirely inside the area of the sclera submesh is treated as an iris.
- Thin islands such as eyelashes are excluded, and the largest island seen from the front is chosen.
- It also works when the iris is a separate submesh (such as an iris-only mesh).

**Requirements**

- The face (skin) and the sclera are separate submeshes of the same SkinnedMeshRenderer.
- The sclera material name contains `Sclera`, `EyeWhite`, `白目`, or `Eye`.
- If an iris material name contains `Iris`, `Pupil`, or `瞳`, that submesh is preferred.

## Find Cheek Positions

Treats front-facing skin vertices slightly below and outside the sclera as cheeks, and sets **Cheek Positions** and **Blush Size** on the face material.

**How to use**

1. Select the character.
2. Run **Tools > GalaxyToon > 頬の位置を探す (選択中のキャラ)** (Find Cheek Positions, selected character).

**Requirements**

- The sclera (`EyeWhite` / `Sclera`) and the skin (`Skin` / `Face`) are separate submeshes of the same SkinnedMeshRenderer.

## Create Normal Map

![Normal map window](../Images/Tool_NormalMap_en.png)

Treats texture brightness as height and creates a normal map. Works with textures that have Read/Write OFF or are compressed.

**How to use**

1. Open the window with **Tools > GalaxyToon > ノーマルマップを作る (テクスチャから)** (Create Normal Map, from texture).
2. Select a renderer in the Hierarchy to fill in its main texture automatically, or assign a texture directly.
3. Adjust the settings and create.

**Settings**

| Setting | Description |
|---|---|
| Target Renderer (対象の Renderer) | Optional. Fills in the material and main texture when selected |
| Material (マテリアル) | Which material slot of the renderer to use |
| Source Texture (元のテクスチャ) | Bright areas are high, dark areas are low |
| Strength (強さ) | Depth of the bumps |
| Smoothness, px (なめらかさ) | Blurs first to remove noise |
| Fine Detail Only (細かい模様だけ) | Removes large light/dark areas such as shading and color blocks and picks up only fine bumps such as weave, hair strands, and wrinkles. Usually ON for characters |
| Large Area Size, px (大きな明暗とみなす大きさ) | Size of the light/dark areas removed by Fine Detail Only |
| Invert (反転) | Makes dark areas high |
| Max Size (最大サイズ) | Maximum size of the created texture (256–4096) |
| Save Path (保存先) | PNG save path |
| Apply to Material (マテリアルに反映) | Assigns the result to the material's **Normal Map** |
| Normal Strength (反映時の立体感の強さ) | **Normal Strength** set when applying |

## Bake Smooth Outline Normals

Averages the normals of vertices at the same position and bakes these smoothed normals into UV8 (TEXCOORD7) of the mesh. Outlines are pushed out along them, so lines no longer break or gap at corners.

**How to use**

1. Select prefabs (Project window) or objects in the scene. Multiple selection works.
2. Run **Tools > GalaxyToon > 輪郭線用のなめらか法線を焼く (選択中のプレハブ・オブジェクト)** (Bake Smooth Outline Normals, selected prefabs / objects).

**Behavior**

- Only meshes of renderers using `GalaxyShader/Toon` are baked.
- The original mesh (FBX) is not modified. A copy is saved in an `OutlineNormals/` folder (next to the prefab; `Assets/OutlineNormals/` for scene objects) and swapped into the renderer.
- The vertex order is unchanged, so blend shapes and features that use vertex indices keep working.
- Running it again re-bakes into the same files.

## Create SDF Shadow Map

![SDF shadow map window](../Images/Tool_SdfShadowMap_en.png)

Creates an SDF shadow map from the mesh shape. As the light moves from the front to the side, the angle at which each pixel enters shadow is written to R (light from the right) and G (light from the left).

**How to use**

1. Open the window with **Tools > GalaxyToon > SDF 影マップを作る** (Create SDF Shadow Map).
2. Select the face renderer in the Hierarchy.
3. Choose the kind and press **作成** (Create).

**Settings**

| Setting | Description |
|---|---|
| Target Renderer (対象の Renderer) | SkinnedMeshRenderer or MeshRenderer. Skinned meshes are baked in the bind pose |
| Material / Submesh (マテリアル(サブメッシュ)) | Bakes only the part used by this material |
| Kind (種類) | **顔 (Face)**: pulled strongly toward a head ellipsoid; removes nose and mouth shadows<br>**体 (Body)**: the smoothed body shape as is<br>**髪 (Hair)**: pulled toward a head sphere; removes small shadows per hair strand |
| Resolution (解像度) | 256–2048 |
| Character Front (キャラの正面) | The direction the face is looking. **自動 (Auto)** uses the front (+Z) of the topmost parent and also corrects FBX axis differences |
| Smoothness (なめらかさ) | How strongly normals are smoothed. Higher values give larger, simpler shadow shapes |
| Pull to Head Shape (頭の形へ寄せる) | For face and hair, how strongly the shape is pulled toward a head ellipsoid. 1 = a pure ellipsoid shadow |
| Cheek Triangle Light (頬の三角ハイライト) | For the Face kind. How strongly a triangle of light is kept high on the shadowed cheek when lit from an angle |
| Save Path (保存先) | PNG save path |
| Apply to Material (マテリアルに反映) | Assigns the result to the material's **SDF Face Shadow** and turns it ON |

> **Body** assumes a T-pose bake. On bending parts such as arms and legs the shadow becomes jagged at the joints; use it only on rigid meshes such as the torso.

## Create Ramp Templates

Creates two ramp image templates at once, for shadows and highlights. Each has four gradient rows, one per body part (from the top: skin / hair / clothes / metal).

**How to use**

1. Select the destination folder in the Project window (`Assets/` if none is selected).
2. Run **Tools > GalaxyToon > ランプのひな形を作る (影・ハイライト、部位4段)** (Create Ramp Templates).
3. Assign the images to **Shadow Ramp** and **Highlight Ramp** on the material.
4. Set **Ramp Rows** on the material to **4**.
5. Choose the row with **Ramp Row** or a **Part ID Map**.

**Created images**

| Image | Contents |
|---|---|
| `GalaxyToon_ShadowRamp_4Rows.png` | Shadow. Left = darkest, right = lit |
| `GalaxyToon_SpecularRamp_4Rows.png` | Highlight. Left = outer edge, right = center. Black = no highlight |

They are imported without mipmaps or compression so the rows don't bleed into each other. Repaint them in an image editor.

## Ramp Editor

![Ramp editor window](../Images/Tool_RampEditor_en.png)

A window that edits per-part shadow and highlight ramps as Unity gradients and saves them as PNG. You can see the colors on the material while editing; no image editor is needed.

**How to use**

1. Open **Tools > GalaxyToon > ランプを編集・作成する (リアルタイム・グラデーション)** (Ramp Editor).
2. Pick the target renderer (or material) and which ramp to edit (shadow / highlight).
3. Set the number of rows (body parts, 1–8) and edit the gradient for each row.
4. Choose where to save and press **PNG に保存してマテリアルに反映** (Save PNG and apply). The ramp and row count are set on the material.

| Setting | Description |
|---|---|
| Target Renderer / Material / Material to apply | The material that shows the edited colors |
| Ramp to edit | Shadow ramp or highlight ramp |
| Rows (number of parts) | Rows stacked vertically. Defaults: skin (with a warm band at the shadow border) / hair / clothes / metal |
| Live preview on material | Puts the temporary texture on the material while you edit |
| Save path (.png) | Where to save |

## Create Thickness Map

![Thickness map window](../Images/Tool_ThicknessMap_en.png)

Builds the "Thickness / SSS Mask" for SSS (skin translucency) from the mesh shape. Areas that are thin from the surface to the opposite side (ears, fingertips, nose tips) become white.

**How to use**

1. Open **Tools > GalaxyToon > 厚みマップを作る (SSS・肌透け用)** (Create Thickness Map).
2. Pick the target renderer and material (submesh), then create.

| Setting | Description |
|---|---|
| Target Renderer / Material (submesh) | Only the part used by this material |
| Resolution | Image size |
| Thin threshold | Areas thinner than this (cm) become white |
| Thick area minimum | Keeps some warm border bleed on thick areas such as cheeks and the torso. 0–0.1 for back-lit ears only |
| Smoothness | Blurs the thickness between vertices to hide polygon edges |
| Save path | Where to save the PNG |
| Apply to material | After creating, assigns it to "Thickness / SSS Mask" and turns SSS on |

## See-Through Bangs

Adds **GalaxyToonSeeThroughBangs** to the root of the selected character. In Play mode, the tips of the bangs become semi-transparent with a gradient, so brows and eyes show through.

**How to use**

1. Select the character (a child object is fine) in the Hierarchy.
2. Run **Tools > GalaxyToon > 前髪を透過する (選択中のキャラ)** (See-Through Bangs, selected character).
3. Adjust the transparent range on the added component.

**Requirements**

- The character has a Humanoid Animator.
- The hair material uses `GalaxyShader/Toon` and its name contains `hair`.

If the hair is swapped in Play mode (a renderer is removed, a mesh or material changes, or hair is added), the component checks every 0.5 seconds and rebuilds. Changing the strength on the component in Play mode also takes effect (since 1.0.3).

Removing the component in Play mode puts the original hair materials back (values written to the hair materials while it was attached are not copied to the originals). To pause the effect, disable the component instead.

## Enable Hair Shadow

Adds **GalaxyHairShadowFeature** to the URP Renderers used by the project (the renderers of the Graphics default pipeline asset and of each quality level's pipeline asset). Renderers that already have it are left unchanged. The result is printed to the Console.

Hair shadows also need **GalaxyToonFace** on the character root and the hair / face presets ([Face, Eyes, Hair](shader-face-hair.md#hair-shadow)).

## Enable Volume

**Tools > GalaxyToon > Volume を有効にする (使っている URP Renderer に追加)** (Enable Volume) adds **Galaxy Toon Volume Feature** to the URP Renderers in use (default and every quality level). Renderers that already have it are left alone. Run it before using the "Galaxy Toon" Volume ([Screen Effects, Audio, Volume](rendering.md#galaxy-toon-volume)), including the Volume buttons in the sample scene.

## Clean Up All Materials

Re-sets the keywords (feature ON/OFF) of every `GalaxyShader/Toon` material in the project to match its values.

- Keywords of features with no effect are removed, so less is computed.
- Run it after changing material values from a script or importing old materials.

## Fix Materials from Older Versions

**Tools > GalaxyToon > 前の版のマテリアルを直す (項目名の変更に合わせる)** (Fix Materials from Older Versions) moves values (colors, numbers, textures) saved under old property names to the current names, for every `GalaxyShader/` material in the project.

- It covers the properties renamed in 1.0.2. Run it if values seem lost on materials made with 1.0.1 or earlier.
- The number of fixed materials is logged to the Console. Nothing changes if there is nothing to fix.
- When done, the [Feature Usage Report](#feature-usage-report) is printed to the Console too.

## Feature Usage Report

Scans every `GalaxyShader/Toon` material in the project and prints the following to the Console.

- The number of feature combinations (= the number of shader combinations in the build)
- The number of materials and example materials for each combination
- How many materials use each feature

If there are too many combinations, aligning the settings of similar materials makes the build smaller.

## Create Sample Scene

**Tools > GalaxyToon > サンプルシーンを作る (機能ごとの球)** (Create Sample Scene) rebuilds the sample scene `GalaxyToon_FeatureSamples.unity` in `Samples/` and its materials.

- If the open scene has unsaved changes, you are asked whether to save first.
- One labeled sphere per feature is laid out. Use it as a reference for how each feature looks and how it is set up.

## Export and Build Lighting JSON

Saves the lighting setup of a scene as a JSON file and rebuilds the same lighting in another scene or project.

- **Tools > GalaxyToon > いまのシーンのライトを JSON に書き出す…** (Export Scene Lighting to JSON): saves the enabled directional lights, the GalaxyToon light and backlight, ambient light, shadow fade, and max brightness of the open scene.
- **Tools > GalaxyToon > ライトの JSON からライトを組み立てる…** (Build Lights from Lighting JSON): pick a JSON to create the lighting setup in the open scene. The first directional light becomes the main light.
- Selecting a JSON in the Project window and running **Assets > GalaxyToon > 選んだライトの JSON からライトを組み立てる** does the same.

Ambient light and the backlight are applied to the scene by the **Galaxy Toon Scene Look** on the created object → [Screen Effects, Audio, Volume](rendering.md#galaxy-toon-scene-look-applying-exported-lighting)

## Create a GalaxyToon Prefab from a VRM

Creates GalaxyToon materials and a prefab from a VRM that carries GalaxyToon settings. The settings are read from the VRM extras (key `galaxyToon`) or from a `name.galaxytoon.json` next to the VRM.

- **Tools > GalaxyToon > VRM の取り込みで GalaxyToon の Prefab を作る** (Create a GalaxyToon Prefab on VRM Import): while checked (ON by default), importing a VRM that has settings creates them automatically.
- **Assets > GalaxyToon > 選んだ VRM から GalaxyToon の Prefab を作る**: creates them from the VRM selected in the Project window. A VRM without settings logs a warning and creates nothing.
- **Assets > GalaxyToon > 選んだ VRM に質感の JSON を当てる…**: applies a different settings JSON to the selected VRM.

What is created:

- Materials, textures, and the prefab go into a `name_GalaxyToon` folder next to the VRM.
- The contents of this folder are rebuilt every time the VRM is reimported. Duplicate anything you want to edit by hand out of the folder first (or uncheck the menu item above to stop the automatic build).
- If the settings include the lighting and screen settings at export time, a `name_Scene` prefab is created too (global Volume, directional lights, ambient light and backlight). Place one in the scene.
- The hair shadow and character shadow features are added to the active URP Renderer if they are missing.
- References held by components (the fur material of Galaxy Toon Fur, the face of Galaxy Tears, the anchors and skin of Galaxy Sticky Strings) are not carried over by the VRM. Set them again after import.

A package that imports VRM files must be installed separately. GalaxyToon does not include one.


## Shader OFF

Draws every GalaxyToon material with the same textures and the same lighting as the standard URP Lit. Outlines are hidden too. Use it to compare against the toon look.

- The shortcut is **Ctrl+Shift+T**. Press it again to switch back.
- Material values are not changed.
- You can also toggle it with the button at the top of the Inspector.

## Measure Performance

Measures GPU and CPU frame time in the playing scene while turning features off one at a time.

**How to use**

1. Play the scene.
2. Run **Tools > GalaxyToon > 負荷を測る (再生中のシーン)** (Measure Performance, playing scene).
3. When finished, the result is printed to the Console. Everything that was turned off is restored.

**Stages measured**

| Stage | Contents |
|---|---|
| Everything on (baseline) | Nothing turned off |
| No depth of field / No bloom | Post effects turned off |
| No (Renderer Feature name) | Each URP Renderer Feature turned off in turn |
| No outlines | GalaxyToon outlines turned off |
| No light shadows | Light shadows turned off |
| No characters | Characters with `GalaxyToonFace` hidden |
| Render scale 0.5 | URP render scale halved |

Each stage warms up for 1 second and measures for 3 seconds. SetPass calls, draw calls, and triangle counts are recorded too.

> The post-effect stages are measured only when depth of field / bloom are enabled in the scene's Volume.

## Full Parameter and Light Test

**Tools > GalaxyToon > 開発用 > 全パラメータ・ライト反映フルテスト実行** (Full Parameter and Light Test) automatically checks that every GalaxyShader/Toon feature and the light direction actually change the pixels on screen. It renders off-screen and compares the pixels before and after each change. Results go to the Console; the scene is not changed.

## Property Sweep

**Tools > GalaxyToon > 開発用 > 全項目の総当たりテスト(効いていない項目を探す)** (Property Sweep) moves every Inspector property one at a time by a large amount and checks whether the rendered sphere changes. For each section it first sets up the state the feature needs (toggle on, opaque color, a placeholder texture for masks). Properties that made no difference are listed in the Console.

- The stencil and properties that need other components (such as the hair shadow Renderer Feature) are skipped.
- Use it after modifying the shader. It is not needed for everyday work.

## Using the Tools from a Built App

Since 1.0.3 the tool logic lives in Runtime classes, so scripts in a built app can call it too (the editor windows and menus call the same code).

| Class (namespace `GalaxyToon`) | What it does |
|---|---|
| `GalaxyToonMaterial.Apply(material)` | Sets keywords, render queue, and pass states to match the values. Call it after changing values from a script |
| `GalaxyToonMaterial.ApplyPreset(material, "髪")` | Applies a preset by name (returns true if found). "金属" exists in both Character and Environment; the Character one is applied. For the Environment one, call `System.Array.Find(GalaxyToonMaterial.EnvironmentPresets, p => p.Name == "金属").Apply(material)` and then `GalaxyToonMaterial.Apply(material)` |
| `GalaxyToonConvert.Detect(material)` / `Convert(...)` | Detects another shader's material and creates a `GalaxyShader/Toon` material from it |
| `GalaxyToonEyeFinder.TryFind(...)` / `TryFindCheeks(...)` | Finds the iris UV areas / cheek UV positions |
| `GalaxyToonSdf.Bake(...)` | Builds the pixels of an SDF shadow map |
| `GalaxyToonThickness.Bake(...)` | Builds the pixels of a thickness map |

- The functions that read mesh vertices (eyes, cheeks, SDF, thickness) and See-Through Bangs need meshes imported with **Read/Write** enabled.
- In a project that imported the unitypackage over 1.0.2 or earlier, `GalaxyToonEyeFinder.cs` stays in the `Editor` folder and cannot be called from a built app. Move it to `Assets/GalaxyToon/Runtime` (or delete `Assets/GalaxyToon` and import again). If you only use it inside the Editor, it works as it is.
- `GalaxyToon.Editor.GalaxyToonGUI.Apply` / `ApplyPreset` and `GalaxyToonMigrator.Detect` / `Convert` still work. Only the source-kind type moved to `GalaxyToonConvert.SourceKind`.
