# unity-game-maker

A Claude Code skill for building Unity 6 mobile games from zero to upload-ready: PRD, project skeleton, motion, levels, visuals, CC0 assets, effects, tests, automatic screenshots, emulator/phone, APK/AAB and Play Store release.

## Install

```bash
gh repo clone irosadie/unity-game-maker ~/.claude/skills/unity-game-maker
```

Then call `/unity-game-maker` in Claude Code.

## Contents

| Folder | Contents |
|---|---|
| `SKILL.md` | Main workflow, stages, checks, limits |
| `references/` | Final decisions, PRD, gameplay, math, vehicles, visuals, 3D models, release, pitfalls |
| `scripts/` | Project creator, APK check, mesh check, contrast, contact sheet, promo video |
| `examples/` | Code, Blender scripts, sound scripts and PRDs that have been used for real; the map is `examples/MAP.md` |
| `assets/template/` | Unity project skeleton (code, tests, build tools) |

The scripts are written for macOS. All examples live inside this repo.
