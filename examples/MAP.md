# Examples bundled with the skill

Code and scripts that have been used for real, and PRD references, copied and cleaned so this skill does not depend on any project folder. Class and shader names carry the neutral prefix `Example`.

**How to use:** look up what you need in the code maps in `references/`, open just that file, then take the part that fits into the new project and replace `Example` with its namespace. Do not read a whole folder at once (over 40 thousand lines), do not copy a whole folder into a game, and do not change anything here while making a game.

| Folder | Contents | Its map |
|---|---|---|
| `gliding/` | casual forward-moving game: motion, path, obstacles, water, plants, effects, sound, screens, saves, characters from formulas | gameplay.md, visual.md |
| `simulator/` | serious driving: engine, clutch, parking, traffic, mirrors, instructor | vehicles.md |
| `road/` | relaxed driving: easy mode, police, weather, rice fields, garage, daily quests, MVVM + UI Toolkit, online | road-driving.md, rules-and-screens.md |
| `motorbike/` | motorbike on a branching map: GPS, orders, random events, bot, balance simulation | motorbike-and-city.md |
| `techniques/` | reflections, fire from pictures, projected mural, backdrops, HDRI sky, light baking, shade baked into models placed while playing, and one courtyard that uses them all | visual-techniques.md |
| `performance/` | a street of 150 dense statues, lamp posts, sparks and baked lamps that uses culling, both kinds of detail levels, a pool and a lightmap, and swaps the baked lamps for live ones to compare | performance.md |
| `scenery/` | a lighthouse cove built from code: noise island with ledges, turned tower, instanced grass with wind, water, sunbeams and lamp beam, glow; parts can be left out for before/after pictures | scenery.md |
| `blender/vehicles/` | arranging, simplifying and baking models of cars, cabins, people and the HUD | 3d-models.md |
| `blender/world/` | cars, buildings, nature and people; `kit.py` is the library, `fetch.py` downloads from Poly Haven | visual.md |
| `audio/` | music and sound effects from formulas; start at `make.py` | SKILL.md stage 5 |
| `prd/` | a fill-in PRD reference, standard features and an online design; no game ideas | prd.md |

## Good to know

- Each C# folder compiles as one unit in Unity 6000.3, and all its shaders import cleanly. That does not mean it can be played right away: scenes, prefabs, models, textures, sounds and fonts are not included.
- Packages beyond the skeleton: `motorbike/Editor/AssetBaker*.cs` uses glTFast (`com.unity.cloud.gltfast`) and UnityMeshSimplifier (MIT).
- `gliding/Gameplay/Resources/ExampleTargetRing.shader` includes `Assets/Example/World/Shaders/ExampleWorld.hlsl` by full path; adjust it after moving. `Sculpt.cs` also writes its results to `Assets/Example/Characters/`.
- `techniques/` builds on the skeleton (`Core/Effects.cs`, `GraphicsDirector`, `Surface.shader`), so it needs a project made with `create_project.sh`. To see it: copy the folder to `Assets/Game/Techniques`, replace `Example`, run `python3 make_assets.py Assets/Game/Courtyard`, `tools/unity.sh setup`, `tools/unity.sh method Example.Techniques.EditorTools.CourtyardBuilder.Build`, `tools/unity.sh mac`, `tools/unity.sh shot Captures/yard --scene Courtyard --times 1,3.5,6.5,9.5`.
- `performance/` also builds on the skeleton and needs `techniques/Editor/LightBaker.cs`. To see it: copy both to `Assets/Game/`, replace `Example`, `tools/unity.sh method Example.Performance.EditorTools.StreetBuilder.Build`, `tools/unity.sh mac`, `tools/unity.sh cost 5 --scene Street`.
- `scenery/` builds on the skeleton. To see it: copy it to `Assets/Game/Scenery`, replace `Example`, `tools/unity.sh method Example.Scenery.EditorTools.CoveBuilder.Build`, `tools/unity.sh mac`, `tools/unity.sh shot Captures/cove --scene Cove --times 3`.
- The `blender/vehicles/` scripts read the project folder from the `PROJECT` variable (default: the current folder). Keys such as `open_blend("538a771b")` point to BlenderKit models that are not included; use them as an example of the steps, not to run as they are. The `blender/world/` scripts assume they sit one level below the project folder.
- Server addresses, application IDs and product IDs here are samples. Keys and secrets have never been in this folder; do not add any.
- The original character models are not included. `gliding/Characters/Editor/ExampleCharacter.cs` shows how to make one: a simple round creature with five bones. Animating it needs the bone names that `HeroView.Motion.cs` asks for.
- The localization tables (`gliding/UI/Str.cs`, `road/Domain/Localization/Strings.cs`, the `...Id` fields in the mission JSON) hold Indonesian text on purpose: they show how the two languages work. The road tests that run in Indonesian check that text.

## Updating

When a new game produces a better way that the user has approved, offer to replace the file here. Clean out project names, folder paths and IDs first, then make sure it still compiles. Replace the old one; do not keep two versions.
