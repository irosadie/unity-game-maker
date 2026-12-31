# Visual techniques: plan, tiers and proof

The user wants **detail in the game's assets**: real stone, wet floors, light through leaves, believable reflections. This file holds the 22 techniques asked for (December 2026), how each is done in Unity 6 URP, what it costs, and how to prove it. Which look a game needs still comes from final-decisions.md; how to find and prepare assets is in visual.md and 3d-models.md.

Contents: [The plan first](#the-plan-first) · [The 22 techniques](#the-22-techniques) · [Android: the nearest that works](#android-the-nearest-that-works) · [Quality tiers](#quality-tiers) · [Order of work](#order-of-work) · [Proof](#proof) · [Asset detail](#asset-detail) · [Problems and causes](#problems-and-causes) · [Code map](#code-map)

## The plan first

For a new game, or a request to raise the visual quality, make the plan **before writing code** and wait for the user's approval. One table, in the user's language, only the techniques this game needs:

| Technique | Where in this game | Engine feature | Cost | Tier | Risk |
|---|---|---|---|---|---|

- Not every game needs all 22. Leave out what does not serve the scene and say so in one line under the table. When the user asks for all of them, none is left out.
- **Scenery** (rock shapes, models from code, plants, water, light shafts, glow) has its own rows S1-S6, in the same table when the game has them: [scenery.md](scenery.md).
- **Not supported = take the nearest replacement and say so.** Check every technique against [the Android table](#android-the-nearest-that-works) while making the plan, not halfway through the work. The plan names the replacement and what it lacks compared with the real thing; never swap or skip one silently, and never report "not possible" when the table has a replacement.
- This is the one point where the workflow waits. Small revisions of a game that already exists need no new plan.

The pipeline is **URP**, because the games are for phones. HDRP does not run on Android or iOS; propose it only for a game that is PC or console only, and name what is lost (no phone version, a separate set of shaders).

## The 22 techniques

Cost: ● light, ●● noticeable on phones, ●●● heavy. "Tier" is the lowest tier that shows it.

| # | Technique | How in URP 17 (Unity 6.3) | Cost | Tier | It is right when |
|---|---|---|---|---|---|
| 1 | Photo texture | `Game/Surface`, Poly Haven 2K, 1K on phones | ● | Low | real stone, no stretching |
| 2 | Normal map | same material; OpenGL normals, imported as Normal map | ● | Low | relief changes when the light moves |
| 3 | Roughness map | ARM picture (G), plus `_WET` for puddles | ● | Low | wet parts shine, dry parts stay dull |
| 4 | Translucency | `_TRANSLUCENT` on leaves, cloth, paper | ● | Low | lights up when lit from behind |
| 5 | Alpha cutout | `_ALPHATEST_ON`, `Cull Off`, coverage kept in mipmaps | ●● (overdraw) | Low | clean edges, the shadow has the same holes |
| 6 | Camera projection | `_PROJECTED` + `MuralProjector.cs`. Moving decals: URP's Decal feature (●●) | ● | Low | straight from the main camera, even across a corner |
| 7 | HDRI | `SkyFromHdri.cs`: ambient light and reflections from one .hdr | ● | Low | shaded sides take the sky's colour |
| 8 | Sky dome | the same .hdr as skybox, so 7 and 8 always agree | ● | Low | no seam, the sun in the picture and the shadows agree |
| 9 | Shadow map, soft edge | cascades and `softShadows` per tier | ●● | Low (hard edge), Medium (soft) | the shadow follows the movement, no crawling |
| 10 | Light baking | `LightBaker.cs`: bounced light in lightmaps, the sun stays live | ● while playing, slow to make | Low | walls near coloured things take their colour |
| 11 | Ambient occlusion | baked AO + SSAO on High and up | ●● | High | corners softly darker, **no black outline** |
| 12 | Screen space reflection | **not in URP.** Own ray trace inside the wet floor's material (`_SCREEN_REFLECTION`) | ●●● | High | puddles mirror what is on screen |
| 13 | Planar reflection | **not in URP.** `PlanarReflection.cs`, one pond only: the scene is drawn a second time | ●●● | Medium | also mirrors things outside the screen |
| 14 | Skeletal animation | Animator with a blend tree idle-walk-run, 0.15-0.25 s transitions; people from Rocketbox (`examples/road/Editor/CharacterBuilder.cs`) | ●● per character | Low | feet do not slide, no jump between motions |
| 15 | Particles | ParticleSystem, amount × `detailDensity` | ● to ●● | Low | drift, not a cloud of dots |
| 16 | Sprite animation | `Flipbook.shader`, neighbouring pictures mixed | ● | Low | loops without a jump |
| 17 | Parallax | real 3D distances give it for free, never add to it; flat layers in a 2D game: `ParallaxLayers.cs` | ● | Low | near moves faster than far |
| 18 | Depth of field | `GraphicsDirector.Focus(distance)` for a moment, then `Unfocus()` | ●●● | Medium | only while picking up or looking closely, never while walking |
| 19 | Motion blur | `GraphicsDirector.Speed(0..1)`, camera only | ●● | High | thin, only while running or driving fast |
| 20 | Bloom | volume, threshold above 1 | ● | Low | only lanterns, fire and lamps glow; the screen never turns white |
| 21 | Color grade | volume: `ColorAdjustments` + `SplitToning` | ● | Low | the mood (for example warm light, bluish shadows) |
| 22 | Texture mapping | `_WORLD_UV` for buildings, clean UVs for the rest | ● | Low | the checker has the same size everywhere |

Notes:
- **12 misses what is not on screen**, by nature. The reflection probe fills the gap. The floor is drawn after the opaque objects (queue 3000), so it cannot reflect itself and gets no SSAO; its corners come from the baked AO.
- **Light baking needs buildings that stand still in the scene file.** Levels built while playing cannot be baked per level: bake the shade into each model (`ModelOcclusion.cs`). Say this in the plan.
- **Wet and dry at the same time**: `_Wetness` 0-1. Drive it from the weather.
- **23-25 draw less instead of more**: frustum culling, level of detail, object pooling. They have switches like the others, but a correct one changes nothing in the picture. They and the cost side of 10 are in [performance.md](performance.md).
- 18 and 19 follow the "Reduce motion" setting: off when it is on.

## Android: the nearest that works

When the game is for Android (the default for this user), pick from this table **by yourself**. No question per row: the plan table shows the choice and the user approves it once. The column "Lacks" goes into the plan in plain words.

| Asked for | On Android | Nearest replacement, first choice first | Lacks |
|---|---|---|---|
| HDRP | does not run | URP with `Game/Surface`, the HDRI sky, the lightmaps and the replacements below | HDRP's own area lights, volumetric light, screen space global illumination |
| 12 Screen space reflection | not in URP | the ray trace in the wet floor (`_SCREEN_REFLECTION`, ready). Low and Medium: reflection probe | probe: soft surroundings, no exact mirror image of nearby things |
| 13 Planar reflection | not in URP | `PlanarReflection.cs` (ready), one surface. Low, or more than one surface: reflection probe | the same |
| 10 Light baking, buildings in the scene | works | `LightBaker.cs` | nothing |
| 10 Light baking, buildings placed while playing | not possible per level | `ModelOcclusion.cs`: corner shade in the model, right at every place and angle. Models made in Blender anyway: `occlusion()` in `examples/blender/world/buildings.py` | coloured bounced light; only shade. Never call it a lightmap |
| 11 SSAO | works, heavy | High tier only; below that the baked shade or the ARM picture | contact shade between moving things |
| 18 Depth of field, bokeh | works, too heavy for play | gaussian, only for a short moment | round highlights |
| 7, 8 HDRI sky | works, "automatic" import cuts the brightness | formats per platform, as `SkyFromHdri` writes them (ASTC HDR, 2048 px) | nothing visible |
| 1-3 Textures at 2K | works, costs memory | 1024 px over 2 m, ASTC 6x6, normals 5x5 | nothing at playing distance |
| Ray tracing, compute-heavy effects | not something to count on | the reflections and baked light above | exactness |
| Frame rate on a phone | only a real phone proves it | without one: Auto starts careful and follows measured times; report the Mac number as a Mac number | say "not measured on a phone" |

- The replacement gets the same proof as the original: off/on pictures and its audit code. A replacement that changes nothing in the picture is not connected: baked vertex shade once had no effect at all, because the material did not read it.
- **Prove Android on Android.** The Mac build says nothing about the phone's shaders and texture formats. After the visual steps: `tools/unity.sh android`, start it in an emulator (devices.md), and compare one picture with the Mac picture of the same moment.
- Seen on an Android 14 emulator with OpenGL ES 3 (courtyard, High tier): photo textures, HDRI sky, projected mural, leaves, flame, pond and the wet floor's screen reflection all appear. The emulator has no ASTC HDR; Unity unpacked the sky by itself and it looked right. **Not yet seen on Android**: `ModelOcclusion` (builds without errors, pictures only from the Mac), and any frame rate on a real phone.
- Other platforms: iOS follows this table. PC and console only: the same skeleton, everything on High and XHigh; HDRP is worth a proposal only there.

## Quality tiers

Every game has them, in Settings: **Auto (default), Low, Medium, High, XHigh**. In Indonesian: Otomatis, Rendah, Sedang, Tinggi, Sangat tinggi. All in the skeleton:

- **One place for every number**: `Assets/Game/Settings/EffectSettings.asset` (`Core/EffectSettings.cs`). After changing a tier run `tools/unity.sh setup`; it rebuilds one pipeline asset per tier, so the build contains the right shader variants.
- `GraphicsDirector.Instance.Choose(QualityTier.High)` is all the Settings screen needs. It applies at once and is remembered. With Auto, show what is active: "Auto (High)".
- **Auto** starts from the device's memory, then follows measured frame times: after about 6 slow seconds one tier down; one tier up only with proven headroom and **outside play**, because a change can cause a hitch. A tier that was too heavy is not tried again in that session. It remembers where it settled.
- Tiers change the **picture, never the rules**. Obstacles, coins, view distance of anything the player must react to, and physics are the same on every tier.
- Low must still look good: photo textures, normals, wetness, colour grade and bloom stay. What goes first is what costs most: resolution, reflections, blur, shadow distance.
- Other systems follow `GraphicsDirector.Changed`: plants and particles × `Tier.detailDensity`.

| | Low | Medium | High | XHigh |
|---|---|---|---|---|
| Resolution / MSAA | 0.7 / off | 0.85 / 2x | 1 / 4x | 1 / 4x |
| Shadows | 40 m, hard | 75 m, soft | 130 m, softer | 160 m, softest, 4 cascades |
| SSAO | - | - | yes | yes, full size |
| Reflection on wet floors | probe | probe | 24 steps | 48 steps |
| Planar reflection | probe | 256 px | 512 px | 1024 px |
| Depth of field / motion blur | - / - | light / - | light / low | bokeh / medium |
| Plants and particles | 40 % | 70 % | 100 % | 100 % |

Measured in the courtyard scene at 2340 x 1080 on an Apple M2 Pro: Low 0.7 ms, Medium 1.5, High 3.0, XHigh 5.0 per frame. That proves the order of the tiers, not that they fit a phone: they have **not been measured on a real phone**. Correct them with the panel as soon as there is one.

## Order of work

One order for the whole skill; SKILL.md and visual.md point here.

1. **Gameplay and camera**, in grey boxes: composition and sizes.
2. **Base light**: sky, sun, shadows, exposure and tone mapping.
3. **Shapes and materials**: textures, ground and rock (S1), models from code (S2).
4. **Bounced light and reflections**: light baking, AO, screen space and planar reflection.
5. **Motion and living scenery**: animation, particles, water (S4), plants (S3).
6. **Camera and colour**: light shafts (S5), glow (S6), depth of field, motion blur, bloom, colour grade.
7. **Optimisation**: measured, not guessed.

Base light comes before materials because a colour is judged under the light it will live in. Baked light comes after them because it bounces their colours.

The next step does not start while the current one has errors. After each step: tests, build, before/after pictures, the maths audit ([math-audit.md](math-audit.md)), fix, then the checklist.

## Proof

Copy `CHECKLIST.md` (already in the project root) and keep it up to date. Three states: **not started**, **done**, **proven**. "Proven" needs a file or a number in the same row, and OK for its audit code; without them the word is "done".

```
tools/unity.sh compare Captures/fx/12 12 --times 1        # DIR EFFECT: DIR/compare = off | on | difference, and how much changed
tools/unity.sh compare Captures/fx/bloom Bloom --level w1_01 --from 800 --times 1
tools/unity.sh shot Captures/fx/low --quality low --times 1
tools/unity.sh measure 8                                   # real frame times for all four tiers
```

- `(ALMOST) NOTHING CHANGED` = the effect does not work, or the picture is taken where it cannot be seen (small things such as fireflies and a distant flame also stay below 0.2 %: move closer). A changed percentage alone is not proof either: open the picture, check the column "It is right when", and look **where** it changed. Ambient occlusion once "changed 19 %" of a picture, all of it on the floor, because it dragged the reflections along.
- The capture runs on a fixed clock, so off and on show the same moment.
- For movement (9, 14-17, 19) take several times or a video: `--fps 30 --seconds 4 --jpg`.
- The courtyard in `examples/techniques/` shows 21 of the 22 at work this way. Skeletal animation (14) is not in it; prove that one with the game's own character.
- Debug panel: **F1**, or a four-finger tap in a test build. Live fps, the tier, and a switch per technique. It is not in release builds. 14 (animation) and 5 (cutout) have a switch but turning them off only shows broken shapes; 22 off shows the checker.
- **Report measured numbers only.** `measure` speaks about this Mac; write the device next to the number. The slowest 1 % says more than the average. On a phone read the panel.

## Asset detail

Before a model or texture counts as finished:

1. **Same texture density.** Target 512 pixels per metre, tolerance 25 % (1024 px over 2 m); `tools/unity.sh audit` measures it (M1). A different density for one thing, such as the player's hands seen up close, is a decision written in the PRD. Check with the panel's row 22 off (checker): squares of the same size everywhere.
2. **Three layers of detail**: a clear silhouette, medium shapes (seams, bevels, joints), and fine detail in the normal and roughness maps. A smooth box with a good photo still looks like a box: bevel the edges by 5-20 mm so they catch the light.
3. **A full set**: colour, normal, ARM. A colour picture alone looks like wallpaper.
4. **Variation**: no visible repetition in one screen. Two scales, dirt in the corners, puddles, or a second texture.
5. **Up close and from the player's distance**, both captured. Models also pass `check_mesh.py` (3d-models.md).
6. **Closest first**: what the player looks at most (character, vehicle, hands) before distant buildings.
7. License checked and recorded in `SOURCES.md`: only CC0 or your own work, unless the user approves another license.

## Problems and causes

| Symptom | Cause | Solution |
|---|---|---|
| Relief looks inverted | DirectX normals in Unity | take `nor_gl` from Poly Haven, or flip the green channel on import |
| Everything shines like plastic | ARM or roughness imported as sRGB | `sRGBTexture = false` |
| Leaves get thin in the distance | mipmaps average the alpha | `mipMapsPreserveCoverage`, `alphaTestReferenceValue` = the material's cutoff |
| Dark edge around leaves | black behind the cutout | fill the colour outside the leaf too |
| Leaves lit from behind stay dark | the leaf shades its own back | look up the shadow 0.2 m closer to the light (in `Surface.shader`) |
| Black outlines around objects | SSAO too strong, or it reads bumped normals | intensity about 1.5, radius 0.3 m, flat normals in the DepthNormals pass |
| Soot on car bodies | SSAO on smooth paint (a road scene) | leave SSAO off in that game, bake AO into vertex colours |
| Wood grain runs sideways on posts | world mapping | `_Turn` = 1 |
| Texture swims on a moving object | `_WORLD_UV` on something that moves | normal UVs |
| Mural vanishes after loading | matrices are not saved in a material | `MuralProjector` sets them again at start |
| Shadows disagree with the sun in the sky | the light was turned by hand | turn the sky with `SkyFromHdri.Apply(turn)`, the light follows |
| Sun and shadows disagree in a scene nobody touched | another scene turned the same sky material | give `SkyFromHdri.Apply` its own `material` name per scene; the audit shows it as L2 |
| Almost no direct light, very long shadows | the sun in the HDRI is only 2-4° high | choose another sky; `SKY sun at height` is in the log. Late afternoon: 10-20° |
| Baked shade in a model shows teeth along the edges | too few points | `maxEdge` 0.25; a house then has about 12,000 points, so use 0.5 for buildings the player never comes close to |
| Baked shade is not visible | `_MODEL_AO` is off on the material, or the mesh has no vertex colours | `ModelOcclusion.Bake` switches it on |
| Lightmap is black or blurred | no lightmap layout on a mesh made in code | `Unwrapping.GenerateSecondaryUVSet` |
| Switching off one effect also switches off another | they share data. Wet floor reflections once vanished together with SSAO, because the depth copy was made too late | `copyDepthMode = AfterOpaques` (in `ProjectSetup`) |
| Bloom lights up the sky and wet stone | the sun in the HDRI is thousands of times brighter than white | `SkyFromHdri` limits the sky; lanterns and fire glow above the threshold |
| Flat backdrop vanishes behind the sky | a transparent material below queue 2500 | cutout material |
| Reflections are stretched to twice their height | rays that pass behind an object count as a hit | compare the depth again at the point found (in `Surface.shader`) |
| Sun suddenly straight overhead, after an Android build | "automatic" HDR import cuts the brightness at 1 on Android | formats written out per platform (in `SkyFromHdri`) |
| Changing the bias of a Light does nothing | `usePipelineSettings` is on | turn it off on the light, or change the pipeline asset |
| Dark line on the floor where two pieces touch | hidden sides of boxes darken the baked light | flat floor pieces |
| Reflection has dots along its edge | random step offset per pixel | the same steps for every pixel |
| Effect works in the Editor, not in the build | the variant was stripped because no pipeline asset uses it | turn it on in a tier's asset, not only from code |

## Code map

In every project (from the skeleton):

| Need | File |
|---|---|
| All numbers, tiers | `Core/EffectSettings.cs`, asset in `Settings/` |
| Auto | `Core/AutoQuality.cs`, tests in `QualityTests.cs` |
| Switches | `Core/Effects.cs`, panel `Gameplay/EffectsPanel.cs` |
| Applying, focus, speed | `Gameplay/GraphicsDirector.cs` |
| Material | `Gameplay/Resources/Surface.shader` |
| Before/after | `tools/unity.sh compare`, `tools/compare.swift` |

In `examples/techniques/` (copy only what the game uses):

| Need | File |
|---|---|
| Pond | `PlanarReflection.cs`, `Shaders/Pond.shader` |
| Fire and other picture loops | `Shaders/Flipbook.shader`, `flame()` in `make_assets.py` |
| Mural | `MuralProjector.cs` |
| Backdrops | `ParallaxLayers.cs` |
| Sky, sun, ambient light | `Editor/SkyFromHdri.cs` |
| Lightmaps | `Editor/LightBaker.cs`; settings and size in performance.md |
| Shade baked into a model that is placed while playing | `Editor/ModelOcclusion.cs`: `ModelOcclusion.Bake("Assets/.../House.prefab")` |
| Everything together: a temple courtyard after rain | `make_assets.py`, `Editor/CourtyardBuilder.cs`, `Courtyard.cs` |
