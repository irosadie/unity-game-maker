# The user's final decisions

The outcome of direct revisions by the user on earlier builds (December 2026). The tables on feel, levels and obstacles hold for casual forward-moving games; for simulators follow [Simulators and realism](#simulators-and-realism) and vehicles.md where the two differ; for relaxed road driving follow [Driving on the road](#driving-on-the-road) and road-driving.md; for motorbikes and open maps, [Motorbikes and ojek](#motorbikes-and-ojek) and motorbike-and-city.md. Treat this as the starting standard for a new game. The "rejected" column matters: those mistakes have already been made, so do not repeat them.

Contents: [Feel](#feel) · [Levels](#levels) · [Obstacles and lives](#obstacles-and-lives) · [Coins](#coins-and-rewards) · [Visuals](#visuals) · [Water on the camera](#water-on-the-camera) · [Simulators and realism](#simulators-and-realism) · [Driving on the road](#driving-on-the-road) · [Motorbikes and ojek](#motorbikes-and-ojek) · [True for every game](#true-for-every-game) · [Way of working](#way-of-working) · [Proposals not decided yet](#not-decided-yet)

## Feel

| Decision | Final value | Rejected |
|---|---|---|
| It must be reckless fun, never boring | cruise 17 m/s, holding a finger up to 36, dive 44, boost 48 | The calm first version: cruise 12, no boost, no obstacles. The user's word: "boring" |
| There is a boost | button at the bottom right, 4 seconds when full, starts at 50 % energy, 25 % minimum; filled by coins, smooth landings and smashing obstacles. During boost the player is invincible and passes through obstacles | Unlimited boost |
| Free gliding that still follows the path to the mission | wide path, the player picks a lane | Rigid rails |
| The system helps with turning | the winding path is followed automatically, the player only picks a lane. A player who never touches the screen stays within 75 % of the path width | The player fighting every bend |
| One thumb | hold = fast/dive, release = rise, slide = turn (relative, from anywhere) | |
| Flying uses a paraglider | inflates by itself when the air time will be long | A special button |
| The main character is adorable and alive | reacts to every event, still cute from behind | |
| Combos feel satisfying | requested for the promo video: the combo number grows then bounces at every step. Apply it in the HUD too, with rising coin notes (pentatonic) | |

## Levels

- **Length.** The user asked for longer twice; the final result is 8.5-14 km per level or 6.5-14 minutes (the first level 4-6.5 km, 6 minutes at most). Do not start from 1-2 minute levels.
- **Winding.** Big curves of 22 m every 280 m, plus small curves of 4 m every 170 m. Straight only at the start, at the end and near a main view so it can be seen.
- **Plenty in it.** Long segments are broken up about every 440 m by a waterfall or a change of width.
- **30 levels, 3 worlds** with clearly different moods (morning forest, midday clouds, dusk). Unlocked one by one. An "unlock everything" mode is only temporary, for looking around, and is then reverted.
- There is always **a lane that can be passed**, decorations included. The water lily field has an 11 m main lane and two 7 m side lanes; pads that are run over part, they do not block.

## Obstacles and lives

| Decision | Final value |
|---|---|
| Some obstacles are solid (rocks, wood, cable balls): hitting one costs a life | a brief stop of 0.9 seconds |
| Some are soft (water lilies, hot-air balloons): they only slow you down | 55 % of the speed left |
| 6 lives; none left = fail, with a funny fail screen ("Ouch, bonk!") | 6 hearts in the HUD |
| A hit = stars circling above the head and a bump with a plaster | stars 2.8 seconds, bump 9 seconds, grows when hit again |
| A `>>>` ramp makes the player jump | every 220-320 m, glowing yellow arrows; still triggers when the player is in a low hop |
| Turbo rings look like an HD portal | a blue-purple swirl with a rotating outer ring, every 230-340 m |
| Air obstacles: **orange marker balls on a cable**, like the ones on power lines near an airport | at least 700 m apart, about 4 per level; pylons are not visible |
| Hot-air balloons use a real model | |

Rejected: floating wooden crates ("weird, a floating box"), swinging electric pendulums (a misreading), visible power pylons, balls too often, red lines on rocks and wood.

**Lesson:** an object in the air must have a reason to be there.

## Coins and rewards

The user wants them **like the rings in Sonic**: coins are in place from the start, forming an arc that follows the jump path above a `>>>` ramp and a row after a portal. Making the jump or entering the portal = the coins there are pulled in automatically.

- Jump ramp: 7 rows x 3 lanes following the jump arc. Portal: 8 rows x 3 lanes.
- Ordinary coins stay on the path, in groups of seven with a pause between.
- Reward coins fill only a quarter as much boost energy, so the player is not invincible all the time.

Rejected: bonus coins that **suddenly appear** after the player succeeds. A reward must be visible from afar so the player wants to chase it.

## Visuals

- **Realistic and HD, pleasant contrast.** Rocks, wood and stumps use CC0 photo scans, not procedural shapes. Procedural rocks were rejected even after smoothing.
- **Look for assets on the internet** when your own are not good enough; prefer CC0.
- **No giant flat objects.** A 56 m water lily that looked like paper was replaced by a field of 340-450 clumps of natural size (big flowers 3-4 m), pink and white, with buds.
- **Waterfalls** must not have a lip that is a straight line, square teeth or a flat white band. The lip curves, there are rocks, and the water really splits around them, the curtain thins below a rock, with spray where the water lands.
- **Final colours:** contrast is no longer raised or lowered. Water near the camera must not be too dark, leaf green is muted so flowers and coins stand out. Measured references are in visual.md.

## Water on the camera

Five revision rounds, so follow this exactly:

- Only at **certain moments**: 1.2 seconds after a level starts, flying low over a waterfall lip, and a hard fall into the water. Not on ordinary landings, jumps or boost. The screen must not be wet all the time.
- It looks like **a real lens hit by water**: round and irregular misty blotches, drops that refract the picture, runs sliding down. Lasts 3-4 seconds.
- **A random amount each time:** 35 % light, 40 % medium, 25 % heavy.
- The final result is already reduced by 35 % in amount and 22 % in drop size from the version before. The big ones sit at the edges and the top; the character's area stays clean.

Rejected, in order: soaked all the time, too extreme until it was annoying, too thin until "I can't find it", then a mist that looked like speckled white smoke.

## Simulators and realism

From driving-simulator work. Here the user wants it **real**, not reckless.

| Decision | Rejected or complained about |
|---|---|
| Physics "as real as possible": the engine can stall, the clutch has a bite point | |
| A realistic screen made from Blender assets | the flat home-made panels and buttons of the start ("flawed in UI and UX") |
| Controls as comfortable as possible: clutch on the left, brake and gas on the right, tilt or on-screen wheel | |
| Third-party assets are fine **as long as the license allows it** | |
| Car light lenses are **clear**, the inside is visible | cloudy grey lenses |
| Parts close to the eye (cabin pillars) must be detailed: seams, materials, lettering, screws | bare surfaces |
| No fragments, jagged edges or see-through parts from any angle, inside and out | "check all the fragments": checked everywhere, not only where marked |
| Logic and flow are checked in detail too, not just the picture | |

**Lesson:** when the user marks one flaw, look for the same kind of flaw across the whole model before reporting. How to do it is in 3d-models.md.

## Driving on the road

From road-driving work. Numbers and formulas are in road-driving.md.

| Decision | Rejected or complained about |
|---|---|
| **Very realistic**, people included; not a cartoon | the box prototype: it looked like a child's drawing and was rejected |
| Easy for first-timers, challenging for adults; untouched it still arrives with ★ | |
| Steering follows what the tires can do | "very wild", then "it's stiff bro, hard" |
| Dashboard view, a wheel from Blender that turns along | |
| Breaking the rules is fun: escaping the police, turbo, hidden dice | showing formulas and chances to the player |
| Red lights are rare, 1-4 per level | too many, 60 % fewer requested |
| The weather changes, water looks like water | coarse splashes |
| Every level has its own map, 2.8-3.5 km | one map reused; too short |
| Cars never pass through each other, indicators match the direction | |
| The ticket scene is like a film and can be skipped | |

## Motorbikes and ojek

From motorbike work. Numbers and formulas are in motorbike-and-city.md.

| Decision | Rejected or complained about |
|---|---|
| Unity, not a web version | a web prototype that had already begun was stopped |
| One play lasts 3-7 minutes | |
| Winding, hilly map; rainstorms, running out of fuel, flat tires, servicing, traffic jams | |
| Realistic; look for 3D assets before starting to build | |
| Two cameras: drone and the driver's eyes | |
| The motorbike can back up with the feet, and the feet come down when it stops | a bike that only goes forward, feet always on the pegs |
| Shoes, helmet and motorbike are detailed up close; Blender may be used | plain shoes, missing helmet visor, an unconvincing bike |
| No text covering other text | labels over the title and fare on the offer card |

**Lesson:** the user always zooms in on whatever is seen most (the player's vehicle, hands, feet, helmet). Detail those before distant buildings.

## True for every game

- **A vehicle's basic motion is complete from the start**: forward, brake, stop, **reverse**, and a rider's body that reacts. What is missing is felt in the first minute.

- **The art style is asked for or read from the request at the start**, because the answer differs per game: soft cartoon characters suit a casual game, a realistic one needs real people. When the user says "realistic", do not use cartoon characters.
- **Do not ask the user to judge a game from grey boxes.** Grey boxes are for your own checks. What the user sees already looks like something, even if it is only one stretch.
- **Detailed assets.** Photo textures with normal and roughness maps, light through leaves and cloth, wet floors that reflect, the same texture density everywhere. The 22 techniques, their cost and their proof are in visual-techniques.md.
- **Graphics quality in Settings: Auto (default), Low, Medium, High, XHigh.** Tiers change the picture, never the rules.
- **Folders, code and assets are named in English.** Text for the player stays in two languages.
- **Every game draws less from the start**: frustum culling, level of detail, object pooling and baked light, with the flow and formulas in performance.md. They must not change the picture or the rules.
- **Nothing is called proven without evidence**: before/after pictures from the same camera, a video for movement, measured fps.
- **Silent while checking.** Captures, tests and the emulator make no sound on the Mac. How to do it is in devices.md.
- Game rules must not collide, and warnings appear one at a time (rules-and-screens.md).
- Coins have a use from the moment they exist. The first play does not unlock many achievements at once.
- Button text is not cramped: at least 32 px of space left and right at the 1080 reference.
- Names, logos and emblems of real institutions or brands are not used; make your own parody (release.md).
- The opening shows the user's studio logo, not the Unity logo.

## Way of working

- Use **Unity**, and work **until it is finished**, not a half-done sample.
- The user wants to look at it **on the Mac**: a game window or a windowed emulator, not a hidden emulator and not the T3 Code device panel.
- The user **does not own an Android phone** (December 2026). Test on the emulator, and do not make "try it on a phone" a step they have to do themselves.
- When finished, install the latest APK on the emulator without being asked, as long as they are not playing.
- Promo video: use the prettiest world, 9:16 portrait, and a satisfying combo number. See release.md.
- The user often accepts advice that comes with a reason and a picture ("I'll follow your suggestion"), so give a clear recommendation, not a list of options without an opinion.
- Before the code of a new game: a plan table of the visual techniques, then wait for approval. A technique the engine or Android does not support gets the nearest replacement straight away (table in visual-techniques.md), named in the plan with what it lacks; never swapped or skipped silently, and no separate question about it.
- **The engine provides it, the numbers are still checked.** Graphics values are compared in code with calculated ones (`tools/unity.sh audit`, math-audit.md). An audit the user asks for only checks and reports; corrections wait for approval.
- One step at a time (gameplay and camera, base light, shapes and materials, bounced light and reflections, motion, camera and colour, optimisation). No next step while the current one has errors. Base light moved before materials on 31 December 2026, approved by the user.
- Commit and push after the user says it is good.

## Not decided yet

Raised before, but the user has not answered. Do not treat these as decisions:

- The bonus "stay in the air 517 seconds" in level 10 is too long; the proposal is to lower it.
- Coin count targets became too easy once reward coins existed.
- Hide the data consent question until there is a server.
- Package name, icon, release key and Play Console account type.
