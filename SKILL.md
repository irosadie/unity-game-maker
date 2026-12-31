---
name: unity-game-maker
description: Builds Unity 6 mobile games from zero to upload-ready (PRD, project skeleton, motion, levels, HD visuals, CC0 assets, effects, tests, automatic screenshots, emulator/phone, APK/AAB, promo video, Play Store release) with a tested workflow and formulas. Use whenever the user asks to make, build, extend, polish, capture or ship a Unity mobile game, even when this skill is not named, including in Indonesian ("bikin game", "buatkan game", "buatkan PRD game", "pakai unity"); satisfying/casual/runner/surfing/gliding ("meluncur") games; car, motorbike, ojek, truck, racing, parking, driving ("mengemudi") or simulator games; open maps; a prototype from a screenshot or an ad; or asks to add levels, obstacles ("rintangan"), boost, coins ("koin"), water, camera, effects, HUD, physics or Blender 3D models, fix models with holes or stray fragments ("bolong", "serpihan"), build an APK, run a game on an emulator, record gameplay for promotion, or prepare a release.
---

# Unity Game Maker

A workflow for making Unity mobile games entirely from the command line: casual, driving, road and motorbike genres. Its standards come from many revision rounds on real builds. **Treat those revisions as the starting standard for the next game**, not something to rediscover.

## Start here

1. Read [references/final-decisions.md](references/final-decisions.md). It holds the user's final decisions and their numbers. Apply them from the first version so the user never has to ask for the same thing twice. A new request in this conversation always wins over that file.
2. Work out where the job stands, then enter the matching stage. Not every request starts at stage 1.

| Request | Start at |
|---|---|
| "Make a game / PRD ..." | Stage 1 |
| A PRD or concept already exists, "build it" | Stage 2 |
| The game exists, a feature or revision is wanted | Revision rounds (below) |
| Driving simulator: clutch, parking, learning | The matching stage, plus [references/vehicles.md](references/vehicles.md) |
| Relaxed car, truck or motorbike game on a road: deliveries, racing the clock, police | The matching stage, plus [references/road-driving.md](references/road-driving.md) |
| Motorbike or ojek game, free branching map with GPS, orders, fixed-length sessions | The matching stage, plus [references/motorbike-and-city.md](references/motorbike-and-city.md) |
| Better graphics, "more detail", reflections, wet floors, light, bloom, blur, quality settings | [references/visual-techniques.md](references/visual-techniques.md) |
| A place that looks like a film shot: rock and ground shapes, buildings from code, grass, water, sunbeams, lighthouse beam, glowing lamps | [references/scenery.md](references/scenery.md) |
| Lighter, "lag", "patah-patah", "berat", frustum culling, LOD, object pooling, baked lighting, draw calls | [references/performance.md](references/performance.md) |
| Coins, garage, achievements, HUD, menus, languages, rules that collide | [references/rules-and-screens.md](references/rules-and-screens.md) |
| "Add detail", "check for fragments", broken models or models with holes | [references/3d-models.md](references/3d-models.md) |
| "Check the maths", "audit", "cek hitungan", "sudah benar belum nilainya" | [references/math-audit.md](references/math-audit.md): check only, report, wait for approval |
| "Open it in the emulator", "try it on a phone" | [references/devices.md](references/devices.md) |
| "Ready to upload", "record a promo", "commit" | [references/release.md](references/release.md) |

Read a reference file only when its stage arrives:

| File | Contents |
|---|---|
| [final-decisions.md](references/final-decisions.md) | The user's standards: feel, levels, visuals, effects, way of working |
| [prd.md](references/prd.md) | PRD outline and how to read reference screenshots |
| [gameplay.md](references/gameplay.md) | Architecture, simulation, levels, obstacles, rewards, autopilot, tests |
| [math.md](references/math.md) | Formulas for motion, jumps, paths, braking, input, camera, shadows, randomness and balance, and how to check them. Read before writing or tuning motion |
| [math-audit.md](references/math-audit.md) | 32 graphics checks written as code: what each value should be, how it is measured, conventions, the report. Read before running or reporting an audit |
| [vehicles.md](references/vehicles.md) | Engine, clutch, tires, parking, traffic, mirrors, physics tests |
| [road-driving.md](references/road-driving.md) | Button steering that feels right, easy mode, traffic without clipping, lights, police, weather, hills, minimap, tests |
| [motorbike-and-city.md](references/motorbike-and-city.md) | Motorbike motion, rider feet and hands, drone and eye cameras, road network, GPS, hilly ground, branching traffic, sessions that fit the clock, random events, bot |
| [rules-and-screens.md](references/rules-and-screens.md) | Rules that meet, chances, economy, achievements, saves, HUD, two languages, online, MVVM |
| [3d-models.md](references/3d-models.md) | Blender to Unity, finding holes and fragments, glass, a HUD from 3D, licenses |
| [visual.md](references/visual.md) | Worlds, water, waterfalls, CC0 assets, camera effects, colour, draw budget |
| [visual-techniques.md](references/visual-techniques.md) | 22 visual techniques in Unity 6 URP with cost and tier, the plan table, the nearest replacement for what Android cannot do, Low to XHigh and Auto, before/after proof, asset detail |
| [scenery.md](references/scenery.md) | Noise ground and rock, models from code, instanced grass with wind, water, light shafts without volumetric light, glow. Flow, formulas, proof, problems |
| [performance.md](references/performance.md) | Drawing less: frustum culling, level of detail, object pools, baked light. When to use which, the formulas, proof with `tools/unity.sh cost`, problems and causes |
| [devices.md](references/devices.md) | Emulator, phones, measuring smoothness |
| [release.md](references/release.md) | Git, APK checks, AAB, Play Store, promo video |
| [pitfalls.md](references/pitfalls.md) | Problems that really happened and their real causes. Read when something looks strange |

**Example code.** It ships inside this skill in `examples/` (map: [examples/MAP.md](examples/MAP.md)), so no other project folder is needed. Take and adapt the parts that fit instead of writing from scratch; open only the files named in the code maps in references. `examples/gliding` for casual games, worlds, water and effects; `examples/simulator` for vehicles and a 3D HUD; `examples/road` for relaxed driving, realistic worlds, MVVM with UI Toolkit, garage and achievements; `examples/motorbike` for open maps and orders; `examples/techniques` for reflections, fire, projected murals, HDRI sky and baked light; `examples/scenery` for noise ground, turned models, grass, water, light beams and glow in one lighthouse cove; `examples/performance` for culling, detail levels, pools and baked lamps in one measurable street; `examples/blender`, `examples/audio` and `examples/prd` for model scripts, sound and PRD references. Replace the `Example` prefix with the project's namespace. The placeholder names and themes in the examples are not carried into a new game: what carries over is the quality and the way of working.

## Stages

### 1. Concept and PRD
Understand the reference (screenshot, ad, game title), then write `PRD.md` following prd.md. Separate what the picture shows from what you are guessing. Copy the feel, not the assets, characters, names or logos.

If the user only asked for a PRD, stop here and list the open decisions. If the user asked for the game, carry on without waiting for approval on anything that has a sensible answer; name your choices in the report.

**One exception: the technique plan.** Before the first line of code, show the table from [visual-techniques.md](references/visual-techniques.md) (technique, engine feature, cost, tier, risk; what URP or Android does not support, with the nearest replacement already chosen from its Android table) and wait for approval. Send it together with the PRD so the user is stopped only once. Skip the wait when the user says to go straight on.

### 2. A skeleton that runs
```
~/.agents/skills/unity-game-maker/scripts/create_project.sh FOLDER Namespace "Game Title" com.name.game [portrait|landscape]
cd FOLDER && tools/unity.sh setup && tools/unity.sh test && tools/unity.sh mac && tools/unity.sh shot Captures/first --times 1,4,8
```
The result is a grey-box game that is already playable: a winding path, turn assist, boost, autopilot, tests and a recorder. The recorder and autopilot exist from day one because every later check depends on them; without them you are guessing at what the screen looks like. This skeleton suits games that move forward. For other genres keep the module split, `tools/`, `Editor/` and `CaptureTool`, and replace `Motor`, `Level` and `Autopilot`.

**Everything is named in English**: folders, code, comments, assets, scenes, materials, object names, commit messages. Only what the player reads is in two languages.

The skeleton already has the quality tiers (Auto by default), a debug panel (F1) with a switch per technique, `CHECKLIST.md`, and the ways to draw less (`ScenePool`, `PathStream`, `Detail`, `DrawMath`): a path built in pieces, and objects along it taken from a pool. Fill the checklist in as the work goes; "proven" needs evidence.

The application ID cannot change after the first Play Store upload. Propose one and tell the user so.

### 3. Feel
Work on motion, camera, boost and obstacles with grey boxes until it feels good and the autopilot can finish every level. The grey boxes are for your own checks; do not hand them to the user to judge, because what they will judge is the look. See gameplay.md. **Calculate first, tune second:** derive numbers from the feel you want using math.md, use the functions in `Core/Formulas.cs`, and check the balance table every time a number changes. Good graphics do not rescue boring motion; the user's very first criticism was about exactly this.

### 4. Content and world
Levels from JSON data, worlds from code plus CC0 assets. See visual.md and visual-techniques.md. **Culling, detail levels, pools and baked light are part of building the world, not a repair at the end** (performance.md, "The flow"). Order: base light, shapes and materials, bounced light and reflections, motion and living scenery, camera and colour, optimisation (visual-techniques.md, "Order of work"); the next step waits until the current one has no errors. One world first, until it is good, and only then more.

### 5. Satisfaction
Every important event (jump, land, collect a coin, boost, crash, finish) has a picture, a sound and a vibration. The table is in prd.md. Sounds and music come from your own scripts, so they are free of licenses: examples in `examples/audio/`.

### 6. Screens, saves, economy
HUD, level map, results, fail, pause, settings (graphics quality: Auto, Low, Medium, High, XHigh), two languages (Indonesian and English). Saves are written safely (temporary file then rename, plus a backup). Fake ads and a fake store are compiled into development builds only; in release builds their buttons are gone until a real SDK is installed.

### 7. Devices, then release
A windowed emulator to confirm it runs, a real phone to judge smoothness (the user does not own an Android phone yet; the options are in devices.md). See devices.md and release.md.

## Revision rounds

Most of a project's life happens here. The proven pattern:

1. **Catch the intent.** The user's messages are short and casual, often with a picture carrying an arrow or a red box. Open the picture and find the marked object. When they name another game ("like the coins in Sonic"), follow exactly how that game works. If a request has two readings with very different outcomes, ask one sentence; otherwise just do it.
2. **Look at the current state** with `tools/unity.sh shot` at the spot being complained about. Find the cause, not just the symptom.
3. **Change** as little as is enough. When an asset or some code is replaced, remove the old one so the project does not pile up leftovers.
4. **Build, test, capture** (see Checks). Open the pictures and judge honestly: would the user complain about the same thing again? If so, go again before reporting.
5. **Report** briefly with before/after pictures.
6. **Record.** A revision request = a final decision. Write it in the "Final decisions" section of the project's `PRD.md` (decision, number, reason) so it is not undone in a later round. If the decision holds for any game, offer to add it to this skill's final-decisions.md.

Numbers from the user are used as they are ("reduce by 35 %" means multiply by 0.65), and only on the thing they named. Praise such as "the timing is just right" means that part is locked.

When the user asks a question ("should we just remove it?", "is the contrast good?"), answer with an opinion and a reason, measure when you can (`scripts/contrast.swift`), show a comparison picture, then wait for their choice before changing the game.

## Checks

After any change that can be seen or felt:

```
tools/unity.sh mac                               # quick build, 10-30 seconds after the first one
tools/unity.sh test &                            # may run alongside captures, because captures use the build
tools/unity.sh shot Captures/x/a --level w1_01 --from 800 --times 1,3 &
tools/unity.sh shot Captures/x/b --level w1_01 --cam 0,30,760,0,30 --times 1 &
wait
swift ~/.agents/skills/unity-game-maker/scripts/contact_sheet.swift Captures/x/all.png Captures/x/a/*.png Captures/x/b/*.png
```

- A visual technique: `tools/unity.sh compare DIR EFFECT` gives off, on and the difference from the same camera. `NOTHING CHANGED` = it does not work.
- The numbers: `tools/unity.sh audit [SCENE]` after a step that changes materials, light, reflections, motion, camera or colour, and before a release. The engine does the work, but settings, units and colour spaces are checked against calculated values (math-audit.md). WRONG is corrected or reported, UNVERIFIED is named.
- Frame times: `tools/unity.sh measure`. What each saving is worth: `tools/unity.sh cost`. Report measured numbers with the device, never an estimate.
- Open the contact sheet. Code that compiles does not mean the picture is right.
- A `CAPTURE OVERLAP` line in the `shot` output = some text covers other text. Fix it before reporting, then capture the same screen at 16:9, 20:9, and in left-handed mode if there is one.
- New or changed models: run `scripts/check_mesh.py` first (3d-models.md); 10 seconds, and it finds parts that will show holes in Unity.
- All checks are silent (devices.md). `shot` makes no sound unless given `--audio`.
- A new rule: check how it meets the other rules (rules-and-screens.md) and add its row to the PRD.
- A new formula: add a test that compares it with a small-step simulation, not with itself.
- Capture from the player's angle **and** from close up. Many flaws show in only one of them.
- Moving effects are also captured after a long time (see `--clock` in pitfalls.md): some bugs only appear after a few minutes.
- One project can be open in only one Unity. Run builds and tests one after another; what runs in parallel is the captures, four at most.
- Temporary code (logs, forced triggers) is removed and the final build repeated before reporting. A test APK was once left on the emulator and made the user think the game was broken.

## How to report

Report to the user in the language they use, which is casual Indonesian: short, with no unnecessary technical terms. The first sentence is the result, then pictures, then what changed. Say what was tested and what was **not**, especially smoothness on a real phone, sound, and how the controls feel in the hand, because those cannot be proven from a Mac. Do not call something done when it is merely similar: the user will ask ("does the water flow around the rocks yet?") and the answer must match the report.

## Limits

- Commit and push only when asked. The release key password never goes into git, chat or logs; its only place in a project is the `keystore/` folder, which git ignores, when the user wants to build without typing it (release.md).
- Do not download an asset before its license is clear; prefer CC0 and record the source in `SOURCES.md`.
- Stop only processes you started yourself, by PID. Never `pkill` or `killall`.
- Do not take over an emulator that other work is using, and do not unlock the user's phone.
- Parallel agents only when the user asks for them. How to do it is in gameplay.md, section "Splitting the work".
