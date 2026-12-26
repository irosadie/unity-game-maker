# Driving on the road: easy, challenging, not a simulator

Results from Antar Ompreng (food delivery truck, 5 levels, Android landscape, Unity 6.3, URP). Example code: `examples/road/`. For simulators with a clutch, stalling and parking, use [vehicles.md](vehicles.md). Formulas marked **R** exist in the skeleton (`Core/Formulas.cs`, `Core/Footprint.cs`) with their tests.

Contents: [What the user asked for](#what-the-user-asked-for) · [Steering](#steering-not-wild-not-stiff) · [Gas and brake](#gas-and-brake) · [Easy mode](#easy-mode) · [Road shape](#road-shape) · [Traffic](#traffic-that-never-passes-through-itself) · [Red lights](#red-lights) · [Police](#police) · [Weather](#weather) · [Cargo and fuel](#cargo-and-fuel) · [Camera](#camera) · [Minimap](#minimap) · [Levels](#levels) · [Tests](#tests) · [Code map](#code-map)

## What the user asked for

- Very realistic, yet easy: a kindergartner can drive without instructions, an adult is still challenged. Two modes: **Easy** and **Simulator**.
- Untouched, the truck still arrives, but only with ★. Three stars demand the courage to press the gas.
- Steering options in settings: buttons, round wheel, tilting the phone, touching left-right. The on-screen wheel turns along even when the player uses a keyboard.
- The keyboard follows convention: W/↑ gas, S/↓ brake then reverse, A/D and ←/→ steer, left Shift turbo, H horn, C camera, Esc/P pause. Arrow keys for the horn or turbo were rejected.
- "Players like breaking the rules": running lights, escaping and speeding must be fun and carry a risk, not just be forbidden.
- Never monotonous: the scenery or mood changes every 200-300 m, with sharp bends and hills.

## Steering: not wild, not stiff

Two complaints in a row: "very wild", then after the angle was reduced "stiff, hard". Both happened because the numbers were guessed. The right way is to compute them from the **lateral acceleration** the tires can hold:

`full angle = min(32°, atan(L · a / v²))` (**R** `SteerLimit`), L = wheelbase, a = 8.5 m/s² × clamp(grip, 0.65..1)

| Speed (L 2.6 m) | 20 | 30 | 40 | 60 | 85 km/h |
|---|---|---|---|---|---|
| Angle at full steering | 32° | 18° | 10° | 4.5° | 2.3° |

Why it fits: the lateral acceleration `v² · κ` stays 8.5 at any speed, so a 3 m shift always takes about `√(2·3/8.5)` = 0.84 seconds plus the lag. A calculation including steering and body lag gives 1.05-1.07 seconds from 40 to 80 km/h. Buttons that only know on and off then feel the same at every speed.

- Steering rises 5 per second (full within 0.2 seconds), returns 8 per second.
- **Body rotation assist.** Tires alone answer late. Add a torque `(ω_wanted - ω_body) × 8 × min(1, grip)` as an acceleration, with `ω_wanted = v/L · tan(angle)` (**R** `TurnRate`). The difference closes by 63 % in 1/8 second. The same formula holds back a body that spins too much, so it is also anti-skid. Do not apply it while all four wheels are in the air.
- Stable when `8 × dt < 1`; at a 0.02 second step it is 0.16.
- Minimum grip 0.4. Slipperier than that and small children cannot control it.
- `ConfigureVehicleSubsteps(5, 12, 15)` removes wheel jitter at low speed. Centre of mass 0.45 m.
- **The autopilot and easy mode must use the same limit** (`SteerTowards`). Otherwise the assist asks for an angle it is never given, and the car leaves its lane every time the steering numbers are retuned.
- The 34° to 10° limit in vehicles.md suits analog steering in a simulator: there the tires are allowed to slip. For buttons, 10° at 96 km/h means asking for 51 m/s², six times what tires can do.

## Gas and brake

- Pressing the gas rises 2 per second, the brake 1.6 per second; **releasing is always instant**.
- Drive `700 Nm × (1 - (v/v_max)²)` per driven wheel, v_max 85 km/h: strong at first, fading smoothly with no speed limit that feels like hitting a wall. Turbo ×1.7 torque and ×1.2 top speed.
- **Brake and reverse share one button.** A press that began while moving only stops the car; reversing needs a new press. Without this, players roll backwards at red lights by accident. Lock reverse entirely while waiting at a light.
- Speed below 2 km/h without a pedal: brake 500 Nm per wheel so it holds on slopes.

## Easy mode

The assist wraps the player's input (`DrivingAssist : IDrivingInput`), so the car does not know who is steering.

- Steering: aim at a point `5.5 m + 0.13 × km/h` ahead. The arc through that point has curvature `2x/(x² + z²)` (**R** `AimCurvature`), then becomes an angle through `atan(L·κ)`. Close = nimble but swaying, far = smooth but cutting corners.
- The player shifts the **target**, not the wheels: 3.2 m/s, the target at most 1.5 m from the car. Without that limit, the car keeps shifting after the button is released. The road edge is reduced by 1.1 m, so leaving the road is impossible.
- Speed = the **smallest** of: the surface's comfortable speed × 0.85, weather, bend, light, car ahead, speed bump, puddle, finish line. All are `√(v_end² + 2·a·d)` (`SafeSpeed`) with `a` 1.8-2.6, and `a` is **multiplied by the weather's braking power**. Forgetting to multiply = running lights only when it rains.
- That 0.85 slowdown is the difference between "arrives" and "three stars".

## Road shape

- A road = a list of sections `length, bend, surface`, cut every 0.4 m; any position is written as (distance along the road, shift to the right). Every other object uses those coordinates.
- Comfortable bend speed from samples every 8 m: `v² = a · 8/θ`, θ = change of direction in radians, a = 3.2. Look 60 m ahead and combine with the braking distance.
- **Hills** (**R** `Hill`): `h · sin²(πu)`. The foot of the hill is flat so it joins without a crease; steepest slope `π·h/length`: 5 m over 240 m = 3.7°, 7 m over 170 m = 7.4°. Height depends only on z, so road, rice fields, houses and trees are built flat and then lifted by the same function, and nothing floats. The condition: the road never turns back.
- Finding the player's position: a 30 m window around the last answer, with distance measured horizontally so hills do not interfere.
- Signs 18 m before bends over 40°, 28 m before speed bumps.
- Surface variation changes grip, vibration, dust, sound and comfortable speed at once: one ScriptableObject per surface.

## Traffic that never passes through itself

Other cars are kinematic, and **kinematic objects never collide with each other** in Unity. So every car asks before it moves:

- `Footprint` (**R**): the bounding box in road coordinates, `half length = (l·cos + w·sin)/2`, `half width = (w·cos + l·sin)/2`. A 4.2 × 1.75 m car at 38° takes up 3.96 m of width, not 1.75. Without counting the angle, a car cutting across is driven through from the side.
- The rule is "refuse when the overlap **grows**", not "refuse when overlapping". With the second, two cars that already touch are locked forever.
- Order of motion: sideways, rotate, then forward; each checked on its own. The player and the police car count too.
- Sideways speed at most `0.55 × forward speed`, and heading = `atan2(sideways, max(forward, 2))`. Cars then do not slide like crabs.
- Keeping distance: `√(2 · 3.5 · (gap - 3))`.

**Deadlocks** are certain to appear once cars respect each other. Every possibility needs a side that gives way:

| Deadlock | Way out |
|---|---|
| The player faces an oncoming car | after 1.5 seconds that car backs up and makes room |
| There is a car behind the one reversing | it reverses along |
| A car cutting across and an oncoming car wait for each other | the oncoming one stops 10 m earlier |
| Easy mode waits for a car that is also waiting | same, because the player counts as an ordinary car |

- Indicators **always** match the turn direction, also on cars that turn suddenly. A wrong-way indicator was rejected.
- Sudden turns: only occasionally. Alternating with reasonable ones, 18-35 seconds apart, not near a crossing or the finish line. If there is no car, one that is out of sight is moved to 100 m ahead.
- Honked at = pulls over to the left for 6 seconds. Siren = everyone pulls over.
- They appear 170-230 m ahead and are removed 45 m behind; a car that suddenly pops up in the mirror is more disturbing than an empty road.

## Red lights

- Lights **do not cycle by themselves**. They decide once when the player approaches: 50 % red. The chance of meeting at least one red out of n lights: `1 - 0.5ⁿ` (1 light 50 %, 2 = 75 %, 4 = 94 %). The user asked for 60 % fewer; the final count is 1-4 per level.
- Amber 2 seconds, red 7 seconds. Amber at least `v/(2a)`: braking at 3 m/s², 40 km/h needs 1.9 seconds and 60 km/h needs 2.8. Too close to stop (`distance < v²/(2a)`) = allowed through.
- The last 1.5 seconds of red are held as long as the player is still braking towards the line (16 seconds at most). Without it the light turns green exactly as the player stops, and giving way feels pointless.

## Police

- Running a red = a chase. Turbo above 100 km/h always escapes. Above 75 there is a dice roll: the player escapes when their die ≥ the police die, which is `21/36` = 58 %; in general `(n+1)/(2n)` for n sides. Below that, caught. Decided after 8 seconds without braking; while braking the countdown pauses, because the player is pulling over.
- Pulling over: 25 coins and 20 seconds. Caught: 50 coins and 60 seconds.
- **Check the expected value.** Escaping costs on average `0.42 × 50` = 21 coins and 25 seconds, while pulling over costs exactly 25 coins and 20 seconds. Nearly equal, so the choice is about nerve, not arithmetic. If one of them is far cheaper, the choice is dead.
- **The dice and their formula are not shown.** The message is just "Police chase! Pull over or run". Showing the chances and the km/h thresholds was rejected.
- The ticket scene is like a film: the truck pulls over, the patrol car parks, the officer gets out, walks, salutes, talks, writes, hands over the ticket. In full, about 27 seconds, only once per session; short after that, always with "Skip", and the game clock stops.

## Weather

One pure class (`WeatherModel`) holds 0..1 values that move slowly; picture, sound, tires and brakes read them.

| Quantity | Formula |
|---|---|
| Grip | `1 - 0.33·wet - 0.3·max(0, rain - 0.6) - 0.03·heat`: rain 0.67, storm 0.55 |
| Braking power | `1 - 0.3·wet`: braking distance ×1.43 |
| Comfortable speed | rain 0.88, storm 0.78, fog 0.85 |
| Transitions | rain 6 seconds, road gets wet 9, dries 30, puddles recede 35 |

- A sensible order: storms only come from rain. The first change is at second 22 so it shows on short trips, then every 30-45 seconds. The player can also pick one fixed weather.
- Time lost to weather pushes back the **target**, not the **fail limit**.
- The look goes through global shader values, not by changing materials. Splashes must look like water: fine see-through droplets that fade, not coarse white clumps.

## Cargo and fuel

- Cargo spills only when the impact is ≥ 40 % strength, then a die of 4-6 (50 %), losing `25 % × strength`. A full impact costs 12.5 % on average. Two full spills = 50 % left = fail (limit 70 %). A 60 % threshold was tried and felt "too strong".
- Fuel: `used = metres/3500 × (1.3 rough road) × (2 turbo)`. Jerrycans that must be available: `(length × multiplier / 3500 - starting amount) / 0.2`. For 3.5 km of entirely rough road with a 55 % start that is 3.75, so at least 4, better 5. Compute this every time a level is lengthened.
- Out of fuel = a tow truck comes (coins and time), not a fail.

## Camera

- 6.4 m behind, 2.9 m high, looking 7 m ahead, angle 52° + 13° at speed (`1 - exp(-3dt)`). Boxy vehicles: distance ×1.25 and 1.1 m higher.
- **Follow the heading only**, not the pitch and roll, and smooth the ground height over 0.2 seconds. Speed bumps shake the truck, not the screen.
- Dashboard: near plane 0.05 m, angle 52° + 35 % of the widening. Mirrors are drawn at half rate and only when visible. Needles, wheel and wipers really move.
- After raising the camera, check that it does not pass through the traffic light arms.

## Minimap

Road points are projected onto the start-finish line: `along = d·â`, `across = d·n̂`. The whole route lies from left to right and fits a short box. Its width is stretched up to 3 times so bends are visible. Redraw only when something has moved 3 m, not every frame.

## Levels

Final values after two rounds of lengthening (about 1 km, then 2.1-2.6, then 2.8-3.5):

| | 1 Rice Village | 2 Morning Hamlet | 3 Banana Grove | 4 Market | 5 Rush Hour |
|---|---|---|---|---|---|
| Length (m) | 2,773 | 2,907 | 2,800 | 2,987 | 3,467 |
| Lights | 1 | 2 | 1 | 4 | 4 |
| Oncoming / same-direction cars | 2 / 2 | 4 / 2 | 3 / 1 | 7 / 4 | 8 / 5 |
| A turn every (s) | 32 | 30 | 35 | 22 | 18 |
| Jerrycans / turbo | 3 / 8 | 8 / 8 | 4 / 6 | 4 / 6 | 5 / 8 |

Each level has its own place, time of day and source of difficulty. Lengthening a level means the clock, fuel, turbo, coins and fines are recomputed too. The game clock runs 9 times real time: 3 km at 40 km/h = 4.5 minutes = 40 minutes in the game.

## Tests

Pure rules in EditMode; driving feel in PlayMode with an automatic driver:

| Test | Limit |
|---|---|
| Full steering at 50 km/h, clear and storm | > 3 m/s² within 0.3 seconds; peak 4.5-10; motion and heading aligned > 0.95 |
| Easy mode untouched, also in a storm and on hard levels | arrives |
| Easy mode, buttons pressed at random | stays on the road |
| Stops by itself at red lights: clear, rain, storm | behind the line |
| A careful driver | ★★★ |
| Nothing passes through anything during a police chase | zero overlap at every step |
| Facing an oncoming car | gets past, does not wait forever |
| Brake held | stops; reverses only with a new press |
| Wet road | longer braking distance |

Testing steering by setting `linearVelocity` directly is unreliable because the wheels are not turning yet. Accelerate with the gas first.

## Code map

In `examples/road/`:

| Need | File |
|---|---|
| Steering, gas, brake, surfaces | `Gameplay/Vehicle/VehicleController.cs` |
| Easy mode | `Gameplay/Input/DrivingAssist.cs` |
| Road, hills, position | `Gameplay/Road/RoadTrack.cs`, `RoadCursor.cs`, `Footprint.cs` |
| Traffic and lights | `Gameplay/Traffic/`, `Domain/Delivery/LightCycle.cs` |
| Police and the ticket scene | `Domain/Delivery/PoliceChase.cs`, `Gameplay/Police/` |
| Weather | `Domain/Weather/WeatherModel.cs`, `Gameplay/World/WeatherSystem.cs`, `WaterSpray.cs` |
| Camera and dashboard | `Gameplay/Vehicle/FollowCamera.cs`, `CockpitView.cs` |
| Minimap | `Domain/Delivery/RouteMap.cs`, `Presentation/Hud/MiniMap.cs` |
| Level contents | `Gameplay/Levels/LevelLayout.cs`, `ScriptableObjects/Levels/` |
| Tests | `Tests/PlayMode/PrototypeDriveTests.cs`, `Tests/EditMode/` |
