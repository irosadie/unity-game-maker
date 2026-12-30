# Problems that really happened

| Symptom | Real cause | Solution |
|---|---|---|
| Water turns into streaks or white bands after a few minutes | texture scrolling by `time * speed` with a different speed per point | scroll uniformly, store travel time in the uv. Add an argument such as `--clock 300` (adds to the shader's time) and capture at minutes 5 and 20 |
| Code-made objects seem to float or have holes | reversed triangle order | check normals, capture up close |
| Bloom and final colours are not active | the URP renderer's post-process data is empty | filled in `ProjectSetup` |
| Baked lamps several times brighter than live ones | baked from the command line before the render pipeline existed, so Unity used its old light falloff | `LightBaker.WakePipeline` (examples/techniques) |
| Magenta shaders or missing objects in the build | the shader is not referenced by an asset | put it in `Resources` |
| Dark screen on the emulator | the Vulkan path | OpenGL ES 3 first |
| Emulator at 2 fps | software rendering | `-gpu host` |
| Jump ramp does not trigger during boost | the player is bouncing in the air | a taller trigger box, do not require touching the water |
| Ramps or coins are very rare | placement followed the autopilot's state | place by distance |
| The player is never hit in tests | the autopilot is boosting, so invincible | put test obstacles before the first boost |
| The picture does not show the object you want | positions in the JSON are stretched on loading | compute the real position |
| Fog cut off by a straight line | the clump passes through the water surface | make it smaller, move it forward |
| Saving fails on Android | SELinux refuses `link` | write temporary, copy, delete, rename |
| The user sees an old version or the test version | the install failed silently | check `lastUpdateTime` |
| `PlayerInput` is ambiguous when compiling | clash with the Input System | use another name (skeleton: `ControlInput`) |
| Empty captures without a message | the Mac app was given a relative folder | give a full path (already handled by `shot`) |
| Android build fails with "Gradle build daemon has been stopped: stop command received" | Gradle was stopped from outside, usually by another Android project on the same Mac | not the project's fault; repeat `tools/unity.sh android`, the compiled output is kept. Do not run `gradle --stop` yourself |
| Motion feels different on 30 fps and 120 fps phones | `Lerp(x, target, k*dt)` | `1 - exp(-k*dt)`, `Formulas.Damp` |
| A vehicle cannot follow a bend whose radius is right | the bend was made with a Bezier, its smallest radius is `R·cos(θ/2)` | a true arc, `Formulas.Rounded` |
| A car creeps on a slope at full brakes | how `WheelCollider` behaves | a holding force when nearly still, see vehicles.md |
| Pale lines, spikes, gaps or false dents in a model | various | the table in 3d-models.md |
| An object vanishes suddenly without a message | NaN from a negative `Sqrt`, `Acos` outside -1..1, or division by zero | clamp the input |
| The first picture after opening a scene has no shadows | the shadow map is not ready yet | draw twice, keep the second |
| Traffic cars pass through each other | kinematic objects do not collide with each other | `Footprint`, see road-driving.md |
| Two cars wait for each other forever | everyone is polite, nobody gives way | the deadlock table in road-driving.md |
| Coins are missed at speed | distance is checked in `Update` | check in `FixedUpdate`, or use the distance to the line of motion |
| Easy mode runs red lights only in the rain | braking distance computed with dry braking power | multiply `a` by the weather's braking power |
| Steering assist goes haywire after steering is retuned | the autopilot uses the old angle limit | one limit function for player and autopilot |
| Empty asset references after creating a scene by script | assets loaded before `NewScene`/`OpenScene` | load after the scene is open |
| An Editor script changes the wrong object | searched by a generic name (`First(t => t.name == "Visual")`) | search from its parent |
| A jaw or joint keeps rotating | rotation is added every frame | compute from the starting rotation |
| Tests "pass" although the code is broken | old test results were read | delete them first (`tools/unity.sh test` does) |
| Empty Mac screen captures | the game pauses when its window is not in front | `runInBackground = true` (already in the skeleton) |
| Text is invisible on a UI Toolkit screen | covered by an element written after it, or loses to a USS rule | reorder the UXML, check rule specificity |
| New achievements are empty for existing players | their counters start at zero | recompute from the old record when the save is opened |
| Ground is plain white on Android, normal on the Mac | URP's built-in Terrain shader on OpenGL ES (exact cause not proven) | your own ground shader, 5 textures (`examples/motorbike/Shaders/ExampleGround.shader`) |
| People stand with arms outstretched in the build | the name given to `AddClip` differs from the clip asset's name, so Unity makes a copy that is not saved along | `AddClip(clip, clip.name)`, and log an error when a clip is not found |
| Skirt, headscarf or visor missing | simplification ate the thin part, or the baker dropped transparent materials | compare surface area and the list of parts (visual.md) |
| Grey edges on hair or headscarves | the back faces of thin strands receive reversed light | flip their normals, match the texture colour |
| A motorbike or car is locked against a fence | turn rate is proportional to speed, so zero when still | allow slight rotation when the gas is pressed |
| "Back to road" repeats without result | placed at the same blocked point again | look for a free point along the lane |
| Traffic jams again despite a time limit | the waiting counter returns to zero whenever a car moves a little | decrease it slowly instead of resetting |
| The same event happens twice in one session | two sources (schedule and potholes) do not know about each other | one flag per session for all sources |
| Relaxed mode rear-ends others | automatic gas does not see the vehicle ahead | reduce speed using the gap to vehicles in the same direction |
| Project settings differ in the build copy | the build script writes `ProjectSettings` in the copy | copy them back before the copy is deleted |
| Build size in the log is hundreds of MB | that is the size before compression | look at the APK's file size |

## Misreadings that happened

The user writes in casual Indonesian; the original words are quoted where they matter.

- "Orange electric pendulum" turned out to be **marker balls on a cable**. For unusual objects, look up a picture first or ask.
- "More coins when a jump succeeds" turned out to be coins **already in place**, as in Sonic, not coins that suddenly appear.
- "Very real water splashes" was made too strong, then reduced so far that it was invisible. For screen effects, start in the middle and show the picture.
- "The waterfall is a mess" was fixed in the wrong place because the line they meant was on its lip. Look at the red box in the picture.
- "Use a common pattern" means the pattern usual in Unity, not KMP's `commonMain` structure.
- "Gap 32px padding 16px" was once swapped. Gap = the distance between boxes, padding = the space inside a box; repeat your understanding in the report.
- "The steering is wild" was answered by shrinking the angle, which then became stiff. Find the formula, do not move the number to the other extreme.
- "Don't tell them like this" about the police message: players are told their situation, not the formula behind it.
- "Unity emulator" means the Device Simulator in the Editor, not the Android emulator (devices.md).
- "Saat berhenti kami harus turun" ("when stopped *we* must get down") was a typo for "kaki" (feet): the feet come down to the road, the person does not get off the bike. The user's messages are typed quickly; read them together with the sentences around them.
- "Check all the fragments" means the whole model, inside and out, not just the one picture that was sent.
- Lamp lenses were made clear as asked, but then the hole in the body behind them became visible. After making something transparent, check what is behind it.

## Tools on the Mac

- **Never `pkill` or `killall`.** One wrong pattern once closed a dozen of the user's applications (Slack, browser, notes, terminal, emulator). Store the PID of the process you started yourself (`$!`) and stop only that PID.
- A background command cancelled by a hook never started. Make sure it really runs before waiting.
- zsh does not split unquoted variables. For argument lists use a bash script.
- `timeout` does not exist; `sed -i` needs `''`.
- File names inside an APK may differ only in letter case and overwrite each other on a Mac disk. Read them with `unzip -p`.
- `rm -rf $VAR/*` is dangerous when the variable is empty; use `"${VAR:?}"`.
- The Serena hook sometimes cancels a command ("Too many consecutive ..."). That whole command did not run, so repeat it.
