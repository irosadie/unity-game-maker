# unity-game-maker

A skill for Claude Code, Codex, Antigravity, OpenCode and other coding agents, for building Unity 6 mobile games from zero to upload-ready: PRD, project skeleton, motion, levels, visuals, CC0 assets, effects, tests, automatic screenshots, emulator/phone, APK/AAB, promo video and Play Store release.

It carries the workflow, tested formulas and example code from four real games: a casual glider, a driving simulator, a relaxed delivery-truck game and a motorbike-taxi game.

## Install

### With npx (recommended)

Uses the [skills](https://github.com/vercel-labs/skills) CLI by Vercel. It needs Node.js:

```bash
npx skills add irosadie/unity-game-maker -g -a claude-code
```

| Flag | Meaning |
|---|---|
| `-g` | Install for your user, in `~/.claude/skills`. Keep it: the commands in the docs use that path |
| `-a claude-code` | Install for Claude Code only |
| `-y` | Skip the confirmation prompts |

This repo is private, so your GitHub account needs access to it, and `git` on your machine must be signed in (`gh auth login`, or an SSH key).

Other commands:

```bash
npx skills add irosadie/unity-game-maker --list   # look without installing
npx skills update unity-game-maker -g             # get the latest version
npx skills remove unity-game-maker -g             # uninstall
```

### With git

Choose this if you want to edit the skill and push changes back:

```bash
gh repo clone irosadie/unity-game-maker ~/.claude/skills/unity-game-maker
git -C ~/.claude/skills/unity-game-maker pull     # update later
```

### Other agents (Codex, Antigravity, OpenCode, ...)

Keep the skill in `~/.claude/skills` with either method above, then link the other agents to it. One update then reaches all of them, and the script paths in the docs stay valid:

```bash
mkdir -p ~/.agents/skills ~/.gemini/config/skills
ln -s ~/.claude/skills/unity-game-maker ~/.agents/skills/unity-game-maker          # Codex, OpenCode, Gemini CLI, Cursor, Copilot
ln -s ~/.claude/skills/unity-game-maker ~/.gemini/config/skills/unity-game-maker   # Antigravity
```

Start a new session in the agent afterwards.

### One method only

Use npx or git, not both. Installing with npx over a git clone replaces the folder, and unpushed changes can be lost.

## Use

Open your agent and describe the game, or call the skill by name (`/unity-game-maker` in Claude Code, `$unity-game-maker` in Codex):

```
/unity-game-maker make a casual surfing game for Android, 3 minutes per level
```

It also picks up requests such as "write a PRD for this game", "add a boost", "the water looks wrong", "build the APK" or "is it ready to upload?".

To create only the project skeleton, without an agent:

```bash
~/.claude/skills/unity-game-maker/scripts/create_project.sh my-game MyGame "My Game" com.example.mygame portrait
cd my-game
tools/unity.sh setup && tools/unity.sh test && tools/unity.sh mac
tools/unity.sh shot Captures/first --times 1,4,8
```

The result is a playable grey-box game with an autopilot, tests and a screenshot recorder.

## Requirements

| Tool | Needed for |
|---|---|
| macOS | The scripts are written for it |
| Unity 6 (6000.x) from Unity Hub, with a valid license | Everything |
| Unity's Android Build Support module | APK and AAB builds |
| Python 3 | Reading test results, example scripts (sound scripts also need NumPy) |
| Xcode Command Line Tools | The Swift helpers: contrast, contact sheet, promo video |
| Blender | Optional: 3D models and the mesh check |
| ffmpeg | Optional: promo videos |

Tested with Unity 6000.3.30f1.

## Contents

| Folder | Contents |
|---|---|
| `SKILL.md` | Main workflow, stages, checks, limits |
| `references/` | Final decisions, PRD, gameplay, math, vehicles, visuals, 3D models, release, pitfalls |
| `scripts/` | Project creator, APK check, mesh check, contrast, contact sheet, promo video |
| `examples/` | Code, Blender scripts, sound scripts and PRDs that have been used for real; the map is [examples/MAP.md](examples/MAP.md) |
| `assets/template/` | Unity project skeleton (code, tests, build tools) |

All example code lives inside this repo. The 3D models, textures and fonts of the original games are not included.
