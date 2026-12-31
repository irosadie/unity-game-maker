# Visuals

Contents: [Order of work](#order-of-work) · [CC0 assets](#cc0-assets) · [Plants and fields](#plants-and-fields) · [Water](#water) · [Waterfalls](#waterfalls) · [Wet lens](#wet-lens) · [Colour](#colour-and-contrast) · [Realistic worlds](#realistic-worlds) · [Budget](#budget) · [Code map](#example-code-map)

## Order of work

The order of the whole job is in [visual-techniques.md](visual-techniques.md#order-of-work). Inside the world: choose the mood (time, weather, sky colour) and set it as the base light first, then work on: sky and fog, water or ground, path edges, plants, landmarks, and only then details. Fog hides the end of the world and makes near and far felt. Sky, sea and fog use the same horizon colour function so there is no seam.

Characters may have a soft cartoon style; rocks, wood, ground and water are made realistic. That mix suits a casual game. When the game is asked to be realistic, the people must be realistic too: see [Realistic worlds](#realistic-worlds).

## CC0 assets

1. Search, and confirm the license on the asset's own page. Used so far: [Poly Haven](https://polyhaven.com) (all CC0) and one hot-air balloon from mint.gg (CC0). Marketplaces such as CGTrader and TurboSquid use their own or "editorial" licenses; do not use them without reading the terms and getting the user's permission.
2. Poly Haven has a public API: `https://api.polyhaven.com/assets?type=models` for the list, `https://api.polyhaven.com/files/NAME` for file addresses. Take the glTF and 1K textures (colour and OpenGL normal).
3. Simplify with windowless Blender (`/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --disable-autoexec --python script.py -- in out`): merge duplicate points, fit the size to the collision box, reduce triangles, export OBJ (`up_axis='Y'`, `forward_axis='NEGATIVE_Z'`). Guide: near obstacles 2,400-3,600 triangles, edge decorations 600-900 with a far version of 160-260.
4. Scans are usually too dark and brownish next to the game's colours. Provide brightness, colour neutralizing, moss and a wet line in the shader (`World/Shaders/Scan.shader`).
5. Record name, source and license in `SOURCES.md` in the asset folder.

**Assets with an Indonesian feel:** [Asia 3D Assets](https://github.com/PandhuWibowo/asia-3d-assets) (glTF, CC BY 4.0, credit required) contains underbone and maxi motorbikes, minibuses, buses, pickups, MPVs, pedicabs, riders, passengers, food stalls, shophouses, village houses, joglo houses, mosques, petrol stations, minimarkets, rice fields. Used by the motorbike example; download from that address (about 500 MB), its catalogue and triangle counts are in `examples/motorbike/ASSETS.md`, how to prepare them in `examples/motorbike/tools/prepare_assets.py`. The repo is new (December 2026) and made by one person, so its provenance is untested: keep a copy and mention this before release.

- Read it through the `com.unity.cloud.gltfast` package, then bake your own meshes and prefabs. Look at triangle counts per level: MPV 200 / 70 / 24 thousand, underbone 72 / 25 / 9 thousand. The player's vehicle uses level 1, traffic level 2.
- Simplify **per part** and compare surface area before and after; below 92 %, repeat with edges preserved. Skirts, headscarves and belts once vanished without a message.
- After baking, compare the list of parts with the original. Transparent parts are easily dropped: a helmet visor once vanished that way.
- Change colours that recall a brand (the green jacket of online ojek drivers).

For objects seen up close (cars, cabins, weapons) and for finding holes and fragments, read [3d-models.md](3d-models.md).

The checks before an asset counts as finished (texture density, three layers of detail, full texture set) are in [visual-techniques.md](visual-techniques.md#asset-detail).

No suitable CC0 asset? Make it in code, but give it curves, thickness, colour variation and a natural size. Capture it up close before calling it done.

## Plants and fields

The flow, the wind formula and a small working example: [scenery.md](scenery.md#s3-instanced-foliage).

- Draw with `Graphics.RenderMeshInstanced`, two to three levels of detail and a limited view distance. The gliding example's worlds hold 25-77 thousand plants this way.
- Fields (sample: `Core/LotusPlan.cs`): scatter from large to small, refuse whatever touches the lane, thinner towards the edge so it does not look like a cut-out circle. The layout is in Core so its open lane can be tested.
- Decorations that can be run over part and sink through the shader (the player's position is sent as a global value), without collision.
- Trees start a few metres from the water's edge so they do not cover the camera.

## Water

The flow, the formulas and a small working shader: [scenery.md](scenery.md#s4-water). The notes below come from rivers with currents.

Opaque, not transparent, so it is cheap on phones; depth is read from a map made per level. The layers: a deep-shallow gradient, three layers of ripples, reflections of sky and forest edge, sun glints, foam at the edges and in fast currents.

The scrolling of the current texture must be **the same at every point**. `time * speed` with a different speed per point looks fine for the first seconds, then turns into streaks after a few minutes. Store the length of the current as travel time in the uv, then scroll uniformly.

## Waterfalls

It took five rounds to be accepted. What finally worked:
1. The lip is shifted unevenly upstream (bays of up to about 16 m on a wide river) and the water mesh is dense there (97 columns per slice).
2. Rocks are placed on the lip, below the lip and in the pool, with a deterministic layout.
3. Water is computed around those rocks: flow lines bend, foam in front of and behind rocks, the curtain thins below a rock until the wall shows, and thickens in the gaps.
4. Fine mist and splashes where the water lands. Big fog clumps are cut in a straight line by the water surface, so use small ones.

All of this is only appearance; physics and the player's landing point do not change.

## Wet lens

The rules on when and how much are in final-decisions.md. Technically: take `_CameraOpaqueTexture`, refract it through irregular drop shapes, mist as a blurred picture (not white), trails sliding down. Turn on the camera's screen copy only while the effect is active because it is expensive on phones. Respect the "Reduce motion" option.

## Colour and contrast

The approved post-processing (already in the skeleton; the numbers are in `Settings/EffectSettings.asset`): ACES, contrast +22, saturation +22, exposure +0.28, bloom 0.3-0.5, vignette 0.2. Those values were tuned for the gliding example's light; measure again in a new game. For realistic worlds the numbers are far calmer, see [Realistic worlds](#realistic-worlds).

`swift ~/.agents/skills/unity-game-maker/scripts/contrast.swift photo.png` gives the numbers. The results the user approved:

| Measure | Guide |
|---|---|
| Dark-light range p5-p95 of the whole picture | 140-180 |
| Pure black / pure white | 0 % / at most 1 % |
| Median brightness of the dark part of the water | 62 and up (below 57 feels too dark) |
| Saturation of leaf green up close | about 85 %, not 99 % |

When a picture feels lacking, usually one colour is wrong (water too dark, glaring green), not the contrast of the whole screen. Raising global contrast turns water black and the path hard to see. After a change, measure again in the same picture: a small shader change can be nearly invisible because of post-processing (an 18 % damping once yielded only 3 %).

## Realistic worlds

In the road example: village, rice fields, market, roads, vehicles and people. All from the scripts in `examples/blender/world/`, so it can be rebuilt; the scripts are fixed, not the FBX files.

- **Vehicles and buildings**: windowless Blender with a small library of its own (`kit.py`: loft, tube, lathe, cut). Textures, skies and some plants from Poly Haven (`fetch.py`).
- **People**: Microsoft Rocketbox (MIT license; the license text ships along). Bodies and motions are separate, bones are matched by name, so one motion serves everyone (`people.py`, `examples/road/Editor/CharacterBuilder.cs`).
- **The world is placed by code along the road** (`examples/road/Gameplay/World/`): land is divided into rice fields, village, groves, market. The mood changes every 200-300 m so it is not monotonous.
- **Post-processing**: ACES, exposure +0.42, contrast +7, saturation -4, bloom 0.28 (threshold 1.15), vignette 0.16. The casual gliding values (contrast and saturation +22) make a real world look like plastic.
- **Mobile URP** (before quality tiers existed; new games use the tiers in visual-techniques.md): render scale 0.9, MSAA 4x, HDR, shadows 75 m with two 2048 cascades, no depth or opaque copy. Corner shadows (SSAO) are not used: too strong looks like soot on car bodies. When baking corner shadows into vertex colours, clamp the darkest to 0.22.
- **Import settings by file name** (`examples/road/Editor/ArtImporter.cs`): ASTC 6x6, normals 5x5, tiled textures 1024 on phones, leaves and hair with `mipMapsPreserveCoverage` at a threshold of 0.4 so they do not thin out in the distance.
- **Weather and wetness** through global shader values. Changing materials one by one is slow and leaves residue in the Editor.
- People in other cars, townspeople and signboards add more life than extra triangles.

Final sizes: characters 64 MB, vehicles 46, textures 45, nature 7.4; APK about 116 MB. On the emulator 25-38 fps and about 419 MB of memory. **Never measured on a phone.**

## Budget

About 125-175 draw calls and 200-480 thousand triangles on screen. Shadows 130 m with two cascades, MSAA 4x (the High tier). The simulator example uses 60 m and MSAA 2x because its cabin is seen up close; how to compute shadow fineness is in math.md. The gliding example's APK was 52 MB. Check the numbers with `tools/unity.sh cost`; how to get them down is in [performance.md](performance.md).

## Example code map

In `examples/gliding/`:

| Need | File |
|---|---|
| Mood and colours per world | `World/WorldLook.cs` |
| Shared sky, fog, light | `World/Shaders/ExampleWorld.hlsl`, `Sky.shader` |
| Water, waterfalls, currents around rocks | `World/Shaders/Water.shader`, `World/GroundBuilder.cs`, `World/Effects.cs`, `World/FallStream.cs` |
| Plants in large numbers | `World/Vegetation.cs`, `World/Flora.cs` |
| Scanned assets | `World/Shaders/Scan.shader`, `World/Editor/ScanBaker.cs`, `World/Resources/World/Scan/SOURCES.md` |
| Water lilies and fields | `World/Editor/LotusBaker.cs`, `World/Shaders/Lotus.shader`, `Core/LotusPlan.cs`, `Gameplay/LotusGarden.cs` |
| Portals and cable balls | `Gameplay/Resources/ExamplePortal.shader`, `Gameplay/CourseView.PowerLine.cs` |
| Wet lens | `Feedback/Vfx/LensWater.cs`, `Feedback/Resources/Feedback/Shaders/FxLensWater.shader` |
