# unity-game-maker

A skill for coding agents (Codex, Antigravity, OpenCode, Claude Code and others) that builds Unity 6 mobile games from zero to upload-ready: PRD, project skeleton, motion, levels, visuals, CC0 assets, effects, tests, automatic screenshots, emulator/phone, APK/AAB, promo video and Play Store release.

It aims for detailed visuals: 22 techniques (photo textures, wet floors, light through leaves, reflections, baked light, bloom and more) with a plan table first, a switch per technique, before/after proof, and graphics quality from Low to XHigh with Auto as the default. A read-only auditor compares 32 graphics values (texture density, shadows, reflections, blur, colour space, frame rate independence and more) with calculated ones and writes a report.

It builds scenery from code: rock and ground shapes from noise, models turned from a side view, instanced grass with wind, water, sunbeams without volumetric light, and glow. Flow and formulas are in [references/scenery.md](references/scenery.md).

It also keeps games light, with [frustum culling, level of detail, object pooling and baked light](#drawing-less).

It knows what Android cannot do. Techniques that Unity's mobile pipeline lacks get the nearest working replacement, named in the plan together with what it lacks: ray-traced reflections in wet floors, one true mirror surface, and shade baked into models that are placed while the game runs. The table is in [references/visual-techniques.md](references/visual-techniques.md#android-the-nearest-that-works). Frame rates have only been measured on a Mac so far, not on a phone.

It carries the workflow, tested formulas and example code for four kinds of game: casual gliding, driving simulator, road delivery and motorbike taxi.

## Drawing less

Four ways to make a game lighter without changing the picture. The flow, formulas, common problems and links to the Unity manual are in [references/performance.md](references/performance.md).

| Technique | What the skill brings |
|---|---|
| Frustum culling | Roads in pieces, a far plane that ends where the fog does, a check for objects that can never leave the view |
| Level of detail | Mesh LOD for scans, LODGroup described in metres, both set per quality tier |
| Object pooling | Pools filled while the level loads, and objects along a path that exist only around the camera |
| Baked light | Lightmaps and light probes for scenes, shade baked into models for levels built while playing |

The first three are in every new project. Baking comes from `examples/techniques/`, because it needs a scene that stands still.

`tools/unity.sh cost` shows what each one saves. In the street from `examples/performance/` (150 statues, 20 lamps, High quality, Apple M2 Pro):

| | Draw calls | Triangles | Objects created in 4 s |
|---|---|---|---|
| Everything on | 618 | 856,000 | 0 |
| Without culling | 868 | 1,283,000 | 0 |
| Without detail levels | 616 | 5,894,000 | 0 |
| Without pooling | 617 | 856,000 | 240 |

Baked light saves lighting work per pixel, so it does not show in these counts.

## Install

Both methods install the skill globally, for every coding agent on your machine. The files live in `~/.agents/skills`, and agents that look elsewhere get a link to that folder.

While the repo is private, your GitHub account needs access to it, and `git` on your machine must be signed in (`gh auth login`, or an SSH key).

### With npx (recommended)

Uses the [skills](https://github.com/vercel-labs/skills) CLI by Vercel. It needs Node.js:

```bash
npx skills add irosadie/unity-game-maker -g -y
```

| Flag | Meaning |
|---|---|
| `-g` | Global: install for your user, not for one project. Keep it: the commands in the docs use `~/.agents/skills` |
| `-y` | No questions: install for the agents you picked last time, or the ones it detects. Leave it out to choose yourself |

`~/.agents/skills` is read by Codex, OpenCode, Antigravity CLI, Gemini CLI, Cursor, GitHub Copilot and others. Claude Code and the Antigravity app have their own folders. If one of your agents was not detected, name them:

```bash
npx skills add irosadie/unity-game-maker -g -y -a codex opencode antigravity claude-code
```

Other commands:

```bash
npx skills add irosadie/unity-game-maker --list   # look without installing
npx skills update unity-game-maker -g             # get the latest version
npx skills remove unity-game-maker -g             # uninstall
```

### With git

Choose this if you want to edit the skill and push changes back:

```bash
gh repo clone irosadie/unity-game-maker ~/.agents/skills/unity-game-maker
git -C ~/.agents/skills/unity-game-maker pull     # update later
```

Then link the agents that do not read `~/.agents/skills`:

```bash
mkdir -p ~/.claude/skills ~/.gemini/config/skills
ln -s ~/.agents/skills/unity-game-maker ~/.claude/skills/unity-game-maker          # Claude Code
ln -s ~/.agents/skills/unity-game-maker ~/.gemini/config/skills/unity-game-maker   # Antigravity app
```

Use one method, not both. Installing with npx over a git clone replaces the folder, and unpushed changes can be lost.

Start a new session in your agent afterwards.

## Use

Open your agent and describe the game, or call the skill by name (with `$unity-game-maker` in Codex):

```
/unity-game-maker make a casual surfing game for Android, 3 minutes per level
```

It also picks up requests such as "write a PRD for this game", "add a boost", "the water looks wrong", "the game lags", "build the APK" or "is it ready to upload?".

To create only the project skeleton, without an agent:

```bash
~/.agents/skills/unity-game-maker/scripts/create_project.sh my-game MyGame "My Game" com.example.mygame portrait
cd my-game
tools/unity.sh setup && tools/unity.sh test && tools/unity.sh mac
tools/unity.sh shot Captures/first --times 1,4,8
tools/unity.sh compare Captures/fx/bloom Bloom --times 3   # off | on | difference
tools/unity.sh audit                                        # check the graphics maths, read only
tools/unity.sh measure                                      # frame times of every quality tier
tools/unity.sh cost                                         # what culling, detail levels, pools and baked light save
```

The result is a playable grey-box game with an autopilot, tests, a screenshot recorder, quality tiers and a debug panel (F1).

## Requirements

| Tool | Needed for |
|---|---|
| macOS | The scripts are written for it |
| Unity 6 (6000.x) from Unity Hub, with a valid license | Everything |
| Unity's Android Build Support module | APK and AAB builds |
| Python 3 | Reading test results, example scripts (sound scripts also need NumPy) |
| Xcode Command Line Tools | The Swift helpers: before/after comparison, contrast, contact sheet, promo video |
| Blender | Optional: 3D models and the mesh check |
| ffmpeg | Optional: promo videos |

Tested with Unity 6000.3.30f1.

## Contents

| Folder | Contents |
|---|---|
| `SKILL.md` | Main workflow, stages, checks, limits |
| `references/` | Final decisions, PRD, gameplay, math, vehicles, road driving, motorbikes and open maps, rules and screens, visuals, visual techniques, performance, maths audit, 3D models, devices, release, pitfalls |
| `scripts/` | Project creator, APK check, mesh check, contrast, contact sheet, promo video |
| `examples/` | Code, Blender scripts, sound scripts that have been used for real, a fill-in PRD template, plus a tested courtyard scene for the visual techniques and a street that measures the savings; the map is [examples/MAP.md](examples/MAP.md) |
| `assets/template/` | Unity project skeleton (code, tests, build tools) |

All example code lives inside this repo. The 3D models, textures and fonts of the original games are not included.
