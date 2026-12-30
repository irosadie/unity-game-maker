# Gameplay, architecture and tests

Contents: [Structure](#module-structure) · [Simulation](#pure-simulation) · [Turn assist](#turn-assist) · [Levels](#levels-from-data) · [Obstacles and coins](#placing-obstacles-and-coins) · [Camera](#camera) · [Tests](#tests) · [Splitting the work](#splitting-the-work) · [Example code map](#example-code-map)

## Module structure

One scene; everything is built at runtime from data. The reason: all of it can be made, tested and captured from the command line without opening the Editor, and there is no big scene to break when merging.

| Assembly | Contents | Depends on |
|---|---|---|
| Core | simulation, level data, events, contracts between modules | - |
| Gameplay | game flow, input, camera, coins, recorder | Core |
| Characters / World / Feedback | characters, world, sound and effects | Core |
| Meta | saves, economy, languages, ads/store | Core |
| UI | all screens | Core, Meta |

- Modules register with `Modules` through `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` and talk through `GameEvents`. Provide a simple stand-in when a module does not exist yet, so the game always runs.
- Clear every static variable in `SubsystemRegistration`; otherwise leftovers of the previous session carry over in the Editor.
- Shaders and materials loaded by name must sit in a `Resources` folder, or they vanish in the build even though they show in the Editor.
- For games with many screens and cross-platform plans, the user prefers a pure Domain + MVVM: see the Architecture section in [rules-and-screens.md](rules-and-screens.md).
- Units are metres and seconds, +Z towards the destination. Comments, symbol names and file names are in English.

## Pure simulation

Formulas for jumps, bends, braking and smoothing are in [math.md](math.md); the functions are ready in `Core/Formulas.cs`.

`Motor` knows no GameObject and advances in fixed steps of 1/120 second. The gains are large:
- thousands of seconds of play can be tested in a few seconds,
- the path can be predicted (to place coins on the jump arc that is really travelled),
- the autopilot plays any level for tests, captures and video.

All feel numbers live in the `Tuning` ScriptableObject. The tuned values of the gliding example are in `examples/gliding/Settings/GlideTuning.asset`; the most important: turning 68 degrees/s, steering response 9, gravity 14, dive angle 48, upswing 42, jump ramp push 15, wave jump 6.5.

Give input some timing slack (about 0.15 seconds) and remember a jump pressed slightly too early (0.3 seconds). The player feels "skilled", not "late".

A map with branching roads does not use the one-way `Route` but `Core/RoadGraph.cs` (nearest place, lanes, fastest route, closed roads). How to use it is in [motorbike-and-city.md](motorbike-and-city.md).

## Turn assist

The path is followed with a feed-forward rotation: `(path heading at z+3 - heading at z-1) / 4 * speed * cos(yaw)`, added to the player's steering. `cos(yaw)` is there because the bend is measured per metre of z; without it the player is thrown further out on a skewed path. This is why bends flow and the player only picks a lane. When untouched, add gentle straightening. Limit the heading difference to about 35-55 degrees so the player cannot turn around. All object positions are computed **relative to the centre line**, otherwise distances fall apart in bends. Already in the skeleton's `Motor.cs`.

## Levels from data

One JSON per level: path segments (calm, river, waterfall, lake) with length, width, bend, waves, drop; then important points (target, landmark, collectibles) in `z` and `offset` -1..1 relative to the width. The path shape is computed deterministically from the data and `seed`, so physics, drawing and tests see the same path.

Lengthening all levels at once is done at load time (`MissionStretch.cs`), not by rewriting 30 files. When you do, **count targets change along** (coins x3, landings x2), and the `z` positions in the JSON no longer equal the positions in the game. Compute the real position before capturing.

## Placing obstacles and coins

The planner's order (`CoursePlanner`): portals on the autopilot's path, jump ramps, cable balls, then water obstacles. The rules:
- no obstacle within 45 m of an important point, 25-45 m of portals and ramps, or at the lip and foot of a waterfall;
- never block the coin trail;
- jump ramps are placed without caring whether the autopilot is flying. They once followed the autopilot and the first ramp only appeared at 3.4 km;
- the ramp's trigger box is made tall (about 4 m) so a player who is bouncing still triggers it.

Reward coins (`RewardGem.cs`): put the `Motor` 2 m before a ramp or portal, run it forward, and scatter coins on its path. When the trigger succeeds, that group is marked and pulled in automatically as the player gets close.

Coins, obstacles and effects that come and go are taken from a pool, and decoration along the path from a `PathStream`: [performance.md](performance.md).

## Camera

Follow distance 7 m, field of view 60 widening to 75 at top speed, at most 8 degrees of bank, and a "Reduced motion" option that turns both off. When leaves or objects cover the character at the edge, **move the objects back**, do not clamp the camera: clamping once pushed the character off screen.

## Tests

Tests apply to all levels, so a new level is checked automatically. The most useful ones:

| Test | Catches |
|---|---|
| The autopilot finishes every level within a reasonable time range | impossible or overlong levels |
| An untouched player stays within 75 % of the path width | broken turn assist |
| A dodging player survives (at most 3 hits) | unfair obstacles |
| Extra goals can be reached by a skilled player, and are not reached by a passive one | impossible or too easy goals |
| Every ramp and portal has at least 9 coins | empty rewards |
| Average rewards per world match the economy plan | a drifting economy |
| Open lanes really are free of decorations | a blocked player |
| A corrupt save can be restored from the backup | lost progress |
| Simulation of thousands of sessions (Python or a test): session length and the balance of weak, average and skilled players | overlong sessions, a dead-end economy |

Tests run side by side: EditMode in the main project, PlayMode in a copy of it (`cp -c -R`, then `rsync` the `Assets`, `Packages` and `ProjectSettings` folders before every run). Android and Windows builds can run at the same time in the same two copies.

If a test fails because of a new decision by the user (for example levels becoming 3x longer), change the test's limit and mention it in the report. If it fails for any other reason, fix the game.

A copy for parallel runs: first `cp -c -R project copy`, afterwards `rsync -a --delete --exclude Library --exclude Temp --exclude Builds --exclude Logs project/ copy/`. Delete old test result files before running; if the code fails to compile, yesterday's results read as a pass.

PlayMode is for things that only exist in a scene: wheel physics, on-screen buttons, scene order. An automatic driver fills the same input interface as the player. A sample of some 40 tests is in `examples/road/Tests/PlayMode/PrototypeDriveTests.cs`.

## Splitting the work

Only when the user asks for parallel agents. First write Core and the contracts between modules until it runs with simple stand-ins, then split by module: Characters, World, Meta+UI, Sound+Effects, Levels. Each agent works in **its own copy of the project** (`cp -c -R` on a Mac takes almost no extra space) because one project cannot be opened by two Unity instances. You are the one who merges, runs the tests and captures the merged result.

## Example code map

In `examples/gliding/`:

| Need | File |
|---|---|
| Full motion: surfing, flying, boost, collisions, lives | `Core/GlideMotor.cs`, `Core/GlideTuning.cs` |
| Path shape, lengthening levels | `Core/RouteProfile.cs`, `Core/MissionStretch.cs` |
| Obstacles, ramps, portals, reward coins | `Core/Course.cs`, `Core/RewardGem.cs`, `Gameplay/CourseView.cs`, `Gameplay/PickupField.cs` |
| Autopilot, ordinary coins | `Core/RoutePilot.cs` |
| One thumb for holding and sliding | `Core/GestureReader.cs` |
| Stars and bump after a hit | `Characters/HeroView.Bonk.cs` |
| Characters from formulas (SDF) without external assets | `Core/Art/SdfMesher.cs`, `Characters/Editor/Sculpt.cs`, short example `Characters/Editor/ExampleCharacter.cs` |
| Safe saves, economy, ads/store that are safe for release | `Meta/SaveStore.cs`, `Meta/Economy.cs`, `Meta/Monetization.cs` |
| Screens and UI components, two languages | `UI/Kit.cs`, `UI/Widgets.cs`, `UI/Str.cs`, `UI/Screens/` |
| Sound, layered music, effects | `Feedback/`, and what makes them `examples/audio/` |
| Level content tests | `Tests/EditMode/MissionSim.cs`, `MissionAudit.cs`, sample levels `Core/Resources/Missions/` |
