# Visual checklist

States: **not started**, **done**, **proven**. "Proven" only with evidence in the same row: a picture you opened and judged, a video, or a measured number. Rows this game does not use: "not used", with the reason.

Take the evidence with `tools/unity.sh compare Captures/fx/NUMBER NUMBER --times 1` (off | on | difference).

"Audit" holds the codes from `tools/unity.sh audit` that must be OK before a row is proven.

| # | Technique | Where in this game | Audit | State | Evidence |
|---|---|---|---|---|---|
| 1 | Photo texture | | M1 K6 | not started | |
| 2 | Normal map | | M2 | not started | |
| 3 | Roughness map | | M3 M4 | not started | |
| 4 | Translucency | | M5 | not started | |
| 5 | Alpha cutout | | M6 | not started | |
| 6 | Camera projection | | M7 | not started | |
| 7 | HDRI | | L1 | not started | |
| 8 | Sky dome | | L2 | not started | |
| 9 | Shadow map, soft edge | | L3 L4 | not started | |
| 10 | Light baking | | L5 | not started | |
| 11 | Ambient occlusion | | L6 | not started | |
| 12 | Screen space reflection | | L7 | not started | |
| 13 | Planar reflection | | L8 | not started | |
| 14 | Skeletal animation | | G1 G2 | not started | |
| 15 | Particles | | G3 | not started | |
| 16 | Sprite animation | | G4 | not started | |
| 17 | Parallax | | G5 | not started | |
| 18 | Depth of field | | K1 | not started | |
| 19 | Motion blur | | K2 | not started | |
| 20 | Bloom | | K3 K5 | not started | |
| 21 | Color grade | | K4 | not started | |
| 22 | Texture mapping | | M1 | not started | |

## Drawing less

These must not change the picture, so the evidence is a number: a row from `tools/unity.sh cost`, or "no difference" from `compare`.

| # | Technique | Where in this game | Audit | State | Evidence |
|---|---|---|---|---|---|
| 23 | Frustum culling: long things in pieces, right bounds, far plane at the end of the fog | | P1 | not started | |
| 24 | Level of detail: Mesh LOD or LODGroup for everything dense and repeated | | P2 | not started | |
| 25 | Object pooling: nothing created while playing | | P3 | not started | |
| 10 | Baked light: lamps that never change exist only in the lightmap | | L5 | not started | |

## Scenery

No number: these have no switch in the panel. Evidence is two pictures from the same camera, without and with (the skill's `references/scenery.md`, "Proof"). Rows this game does not use: "not used", with the reason.

| # | Technique | Where in this game | State | Evidence |
|---|---|---|---|---|
| S1 | Noise displacement: ground and distant rock (near rock stays a scan) | | not started | |
| S2 | Models made by code | | not started | |
| S3 | Instanced foliage with wind, thinned by tier | | not started | |
| S4 | Water: depth colour, ripples, sky at grazing angles, foam | | not started | |
| S5 | Light shafts and lamp beams | | not started | |
| S6 | Glowing surfaces: emission above the bloom threshold | | not started | |

## The game itself

| Check | State | Evidence |
|---|---|---|
| Playable from start to finish | not started | |
| No errors in the log | not started | |
| Maths audit without WRONG (G6 smoothing and G7 30 against 120 fps included) | not started | |
| Low, Medium, High, XHigh all captured, Auto is the default | not started | |
| Every asset in SOURCES.md with its license | not started | |

## Frame times

Measured only, with the device. `tools/unity.sh measure` on the Mac, the debug panel on a phone.

| Date | Device | Tier | Average fps | Slowest 1 % (ms) |
|---|---|---|---|---|
