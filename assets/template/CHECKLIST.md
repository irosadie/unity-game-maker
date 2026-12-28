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
