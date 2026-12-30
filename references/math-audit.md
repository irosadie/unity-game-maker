# Maths audit: the engine does it, the numbers prove it

The engine already has shadows, reflections, blur and colour. Wrong **settings, units and colour spaces** still slip in, and a picture often looks fine while the numbers are wrong. So the numbers are calculated a second time, in code, from textbook formulas (`Core/GraphicsMath.cs`), and compared with what the project really contains and really draws.

Contents: [Two ways to use it](#two-ways-to-use-it) · [Running it](#running-it) · [The checks](#the-checks) · [Conventions](#conventions-are-not-errors) · [Checking a finding](#checking-a-finding-before-reporting) · [Report to the user](#report-to-the-user) · [An existing game](#a-game-without-the-auditor) · [Adding a check](#adding-a-check) · [Code map](#code-map)

## Two ways to use it

| Situation | What to do |
|---|---|
| The user asks for an audit ("cek hitungannya", "audit matematis") | **Check only.** No code, asset or setting changes, no new features, no refactor, no opinions about taste. Give the report, stop, and wait for approval before correcting anything |
| You are building or revising a game with this skill | Run it after every step that changes materials, light, reflections, motion, camera or colour, and before a release. Correct your own mistakes, run it again, and mention in the report what it found. Decisions of the user (a number in final-decisions.md or the PRD) are not corrected without asking |

After approval: the smallest correction per finding, then the audit again, then the pictures. A correct number that looks worse is reported as such, not hidden.

## Running it

```
tools/unity.sh mac                 # the live checks use this build
tools/unity.sh audit               # the first scene of the game
tools/unity.sh audit Courtyard     # another scene from the build list
```

About 30-60 seconds; the report is `Audit/REPORT.md` (git ignores it). Two halves:

1. **The running game**: twice with the same scripted input at 30 and 120 fps, then once in real time for frame time, particles, sliding feet, broken colours and the values of mirrors and projectors.
2. **The editor**: settings and files with file:line, plus small test pictures that are rendered and measured (shadow gap, Fresnel, light through leaves, position of a reflection).

It proves that it is read only: a fingerprint of `Assets`, `ProjectSettings` and `Packages` before and after. `READ ONLY: ... unchanged` must be in the output. When it names changed files instead, tell the user which ones; a first opening after an import can make Unity itself rewrite a file.

Results: **OK**, **WRONG**, **UNVERIFIED** (could not be measured, with the reason), **NOT USED**. Never turn UNVERIFIED into OK by reasoning.

## The checks

| Code | Should be | Tolerance | How it is checked |
|---|---|---|---|
| M1 | texture density = pixels / metre = 512 | 25 % | uv area against real area per mesh; the import size counts, not the original |
| M2 | n = 2c - 1, length 1, linear, green up | length 6 % | pixels of the file; the green direction from the curl of the slopes |
| M3 | roughness 0..1, alpha = roughness² | - | materials |
| M4 | F = F0 + (1 - F0)(1 - cos)^5, F0 0.04, water 0.02 | 0.01 at 0° | measured picture in white surroundings; own shaders by their formula |
| M5 | max(0, dot(v, -l))^p, strongest with the light behind | none from the front | brightness at seven light angles |
| M6 | cutoff in the picture = cutoff in the shadow = mipmaps | 0.02 | materials, shader passes, importers |
| M7 | uv = clip.xy / clip.w / 2 + 1/2, reject w <= 0 and outside 0..1 | 1 px | 25 points against angles instead of matrices |
| L1 | sky picture 2:1 | exact | size |
| L2 | sun in the picture = direction of the light | 2° | brightest area of the sky against the Light |
| L3 | shadow starts at the object, lit floor even | 5 cm, 3 % | picture of a thin wall with the scene's own bias |
| L4 | (receiver - blocker) / blocker × light size | - | URP has a fixed filter: noted as a simplification |
| L5 | lightmap = metres × texels per metre, direct light not twice | 50 % | uv area; how each light was baked |
| L6 | AO 0..1 and only on indirect light | 0 | SSAO `DirectLightingStrength` |
| L7 | r = d - 2 dot(d, n) n, fades at the screen edge | 4 px | glowing ball above a wet floor against its mirrored position |
| L8 | p' = p - 2 (n·p + D) n, twice = start | 1 px, 1 mm | live mirror camera |
| G1 | bone weights per vertex = 1 | 0.001 | all skinned meshes. Unity normalises them on import, so this rarely fails |
| G2 | animation speed = movement / clip speed | foot slides 2 cm | foot bones while standing on the ground |
| G3 | particles alive = rate × lifetime | 20 % | average over 6 s |
| G4 | frame = floor(t × fps) mod N, never N | exact | grid, sheet size, shader |
| G5 | shift = f × movement / distance; **no extra shift under a perspective camera** | 1 % | live layers |
| G6 | lerp(x, target, 1 - exp(-k dt)) | - | all scripts, file:line |
| G7 | the same input at 30 and 120 fps ends in the same place | 1 % of the way | two runs |
| K1 | coc = A abs(S - Sf) / S × f / (Sf - f), 0 at the focus | 0.001 | URP's formula against the lens; live focus |
| K2 | blur = movement per frame × shutter / 360, 0 when still | - | live volume |
| K3 | max(0, brightness - threshold) in HDR | - | HDR per tier, threshold |
| K4 | gamma > 0, no NaN, nothing negative | 0 pixels | profile; one graded frame in floats |
| K5 | depth of field, motion blur, bloom before tone mapping | - | fixed order in URP; extra renderer features are named |
| K6 | colour pictures sRGB; normal, roughness, AO linear | - | importers of every used texture |
| P1 | at most 25 % of the triangles in objects longer than half the view; all vertices inside their bounds | - | every live mesh against the far plane |
| P2 | a detail level changes at size x lodBias / (2 h tan(fov/2)); each level at most 70 % of the one before; nothing dense without levels | 2 % | a two-colour test object moved away until it changes; triangle counts; Mesh LOD must not be batching static |
| P3 | 0 objects created while playing, at most 1 KB of managed memory per frame | - | counters over 6 s |
| K7 | 1000 / 60 = 16.67 ms at most | - | CPU main, CPU render and GPU separately, with the device |

K7 speaks about this Mac only, never about a phone. GPU time may be larger than the whole frame, because the GPU works on two frames at once.

## Conventions are not errors

The report starts with them. A difference that comes only from here is not a finding:

- Unity: 1 unit = 1 m, Y up, left-handed, reversed depth on most devices, uv from the bottom left, normal maps with green up (OpenGL).
- Smoothness = 1 - roughness. `Game/Surface` reads roughness, URP's Lit reads smoothness.
- The sky picture runs the other way: u = 0.5 - atan2(z, x) / 2π.
- URP simplifications, noted and not corrected: Fresnel with power 4 for surroundings, a fixed shadow filter, a soft knee in the bloom, gaussian depth of field below XHigh.

## Checking a finding before reporting

Every WRONG row is checked once more by hand. Remove it when it is only a convention or a measuring mistake, and correct the auditor then, not the report alone. False alarms that really happened: a mirror compared with a camera that had already moved on (measure after LateUpdate), a sprite sheet judged by its imported size instead of the file's, two runs compared one frame apart.

What it found in this skill's own courtyard, although the pictures had been judged good: the sun straight overhead after an Android build (the HDRI import cut off its brightness), reflections smeared to twice their height, a light bias that was ignored, SSAO darkening sunlit places, water that mirrored too much from above, backdrops sliding too far, stone at 853 instead of 512 px/m.

## Report to the user

In the user's language. In Indonesian the states are **OK / SALAH / TIDAK TERVERIFIKASI / TIDAK DIPAKAI**. First sentence: how many are wrong and the worst one. Then:

1. Table 1, every check: kode | hasil. What is right gets just "OK".
2. Table 2, only what is wrong, largest impact first: kode | file:baris | nilai aktual | nilai seharusnya | hitungan | dampak | koreksi terkecil.
3. Nothing wrong? Say so.

Then stop and wait for approval.

## A game without the auditor

Installing it changes the project, so work in a copy: `cp -cR GAME COPY` (instant on APFS; leave out nothing, `Library` saves the import). In the copy add `Core/GraphicsMath.cs`, `Core/Audit.cs`, `Gameplay/AuditRun.cs`, `Editor/MathAudit.cs` and what they use (`Core/DrawMath.cs`, `Gameplay/DrawFacts.cs`, `Detail.cs`, `RenderLoad.cs`, `ScenePool.cs`) from `assets/template/Assets/Game/` and the `audit` part of `tools/unity.sh`, with the right namespace. `AuditRun` needs three things from the game: a scripted input, the time played, and the player's position; without `GraphicsDirector`, leave its lines out. What cannot be connected stays UNVERIFIED. Paths in the report are the same as in the original.

## Adding a check

- Own maths in a system (a mirror, a projector, a spring, a wheel): implement `IAuditSource` and return `AuditFact`s. The expected value comes from `GraphicsMath` or a second derivation, **never from the code being checked**.
- A new formula goes into `GraphicsMath` with a test in `GraphicsMathTests.cs`.
- **Prove that the check can fail**: break the thing on purpose in a copy and run the audit. The first shadow check said OK to a shadow 56 cm away from its object, because the test object was a thick box.

## Code map

| Need | File |
|---|---|
| Formulas, targets, tolerances | `Core/GraphicsMath.cs`, tests in `GraphicsMathTests.cs` |
| One measured value, interface for own systems | `Core/Audit.cs` |
| Live half | `Gameplay/AuditRun.cs`, `Gameplay/DrawFacts.cs` for P1-P3 (test builds only) |
| Editor half and report | `Editor/MathAudit.cs` |
| Examples of `IAuditSource` | `GraphicsDirector.cs`; `PlanarReflection.cs`, `MuralProjector.cs`, `ParallaxLayers.cs` in `examples/techniques/` |
