# Scenery: rock and ground shapes, models from code, plants, water, light beams, glow

Six things that make a place look like a film shot, all built from code and cheap enough for phones. They are lettered **S1-S6** in the plan table and in `CHECKLIST.md`; they have no switch in the debug panel. The working example is `examples/scenery/`: a lighthouse cove that uses all six.

Contents: [The flow](#the-flow) · [Noise](#s1-noise-displacement) · [Models from code](#s2-models-from-code) · [Plants](#s3-instanced-foliage) · [Water](#s4-water) · [Light beams](#s5-light-shafts-and-beams) · [Glow](#s6-glowing-surfaces) · [Proof](#proof) · [Measured](#measured) · [Problems and causes](#problems-and-causes) · [Code map](#code-map) · [Sources](#sources)

## The flow

It sits inside the seven steps of [visual-techniques.md](visual-techniques.md#order-of-work); the camera never moves between the pictures.

```
1 BLOCKOUT  camera, composition, boxes of the right size
2 LIGHT     sun angle, sky colour, shadows, exposure        a low sun from the side shows relief
3 SHAPE     S1 ground and rock, S2 buildings and props, then their materials
4 LIVING    S4 water, S3 plants
5 AIR       S5 beams, S6 glow, then bloom and colour grade
6 CHECK     one picture per step, then cost and frame time
```

A step whose picture does not get better is taken out again.

## S1 Noise displacement

**For** ground, banks, islands, cliffs and rock seen from a distance. **Not for rock close to the camera**: use a CC0 scan there (final-decisions.md: procedural rocks were rejected even after smoothing).

Start from the smooth shape the level needs, then add noise only where it should be rough:

```
h = shape(x, z) + edge(x, z) · A · ridged(x/λ, z/λ)
fbm(p)    = Σ gainⁱ · noise(p · 2ⁱ) / Σ gainⁱ          noise = 2·PerlinNoise − 1
ridged(p) = 1 − 2·|fbm(p)|                             sharp crests
edge      = 4·s·(1 − s) + 0.12                         s = 0 sea floor, 1 top: strongest on the cliff
terrace   = (⌊h/d⌋ + smoothstep(0.45, 0.95, frac(h/d))) · d     ledges every d metres
grid step = λ / 2^(octaves−1) / 4                      four cells per finest wave
```

- Example: λ = 5 m, 3 octaves, A = 1.3 m, ledges every 0.75 m, step 0.31 m: a 40 m island is 128 × 128 cells = 32,768 triangles. A fourth octave quadruples that for detail that belongs in a normal map.
- Past 65,535 points set `Mesh.indexFormat = UInt32` **before** the points.
- Materials by slope and height, as submeshes: rock where steep, soil where flat, dark and smoother rock at the waterline.
- Gameplay needs the same function: put things with `Height(x, z)`, never with a second copy of the numbers.
- Flatten under buildings (blend to their floor height), or they hang over a ledge.
- Keep the path the player drives or walks on out of the noise.

**Right when** the outline against the sky or water is uneven, the ledges catch the light, and nothing floats or is buried.

## S2 Models from code

**For** simple, repeated or exact shapes: towers, pillars, pots, fences, road parts, buildings in a row. **Look for a CC0 asset first** for people, vehicles and anything with much hand-made detail (visual.md, "CC0 assets").

```
1 side view   a list of (radius, height) points, one material per piece
2 build       turn it around the axis: sides × pieces faces
3 details     windows, rails, doors as separate small parts, 2-5 mm proud of the wall
4 check       close up, and scripts/check_mesh.py for models made in Blender
```

| Way | For | Code |
|---|---|---|
| Lathe (side view turned) | towers, pillars, pots, trunks | `examples/scenery/Lathe.cs` |
| Cross-section along a path | roads, walls, pipes, rails | `examples/road/Gameplay/Road/RoadSectionMesh.cs` |
| Loft, tube, cut in Blender | vehicles, houses | `examples/blender/world/kit.py` |

- Point on a lathe: `(r·cos a, y, r·sin a)`, `a = k·2π/sides`. Front faces are clockwise seen from outside.
- Sharp edges: every face has its own points. Smooth round: share points between neighbouring sides.
- UVs in metres (`distance along the side view / tile size`), so photo textures keep one size.
- 10-16 sides are enough for a tower seen from 30 m; add sides only where the outline shows corners.
- Three layers of detail apply here too (visual-techniques.md, "Asset detail").

## S3 Instanced foliage

```
1 clump     one mesh of a few blades or leaf cards, uv.y = height in the blade (0..1)
2 scatter   jittered grid; refuse water, cliffs, paths and buildings; shuffle
3 draw      Graphics.RenderMeshInstanced, at most 1023 copies per call
4 thin      count = all × Tier.detailDensity; the shuffle keeps the thinning even
5 sway      in the vertex shader: offset = wind · gust · uv.y²
```

```
gust   = sin(ω·t − φ) + 0.4·sin(2.7·ω·t − 2.3·φ),   φ = x·0.35 + z·0.22     gusts travel across the field
clumps = area × per m²                                                      7 per m² reads as dense from 30 m
```

- Example: a clump is 6 blades = 24 triangles; 1,716 clumps = 41,184 triangles at High, 686 at Low.
- `material.enableInstancing = true`, or the draw call throws. The material must be referenced by a scene or an asset, or the build leaves the shader out.
- `worldBounds` must cover every clump **and the sway**; Unity does not know about points moved in a shader.
- No shadow casting for grass. Cull the field in clumps of 10-30 m when it is long (performance.md), and hide it where it is smaller than a pixel.
- Leaf cards use alpha cutout: watch overdraw and keep `mipMapsPreserveCoverage` (visual-techniques.md, technique 5).
- Larger worlds: `examples/gliding/World/Vegetation.cs` and `Flora.cs`, with `Shaders/Foliage.shader` (sway, leaf flutter, light through leaves).

## S4 Water

Opaque, so it needs no depth texture and no screen copy. The mesh carries its own depth.

```
1 mesh      a flat grid; vertex colour r = clamp((waterline − ground height) / 3 m)
2 ripples   3-4 sine waves, only their slope goes into the normal
3 sky       Fresnel: how much mirrors, by the viewing angle
4 glint     sun highlight
5 foam      a moving band where depth is small
```

```
k = 2π/L,  ω = √(9.81·k),  speed = √(9.81·L / 2π)      L = 4.7 m → 2.7 m/s, 1.3 m → 1.4 m/s
slope   = direction · a·k·cos(k·(direction·p) − ω·t)     normal = (−slope.x, 1, −slope.z)
fresnel = 0.02 + 0.98·(1 − n·v)⁵                         straight down 2 %, at 70° from the normal 14 %, at 85° 64 %
```

- **Straight parallel waves read as stripes.** Bend the position with two slow sines before the waves, and use directions that are not multiples of each other.
- Fade the slope with distance (`1 / (1 + 0.05·d)`), or far water sparkles.
- Foam follows the mesh spacing: 1 m gives a soft band. A thinner shore line needs a finer mesh near the shore.
- Moving ground (tide, waves against rock) needs the depth recomputed. Real wave height (the mesh moving) needs larger `mesh.bounds`.
- Reflections of objects: planar reflection for one pond (visual-techniques.md, 13). Rivers with currents and waterfalls: visual.md, "Water" and "Waterfalls".

## S5 Light shafts and beams

URP has **no volumetric light**. The phone version is a flat ribbon that turns around its own axis to face the camera and only adds light. The full-screen radial blur (GPU Gems 3, chapter 13) costs a screen-sized pass and needs the sun in the picture.

```
1 axis      sunbeams: towards the sun. lamp beams: out from the lamp
2 ribbons   8-12 for sunbeams, different widths and lengths; 2 for a lighthouse
3 fade      across, at both ends, near the camera, and when seen end-on
4 budget    add up the screen cover
5 darken    added light needs something darker behind it
```

```
side    = normalize(axis × view)                          widen the line by side · (u − ½) · width
across  = (1 − (2u − 1)²)²
forward = 0.25 + 0.75 · ((1−g)² / (1+g²−2g·cos θ))^1.5    θ = angle between view and sun (Henyey-Greenstein)
          g = 0.35: θ 0° → 1.00, 30° → 0.81, 60° → 0.55, 90° → 0.42, 180° → 0.33
cover   = length · width / (4 · d² · tan²(fov/2) · aspect)        1 = one extra screen
```

- A ribbon 20 × 2.2 m at 33 m, fov 36°, aspect 2.17 covers 4.4 % of the screen. The example's 11 ribbons cover at most 47 %. Starting limit for a phone: under 100 %, checked with the panel.
- Scale the number of ribbons with `Tier.detailDensity` in a game where they are part of play.
- They never block the view of anything the player must react to.
- Strength 0.2-0.3 for sunbeams, about 0.55 for a lamp beam (`Blend One One`). Fog takes light away from them.
- The ribbon cuts straight into the ground. Fade that end; a soft intersection would need the depth texture.

## S6 Glowing surfaces

A surface looks lit from inside only when **emission and bloom work together**: without bloom it is just a flat bright patch.

```
glows when      brightest channel (linear) > t − t/2,  t = GammaToLinear(bloom threshold)
share in bloom  b > 1.5·t: (b − t)/b
```

| Brightest channel | 0.5 | 0.8 | 1 | 2 | 5 |
|---|---|---|---|---|---|
| Skeleton (threshold 0.95) | 0 % | 9 % | 17 % | 55 % | 82 % |
| Threshold 1.15 | 0 % | 1 % | 4 % | 31 % | 72 % |

- `Game/Surface` has `_Emission` (HDR). Windows, lanterns, tail lights: brightest channel 2-5. Ordinary surfaces in sunlight should stay under the start value, or the whole picture hazes.
- Emission **does not light the surroundings** while playing. Bake it (`globalIlluminationFlags = BakedEmissive` and a lightmap, performance.md "Baked light"), or add one small light without shadows.
- A lamp that switches: change `_Emission` through a material copy or a `MaterialPropertyBlock`, not the shared asset.
- Bloom itself: threshold and intensity are in `EffectSettings` (visual-techniques.md, technique 20).

## Proof

Same camera, two pictures: without and with. Give the game a way to leave a part out in captures, as `Cove.cs` does:

```
tools/unity.sh shot Captures/s/0 --scene Cove --times 3 --without ground,tower,grass,water,shafts,glow
tools/unity.sh shot Captures/s/6 --scene Cove --times 3
tools/unity.sh shot Captures/s/nobloom --scene Cove --times 3 --off Bloom      # S6 needs both
swift scripts/contact_sheet.swift Captures/s/all.png …                          # one row per step
```

An unknown name must be reported as an error, so a typo never looks like proof. Then open the pictures and judge each row's "Right when".

## Measured

The cove at 2340 × 1080 on an Apple M2 Pro (31 December 2026). **Not measured on a phone.**

| Tier | ms per frame | Draw calls | Triangles (all passes) | Grass clumps |
|---|---|---|---|---|
| Low | 0.58 | 37 | 134,000 | 686 |
| High | 1.39 | 72 | 225,000 | 1,716 |

## Problems and causes

| Symptom | Cause | Solution |
|---|---|---|
| The cliff is a smooth mound | noise too broad or too low, and the sun behind the camera | shorter λ, ledges (terrace), sun from the side |
| Mesh errors or missing triangles on a large grid | more than 65,535 points with 16 bit indices | `indexFormat = UInt32` before the points, or a larger step |
| Things float or are buried | placed with other numbers than the ground | one `Height(x, z)` for both |
| Grass is not drawn | instancing off on the material, or shader left out of the build | `enableInstancing`, reference the material from the scene |
| Grass vanishes at the screen edge | bounds do not include the whole field and the sway | expand `worldBounds` |
| Water has regular stripes | a few straight waves | bend the position, more directions, fade with distance |
| Far water sparkles | ripples smaller than a pixel | fade the slope with distance |
| Beams are hardly visible | added light on a bright sky | darker or deeper sky first, then strength |
| A beam ends in a hard edge | no fade at that end, or it enters the ground | `_FadeStart`, `_FadeEnd` |
| Nothing glows | brightness under the start value, Bloom off, or post-processing off on the camera | the table above |
| Everything glows | sunlit walls above the start value | raise the threshold or lower exposure |

## Code map

In `examples/scenery/` (copy only what the game uses; how to run it is in `examples/MAP.md`):

| Need | File |
|---|---|
| The formulas above | `SceneryMath.cs` |
| Island with noise and ledges | `NoiseGround.cs` |
| Turned models | `Lathe.cs` |
| Instanced grass, thinned by tier | `GrassField.cs`, `Shaders/GrassWind.shader` |
| Water | `Shaders/SceneryWater.shader`, `Water()` in `Cove.cs` |
| Sunbeams and lamp beam | `LightShafts.cs`, `Shaders/LightShaft.shader` |
| Everything together | `Cove.cs`, `Editor/CoveBuilder.cs` |

## Sources

- K. Perlin, "An Image Synthesizer", SIGGRAPH 1985. Unity [`Mathf.PerlinNoise`](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Mathf.PerlinNoise.html) (may return slightly outside 0..1, so clamp).
- [GPU Gems 3, ch. 1: procedural terrains](https://developer.nvidia.com/gpugems/gpugems3/part-i-geometry/chapter-1-generating-complex-procedural-terrains-using-gpu)
- Unity [`Mesh.indexFormat`](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Mesh-indexFormat.html), [`Graphics.RenderMeshInstanced`](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Graphics.RenderMeshInstanced.html)
- [GPU Gems, ch. 7: waving grass](https://developer.nvidia.com/gpugems/gpugems/part-i-natural-effects/chapter-7-rendering-countless-blades-waving-grass)
- [GPU Gems, ch. 1: water from physical models](https://developer.nvidia.com/gpugems/gpugems/part-i-natural-effects/chapter-1-effective-water-simulation-physical-models)
- C. Schlick, "An Inexpensive BRDF Model for Physically-based Rendering", 1994 (the Fresnel formula)
- L. Henyey, J. Greenstein, "Diffuse radiation in the galaxy", 1941 (forward scattering)
- [GPU Gems 3, ch. 13: light scattering as a post process](https://developer.nvidia.com/gpugems/gpugems3/part-ii-light-and-shadows/chapter-13-volumetric-light-scattering-post-process)
- URP [Bloom](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/post-processing-bloom.html); threshold and soft knee read from `PostProcessPass.cs` and `Bloom.shader` of URP 17.
