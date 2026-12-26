# 3D asset catalogue

Downloaded on 26 December 2026 to `ArtSource/` (±530 MB). Already imported and used in the Unity project. The processed results are rebuilt with `Example.EditorTools.AssetBaker.BakeAll`.
The format is GLB/glTF, so Unity needs the `com.unity.cloud.gltfast` package.


## Already downloaded

| Source | Contents | License |
|---|---|---|
| [Asia 3D Assets](https://github.com/PandhuWibowo/asia-3d-assets) | 3 motorbikes, minibus, bus, pickup, MPV, pedicab, delivery rider (rigged), helmet, delivery bag, passengers, food stall, shophouse, house, joglo pavilion, mosque, gas station, minimarket, guard post, trees, rice field | CC BY 4.0, credit required |
| [Poly Haven](https://polyhaven.com) | Street props (power poles, lamps, barriers, plastic chairs, jerrycans, tires), asphalt/concrete/roof tile/zinc/dirt textures, 4 HDRI skies | CC0 |

## Use on Android

PRD target for low-end phones: 150 thousand triangles on screen.

| Asset | LOD0 | LOD1 | LOD2 | Use for |
|---|---|---|---|---|
| Underbone motorbike | 71,810 | 25,042 | 8,556 | Player LOD1, traffic LOD2 |
| Maxi scooter | ±100,000 | ±35,000 | ±12,000 | Player LOD1, garage LOD0 |
| MPV | 199,882 | 69,565 | 23,840 | LOD2 only |
| Minibus | 32,460 | 14,002 | 3,168 | LOD1 near, LOD2 far |
| Bus | ±50,000 | ±29,000 | ±4,100 | LOD2 |
| Delivery rider | 30,032 | - | - | Player. Passengers need simplifying |
| Buildings | 400 to 40,000 | yes | yes | Safe |

**Avoid or simplify:** `modular_electricity_poles` (200 thousand, take single parts), `modular_chainlink_fence` (89 thousand),
`fire_hydrant` (86 thousand), `potted_plant_02` (70 thousand), `concrete_road_barrier` (61 thousand, use the `_02` version).
Two Poly Haven trees (2 to 4 million triangles) have been deleted.

## To do before use

Numbers 1 and 2 are done. Number 3 needs another check before a store release.

1. Change the colour of the jacket, helmet and bag. They were green originally, while the PRD avoids the colours of real ride-hailing brands.
2. Check the texture sizes inside the GLBs, compress with ASTC.
3. Check the shape of the MPV and the maxi scooter. They carry no logo, but must not look too much like a real product.
4. Keep a copy of the assets. The Asia 3D Assets repo was only created on 25 December 2026 by one person, so its origin is not proven yet.

## Still missing

| Need | Candidate | Notes |
|---|---|---|
| Ordinary passenger cars for traffic | [Generic passenger car pack](https://sketchfab.com/3d-models/none-20f9af9b8a404d5cb022ac6fe87f21f5), CC BY, ±69 thousand | Manual download, needs a Sketchfab login |
| Catfish food stall | [Warung Pecel Lele](https://sketchfab.com/3d-models/none-4cec6999c88e4977b3d95965283ff3b4), CC BY, ±50 thousand | Manual download |
| Food cart | [Gerobak Lumpia](https://sketchfab.com/3d-models/none-bca4551289cb456dbf2de4ed91e4acfc), CC BY, ±11 thousand | Manual download |
| Engine, rain and horn sounds | No asset needed | Made in code in `Sfx.cs` |
| Roads, hills, rainstorm | No asset needed | Made in Unity from splines and shaders |

## Paid, not recommended yet

| Asset | Price | Reason |
|---|---|---|
| [India City Kit](https://assetstore-fallback.unity.com/packages/3d/environments/urban/india-city-kit-modular-street-environment-people-motorbikes-389988) | $79.99 | 1.9 GB, Indian look, the page says "Created with AI" |
| [TFS Traffic Cars Pack #01](https://assetstore.unity.com/packages/3d/vehicles/tfs-traffic-cars-pack-01-290136) | $8.50 | Its keyword is "lowpoly", wrong for a realistic style |
| [Motorbikes Pack](https://assetstore.unity.com/packages/3d/vehicles/land/motorbikes-pack-87150) | $40 | Low-poly, last updated in 2017 |
