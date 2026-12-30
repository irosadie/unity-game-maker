# Drawing less: culling, detail levels, pools, baked light

Four ways to make a game lighter **without changing the picture**. They are numbered like the visual techniques, so the switches, `compare` and the checklist work the same way: **23 frustum culling, 24 level of detail, 25 object pooling, 10 baked light**.

Contents: [What each one saves](#what-each-one-saves) · [The flow](#the-flow) · [From symptom to technique](#from-symptom-to-technique) · [Frustum culling](#23-frustum-culling) · [Level of detail](#24-level-of-detail) · [Object pooling](#25-object-pooling) · [Baked light](#10-baked-light) · [Together](#how-they-affect-each-other) · [Proof](#proof) · [Problems and causes](#problems-and-causes) · [Code map](#code-map) · [Sources](#sources)

## What each one saves

| # | Technique | Saves | Does not help with | Unity does by itself | Your work |
|---|---|---|---|---|---|
| 23 | Frustum culling | draw calls, vertices | what is in view, hidden or not | leaves out every object whose box is outside the view | make objects that *can* be left out: pieces, right bounds, a near far plane |
| 24 | Level of detail | vertices, triangles smaller than a pixel | draw calls (only hiding does), pixel cost | picks the level | make the levels, choose the distances |
| 25 | Object pooling | hitches while playing | the average frame | stores objects (`ObjectPool<T>`) | sizes, resetting, giving back |
| 10 | Baked light | light cost per pixel | moving things, lamps that change | reads the lightmap | what is static, texels per metre, probes |

## The flow

Part of building the world, not a repair at the end. Per scene or level:

```
1 BUDGET    write the numbers in the PRD: draw calls, triangles, 16.7 ms (start: prd.md)
2 SORT      every object into one row of the table below
3 CALCULATE far plane, piece length, switch distances, pool sizes, texels per metre (DrawMath.cs)
4 BUILD     pieces -> levels -> pools -> bake last, because a bake is wasted when the scene still changes
5 MEASURE   tools/unity.sh cost            what is each one worth?
6 LOOK      tools/unity.sh compare         nothing may change (10: only a little)
7 AUDIT     tools/unity.sh audit           P1 P2 P3 L5
8 RECORD    CHECKLIST.md, rows 23, 24, 25, 10
```

Step 5 shows no gain? Take it out again: every technique costs memory or complexity.

| Object | Culling | Detail | Pool | Light |
|---|---|---|---|---|
| Ground, road, river | pieces | - | - | lightmap if it is in the scene file |
| Buildings in the scene | one object per building | LODGroup when dense | - | lightmap |
| Buildings placed while playing | one object per building | LODGroup | `PathStream` when they repeat | `ModelOcclusion` + probes |
| Rocks, statues, scanned props | - | **Mesh LOD** | `PathStream` | probes |
| Trees and grass | clumps of 10-30 m | LODGroup, hidden at the end | `PathStream` | probes |
| Traffic, people | - | LODGroup; Mesh LOD only after looking at the joints | `ScenePool` | probes |
| Coins, obstacles | - | **never hidden by distance** | `ScenePool` | probes or none |
| Sparks, hits, floating text | - | - | `ScenePool`; a ParticleSystem already pools its own particles | none |
| Lamps that never change | - | - | - | **baked**, only the glowing bulb is drawn |
| Sun | - | - | - | Mixed: bounce baked, direct light live |

## From symptom to technique

Measure first (`tools/unity.sh cost`, the F1 panel); do not guess.

| What you see | Look at | Use |
|---|---|---|
| Hitch when many things appear | `made-while-playing` > 0 | 25 |
| Regular hitch every few seconds | `memory/frame` > 1 KB | 25, and no strings, LINQ or new lists in `Update` |
| Many draw calls, CPU time high | `draws`, `setpass` | 23; fewer different materials |
| Millions of triangles | `triangles` | 24, then 23 |
| Slow with few triangles | GPU time, falls when the window gets smaller | not these four: resolution, transparent layers, post-processing. With many lamps: 10 |
| Slow although most of it is behind walls | draws high, screen simple | occlusion culling, in cities and buildings only |

## 23 Frustum culling

The camera sees a cut-off pyramid (frustum). For every renderer Unity tests its **box** (`Renderer.bounds`) against six planes; outside one of them = not drawn. This is always on. What goes wrong is that objects cannot be left out.

**Formulas** (`DrawMath`)

| Wanted | Formula | Example |
|---|---|---|
| Horizontal angle | `2 atan(tan(v/2) · width/height)` | v 60°: portrait 9:19.5 = 30°, landscape 20:9 = 104° |
| Share of the surroundings in view (`ShareInView`) | `horizontal / 360` | portrait 8 %, landscape 29 % |
| Sphere in view (`SphereVisible`), p in camera space | `near - r ≤ p.z ≤ far + r`, `abs(p.x)·cos a - p.z·sin a ≤ r`, a = half the horizontal angle; the same for y | for own systems: AI, sounds, spawning out of sight |
| Far plane (`FogEnd`) | `√(-ln 0.003) / density = 2.41 / density` | fog 0.004: 603 m. Unity's 1000 m would draw invisible things |
| Pieces drawn (`PiecesInView`) | `ceil((ahead + behind) / length) + 1` | 603 m in pieces of 80 m: 9 instead of the whole road |
| Shadow reach (`ShadowReach`) | `height / tan(sun height)` | 10 m tree, sun at 20°: 27 m. Objects this far behind the camera must still exist |

**Rules**
- **Long things in pieces**: road, river, rails, walls. Piece ≈ view distance / 5 to / 10. Longer = too much is drawn, shorter = more draw calls. The first skeleton had the whole road as one mesh and drew all of it, always.
- Do not merge a whole level into one mesh "to save draw calls": it can never be left out. Merge per piece.
- **Bounds must hold every vertex.** After changing vertices: `RecalculateBounds()`. Vertices moved in a shader (waves, wind, bending worlds) are unknown to Unity: enlarge `mesh.bounds` by the largest movement.
- **Light the whole stretch, then cut it.** `RecalculateNormals()` on a piece sees only that piece's triangles, so the two rows at a cut get different normals and a line of light or shade crosses the road. Build the stretch as one mesh (bumps and hills included), take its normals once, then copy each piece's rows (vertices, normals, UVs, colours); neighbours share their cut row. Test it: at every shared vertex the two normals are less than 0.5° apart. A flat road with all normals up hides the mistake, as in the skeleton's grey box.
- Far plane = end of the fog. Small things earlier: `Detail.HideBeyond`, or `Camera.layerCullDistances` for a whole layer.
- Objects outside the view may still be drawn into the shadow map. Small things: `shadowCastingMode = Off`.
- `Graphics.RenderMeshInstanced` is culled as one group: one call per piece of the map, with its own `worldBounds`.
- Own code for unseen things: `OnBecameInvisible`, or `CullingGroup` for hundreds of points without objects. `Animator.cullingMode = CullUpdateTransforms` for bystanders.
- **Occlusion culling** (hidden behind walls) needs static buildings, a bake and memory, and costs CPU. Only for closed streets and rooms, never for an open road.

## 24 Level of detail

Two tools in Unity 6.3. **Never both on one object**; Unity advises against it.

| | Mesh LOD | LODGroup |
|---|---|---|
| Made by | the importer: "Generate Mesh LODs" (`ModelImporter.generateMeshLods`), or `MeshLodUtility.GenerateMeshLods` | you: Blender, or a simpler shape |
| Each level | about half the triangles, same vertices, same material | anything: other materials, no shadow, a card, nothing |
| Memory | at most twice the index data | a full mesh per level |
| Good for | rocks, statues, scans, dense ground; from 256 triangles | trees, vehicles, buildings, people, anything that should disappear |
| Quality tier | `QualitySettings.meshLodThreshold` (higher = simpler sooner) | `QualitySettings.lodBias` (higher = detailed for longer) |
| Traps | static batching, GPU instancing and particles always draw level 0; joints of skinned models may break; no cross-fade without the GPU Resident Drawer | wrong distances; pops |

Both settings are per tier in `EffectSettings`. `lodBias` does **nothing** for Mesh LOD, so a tier with only a lower `lodBias` leaves scans untouched.

**Formulas**

`h = size · lodBias / (2 · d · tan(fov/2))`: height on screen, 1 = full picture. This is what LODGroup compares (`ScreenHeight`); size = `LODGroup.size` × the largest scale.

| Wanted | Formula | Example (fov 60°, 1080 px high) |
|---|---|---|
| Distance for a height (`DistanceAtHeight`) | `d = size · bias / (2 h tan(fov/2))` | 2 m object, h 10 %: 17 m |
| Switch that nobody sees (`DistanceForError`) | `d = e · H / (2 · px · tan(fov/2))`, e = largest gap between the two surfaces, px = 1 to 2 | e 2 cm: 19 m at 1 px, 9 m at 2 px |
| Triangles worth drawing (`TriangleBudget`) | `2 · π/4 · (h·H)² / 16`, disc on screen, front and back, 16 pixels each | h 50 %: 28,600. 30 %: 10,300. 10 %: 1,150. 5 %: 290 |

So: take the triangles of a level, look up the height at which they are enough, and that gives the distance where the level above may stop.

**Rules**
- In metres, not percentages: `Detail.Levels(root, fov, (25f, near), (60f, middle), (float.PositiveInfinity, far))`. Metres hold for `lodBias` 1; High (1.4) switches at 1.4 × that.
- **Whatever the player must react to ends with `PositiveInfinity`.** `lodBias` also moves the distance at which a LODGroup hides its object: a coin hidden at 100 m would vanish at 70 m on Low, and tiers may never change the rules (visual-techniques.md).
- Two or three levels, each at most 70 % of the one before (audit P2), better about half. The far level casts no shadow.
- Cross-fade dithers between two levels. `Detail` turns it on, animated, so it costs only while switching. A shader of your own needs `LOD_FADE_CROSSFADE` (see `Cut` in `Surface.shader`), or it switches hard without a message.
- The field of view widens while going fast (60 to 75°): everything gets 25 % smaller on screen, so levels change earlier. That is fine.
- The player's own vehicle, hands and helmet: always level 0.
- Also lower the cost of thinking: far traffic updates every fourth step, far people without inverse kinematics.

## 25 Object pooling

`Instantiate` and `Destroy` cost most exactly when the screen is busiest. A pool makes everything while the level loads and lends it out. `ScenePool` wraps Unity's `ObjectPool<T>` and adds filling up front, a peak counter and the debug switch.

**Formulas**

| Wanted | Formula | Example |
|---|---|---|
| Size (`PoolSize`) | `ceil(per second × lifetime) + largest burst` | 60 sparks/s × 2 s + 2 = 122 |
| Along a path (`RowsInWindow`) | `floor((ahead + behind) / spacing) + 1` | posts every 25 m, 603 + 10 m: 25 per side, however long the level is |
| Garbage | `bytes per frame × 60 × 60` | 2 KB per frame = 7 MB per minute |

Then play the busiest level and read `Peak`: that is the final size. `made-while-playing` must be 0.

**Rules**
- **Reset everything the last user changed**: velocity, trail (`TrailRenderer.Clear`), particles, timers, colour, scale, parent, running coroutines, event handlers. That is the `reset` parameter. Most pool bugs are here.
- Position first, then `SetActive(true)`, otherwise a trail or a collision starts at the old spot. `ScenePool.Get` does it in this order.
- Give back exactly once. In test builds Unity throws an error on the second time.
- Whoever holds a reference after giving back holds **somebody else's object**. Set it to null.
- **Coins and obstacles**: "already collected" lives in the level data, never in the pooled object, or a coin collected at 1 km is missing at 2 km.
- One pool per prefab, filled while the loading screen shows. Dispose it with the level.
- Do not pool what is made once, or a handful per minute.
- Pools for lists too: `UnityEngine.Pool.ListPool<T>`.

## 10 Baked light

How the picture gets its bounced light is in [visual-techniques.md](visual-techniques.md); this is the cost side. A live lamp is calculated again for every pixel it touches, every frame, and URP allows few per object (4 in this skeleton). A baked one is a texture lookup, whether there are two lamps or two hundred.

**Which way?**

```
Does it stand still in the scene file?
├─ no, placed while playing ── a building ── ModelOcclusion (shade in the model; not a lightmap, say so)
│                            └ a thing, a person ── light probes
└─ yes
   ├─ dense, round or smaller than about 2 m ── ReceiveGI.LightProbes: no lightmap space, still casts baked shade
   └─ large and flat ── lightmap, texels per metre below

Does the light change?   never ── Baked (lamps)     sun with moving shadows ── Mixed, Baked Indirect
                         flickers, moves, switches ── Realtime, small range, no shadow
```

**Formulas**

| Wanted | Formula | Example |
|---|---|---|
| Texels (`LightmapTexels`) | `area × (texels per metre)²` | 5,000 m² at 10/m: 500,000. **Twice as fine = four times as much** |
| Maps (`LightmapCount`) | `ceil(texels / (size² × fill))`, fill 0.65 | 1 map of 1024 |
| Memory (`Megabytes`) | `width × height × bits / 8 × 4/3` | 1024²: 0.6 MB on phones (ASTC 6x6, 3.56 bits), 1.3 MB on the Mac (BC6H, 8 bits) |
| Sharpest shade that fits | about 2 texels wide | 10/m: 20 cm |

| Surface | Texels per metre |
|---|---|
| Rooms, seen up close | 20-40 |
| Streets, courtyards | 8-15 |
| Distant ground, fields | 0.2-2, with `scaleInLightmap` |

**Rules**
- Order: final buildings → lightmap layout (`Unwrapping.GenerateSecondaryUVSet`, or "Generate Lightmap UVs") → static flags → probes → a quick bake (16-32 samples) → look → the final bake (128+).
- Probes where light **changes**: at lamps, doorways, shade edges, at 0.3, 1.6 and 4 m. Without probes moving things look pasted on.
- `LightBaker.Static` does not set "Batching Static": the SRP batcher already makes such draw calls cheap, and a static batch draws Mesh LOD at full detail.
- **Baking from the command line starts the render pipeline first** (`WakePipeline` in `LightBaker`). Without it Unity uses its old light falloff and lamps come out too bright: 2.65 instead of 0.76 on the ground 3.4 m below a lamp of intensity 9 and range 11 m.
- **Lamps baked, bulbs glowing**: the bulb is a material with `_Emission` above the bloom threshold.
- Day and night or weather changing while playing: do not bake the sun.

## How they affect each other

| Pair | Mind this |
|---|---|
| Culling and pools | `PathStream` keeps only what is around the camera, so culling has less to test |
| Culling and shadows | keep things behind the camera as far as `ShadowReach` |
| Pieces and lightmap | every piece needs its own place in the map; tiny pieces waste space on borders |
| Detail levels and lightmap | light only level 0 from the map; the others from probes |
| Mesh LOD and static batching | never together (audit P2) |
| Pools and lightmap | pooled objects move, so they take probes |
| All and quality tiers | tiers change `lodBias`, `meshLodThreshold`, `detailDensity`; never whether an obstacle or coin is visible |

## Proof

A saving that works changes **numbers, not the picture**, so it needs both:

```
tools/unity.sh cost 5 --scene Street                                       # table: everything on, then without each one
tools/unity.sh compare Captures/fx/24 LevelOfDetail --scene Street --times 3    # expected: (ALMOST) NOTHING CHANGED
tools/unity.sh audit Street                                                # P1 P2 P3 L5
```

- For 23, 24 and 25 `(ALMOST) NOTHING CHANGED` is the **good** result, the opposite of the visual techniques.
- Draw calls, triangles and memory belong to the scene and hold for a phone. Milliseconds belong to the device.
- "10 off" shows live lamps only if the scene has them, as in the street example; elsewhere it only takes away the lightmap.
- The switches: 23 off gives the camera a culling matrix that holds everything, 24 off sets `lodBias` 1000 and `meshLodThreshold` 0, 25 off creates and destroys.
- **The box that "holds everything" reaches both ways**: `Matrix4x4.Ortho(-s, s, -s, s, -s, s)`, near **negative**. The matrix has no rotation, so a positive near plane (0.01) keeps only one side of the world along Z, whichever way the camera looks. It is centred on the world origin (`GraphicsDirector`, the level within `s` of it) or on the camera (`* Matrix4x4.Translate(-eye)`, set every frame). Give back with `ResetCullingMatrix()`. Test it: points far along ±X, ±Y and ±Z all land inside -1..1 after `cullingMatrix.MultiplyPoint`, and draw calls with 23 off are never fewer than with it on.

**Measured** on 31 December 2026 in the street scene (150 statues of 20,480 triangles, 20 baked lamps, 60 sparks per second), 2340 x 1080, High, Apple M2 Pro:

| | Draw calls | Triangles | Created in 4 s | Average | Slowest 1 % |
|---|---|---|---|---|---|
| everything on | 618 | 856,000 | 0 | 1.71 ms | 2.60 ms |
| without 23 culling | 868 | 1,283,000 | 0 | 1.72 ms | 2.92 ms |
| without 24 detail levels | 616 | **5,894,000** | 0 | 2.12 ms | 3.40 ms |
| without 25 pool | 617 | 856,000 | **240** | 1.71 ms | 2.70 ms |
| without 10, 20 live lamps instead | 617 | 856,000 | 0 | 1.83 ms | 2.81 ms |

- The picture changed 0.5 % or less without 23, 24 or 25, and 2.1 % with live lamps (no bounced light).
- The milliseconds hardly differ because this Mac is far too fast for the scene. They prove **nothing about a phone**, where nothing has been measured yet; the counts are the evidence.
- An LODGroup set to 30 m changed at 42.0 m with `lodBias` 1.4, as calculated.
- The four together are still 618 draw calls, above the 125-175 of the gliding game: 150 separate statues, their shadows and 120 sparks. Culling and detail levels do not merge anything; many small equal things belong in one mesh per piece, a ParticleSystem or `RenderMeshInstanced`.

## Problems and causes

| Symptom | Cause | Solution |
|---|---|---|
| Object vanishes at the edge of the screen | bounds too small: vertices moved in code or in the shader | `RecalculateBounds()`, or enlarge `mesh.bounds` |
| Shadow pops in or out | its object was hidden or given back too early | `behind` = `ShadowReach` + object size |
| Turning the camera away does not make it faster | one mesh or one merged object covers everything | pieces |
| With 23 off things vanish, or draw calls go **down** | the culling box has a positive near plane and keeps one side only | `Ortho(..., -s, s)` |
| A line of light or shade across the road at every piece | normals recalculated piece by piece | normals of the whole stretch, then cut |
| Mesh LOD does nothing | the object is batching static, or drawn instanced | clear the flag |
| A tier with low `lodBias` still draws full scans | Mesh LOD ignores `lodBias` | `meshLodThreshold` |
| Coins appear later on Low | a LODGroup hides them, and `lodBias` moves that distance | last level `PositiveInfinity` |
| Model changes with a pop | switch too close, or the shader has no `LOD_FADE_CROSSFADE` | `DistanceForError`, add the keyword to every pass |
| Trail from the old spot to the new one | trail not cleared, or activated before it was moved | `reset`, `ScenePool.Get` |
| "Trying to release an object that has already been released" | given back twice, often by a timer and a hit | one owner per object |
| Pool grows and grows | something is never given back | compare `Used` with what is on screen |
| Baked lamps much brighter than live ones | baked in batch mode before the pipeline existed | `LightBaker.WakePipeline` |
| Lightmap blotchy | too few samples, or texels too coarse | 128+ samples; texels per metre |
| Bake takes very long | huge plain ground at full resolution | `scaleInLightmap` 0.02-0.2 |
| Moving things are too dark or too bright beside baked walls | no probes there | probes around the lamps |
| 1-2 KB of garbage per frame out of nowhere | `Environment.GetCommandLineArgs()` or `OnGUI` every frame; both were in this skeleton | read once; `useGUILayout = false` |

## Code map

| Need | File |
|---|---|
| All formulas | `Core/DrawMath.cs`, tests in `DrawMathTests.cs` |
| Pool | `Gameplay/ScenePool.cs` |
| Repeating things along a path | `Gameplay/PathStream.cs` |
| LODGroup in metres | `Gameplay/Detail.cs` |
| Road in pieces | `BuildGreybox` in `Gameplay/GameDirector.cs` |
| Tiers | `lodBias`, `meshLodThreshold`, `detailDensity` in `Core/EffectSettings.cs` |
| Counting | `Gameplay/RenderLoad.cs`, `tools/unity.sh cost` |
| Checks P1-P3 | `Gameplay/DrawFacts.cs`, `Levels` and `LevelPicture` in `Editor/MathAudit.cs` |
| Baking | `examples/techniques/Editor/LightBaker.cs`, `ModelOcclusion.cs` |
| All four in one scene | `examples/performance/` (how to run it: examples/MAP.md) |
| Older, in a finished game | `CullBeyond` in `examples/road/Gameplay/World/MeshBuffer.cs`; levels from Blender in `examples/motorbike/Editor/AssetBaker.cs` |

## Sources

Read on 31 December 2026, for Unity 6000.3. When something here disagrees with a newer version, the manual counts.

- [Occlusion and frustum culling](https://docs.unity3d.com/6000.3/Documentation/Manual/OcclusionCulling.html), [CullingGroup](https://docs.unity3d.com/6000.3/Documentation/Manual/CullingGroupAPI.html), [Camera.cullingMatrix](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Camera-cullingMatrix.html), [Camera.layerCullDistances](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Camera-layerCullDistances.html)
- [Level of detail](https://docs.unity3d.com/6000.3/Documentation/Manual/LevelOfDetail.html), [Mesh LOD and its limits](https://docs.unity3d.com/6000.3/Documentation/Manual/lod/mesh-lod-introduction.html), [how Mesh LOD is generated](https://docs.unity3d.com/6000.3/Documentation/Manual/lod/mesh-lod-generator.html), [LODGroup](https://docs.unity3d.com/6000.3/Documentation/Manual/class-LODGroup.html), [lodBias](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/QualitySettings-lodBias.html)
- [Object pooling](https://docs.unity3d.com/6000.3/Documentation/Manual/performance-reusable-code.html), [ObjectPool&lt;T&gt;](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Pool.ObjectPool_1.html)
- [Lightmap formats and bits per pixel](https://docs.unity3d.com/6000.3/Documentation/Manual/Lightmaps-TechnicalInformation.html), [lightmap UVs](https://docs.unity3d.com/6000.3/Documentation/Manual/LightingGiUvs-GeneratingLightmappingUVs.html), [lighting modes](https://docs.unity3d.com/6000.3/Documentation/Manual/lighting-mode.html)
- [SRP Batcher](https://docs.unity3d.com/6000.3/Documentation/Manual/SRPBatcher.html), [GPU Resident Drawer](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/gpu-resident-drawer.html) (not on OpenGL ES, which this skill uses first on Android), [rendering counters](https://docs.unity3d.com/6000.3/Documentation/Manual/ProfilerRendering.html)

The 16 pixels per triangle, 70 % per level, 1 KB per frame, piece lengths and texels per metre are working values of this skill, not numbers from Unity.
