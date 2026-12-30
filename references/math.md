# Game math

Formulas really used in working builds (gliding, driving simulator, road driving, motorbike), with their traps. Those marked **R** already exist as functions in `Core/Formulas.cs` in the skeleton, complete with tests in `FormulasTests.cs`; use those, do not rewrite them.

Contents: [Ground rules](#ground-rules) · [Smoothing](#smoothing) · [Jumps](#jumps) · [Path shape](#path-shape) · [Turning and following a path](#turning-and-following-a-path) · [Braking and safe distance](#braking-and-safe-distance) · [Input](#input) · [Camera](#camera) · [Overlap](#overlap-on-the-road) · [Shadows, depth, fog](#shadows-depth-fog) · [Drawing less](#drawing-less) · [Sound](#sound) · [Randomness](#randomness) · [Balance](#balancing-numbers) · [Checking formulas](#checking-formulas)

Engine, clutch, tires and parking are in [vehicles.md](vehicles.md); button steering, traffic, weather and police in [road-driving.md](road-driving.md); motorbikes, road networks and GPS in [motorbike-and-city.md](motorbike-and-city.md).

## Ground rules

- Metres, seconds, kilograms, newtons. `km/h = m/s × 3.6`, `rad/s = rpm × π/30`. Convert units only at the edges (HUD, input), never in the middle of a formula.
- `Mathf.Sin/Cos/Tan/Atan` use **radians**; `Quaternion.Euler`, `eulerAngles`, `Vector3.Angle` and `fieldOfView` use **degrees**. Give names in degrees the suffix `Degrees`.
- Unity is left-handed: +Y up, +Z forward, +X right, positive yaw = to the right. Direction from yaw = `(sin yaw, 0, cos yaw)`, so yaw = `Atan2(x, z)`, **not** `Atan2(z, x)`.
- Angle differences always go through `Mathf.DeltaAngle`. Plain subtraction makes 359° to 1° count as 358°.
- Before `Sqrt`, `Acos` and division, think about the edge values: clamp what goes into a root to ≥ 0, into `Acos` to -1..1, and take another path when the denominator nears zero. One NaN spreads to positions, then objects vanish without a message.
- A `float` is only accurate to about 7 digits. For shader time and long distances, wrap the value (`Mathf.Repeat`) before it grows.

## Smoothing

`x = Lerp(x, target, k*dt)` is **wrong**: the result depends on fps, and when `k*dt > 1` the value jumps straight there. With k = 13 for 0.1 second, 82 % is closed at 30 fps but 75 % at 120 fps.

The right one (**R** `Damp`): `x = Lerp(x, target, 1 - exp(-k*dt))`, the same at every fps (73 % in the example above).

- Travel time: 63 % after `1/k` seconds, 90 % after `2.3/k`, 95 % after `3/k`. To feel done within 0.2 seconds: k = 15.
- Values that already feel good: steering 9, body lean 6, camera look 11, rpm needle 12, levers 16, tilt sensor 1/0.019 ≈ 53.
- `MoveTowards(x, target, rate*dt)` for things with a fixed rate that must really arrive (pedals, steering wheel, handbrake). `Damp` never arrives exactly, so do not test `x == target`.
- Physics in fixed steps; visual smoothing may live in `Update` as long as it uses the formula above.
- Stiff springs or forces need small steps. For `v += -c*v*dt/m`, stability requires `c*dt/m < 2`, and to avoid jitter `< 1`. If it exceeds that, split into substeps.

## Jumps

With upward speed `v` and gravity `g` (game gravity may be larger than 9.81):

| Wanted | Formula |
|---|---|
| Speed for height `h` (**R** `JumpSpeed`) | `v = √(2gh)` |
| Peak height | `v²/(2g)` |
| Air time (**R** `AirTime`) | `2v/g`; when landing `d` lower: `(v + √(v² + 2gd))/g` |
| Distance | horizontal speed × air time |

The gliding example's jump ramp (v 15, g 14): peak 8 m, 2.1 seconds, 36 m at cruise speed and 77 m when held. Waves (v 6.5): 1.5 m, 0.9 seconds. These are without the paraglider.

Designing from feel: first decide the height `h` and the time to the peak `t`, then `g = 2h/t²` and `v = 2h/t`. Far quicker than guessing gravity.

For coins on an arc, do not use the parabola formula when the real motion has drag, a glider or changing gravity. Run the same `Motor` and place coins at its positions (`RewardGem.cs`).

Simulation: `y += vy*dt - g*dt²/2` then `vy -= g*dt` is exact for constant gravity. Swapping the order without the `dt²` term makes the peak vary slightly with fps.

## Path shape

A path as a function `x = f(z)`:
- Heading: `yaw = atan(f'(z))`, computed with a central difference `Atan2(f(z+1) - f(z-1), 2)`.
- For `A sin(2πz/L)`: steepest heading `atan(2πA/L)`, largest curvature `A(2π/L)²`. The gliding example's curve (A 22, L 280) = 26° and 0.63°/m; with the ripple (A 4, L 170) at worst 33° and 0.95°/m.
- **Check before shrinking L:** curvature × speed must stay below the turning ability. 0.95°/m × 48 m/s = 45°/s, still below 68°/s. Because L is squared, half the L means turning four times sharper.
- Fade curves in and out at the start and end with `SmoothStep` (3u²-2u³). If the acceleration feels jerky, use `6u⁵-15u⁴+10u³`, which is smooth in its second derivative too.
- Per-metre data is read with Catmull-Rom, not straight lines, so the slope (and the force) does not break.

A freely winding road through points (**R** `Through`, centripetal Catmull-Rom): the square root of the distance is used as knot time, so close points next to far ones do not make a loop. The ordinary version does. The radius is not guaranteed; check with `CornerSpeed`.

A broken line turned into a road (**R** `Rounded`, true circular arcs): cut each leg by `R·tan(θ/2)`, θ = change of direction.

**Trap:** a quadratic Bezier with the same cut is not an arc. Its smallest radius is `R·cos(θ/2)`: in a 90° turn only 71 % of R, at 120° only 50 %. A vehicle whose turning radius just matches R cannot follow it. `RoadMap.Rounded` in the simulator example still uses Bezier (safe there because R 8.5 is far above the car's 3.6), so for new games use the one in the skeleton.

Hills (**R** `Hill`): `y = h·sin²(πu)`, u = 0..1. The derivative is zero at both feet, so it joins flat ground without a crease. Steepest slope `π·h/L`; a plain `h·sin(πu)` is just as steep but creased at its feet. First decide the climb that can be managed (`m·g·sin θ` against wheel torque), then h and L.

Comfortable speed straight from road points, without computing a radius: the direction changes by θ radians within d metres, so `v = √(a·d/θ)`.

Evenly spaced points (**R** `Evenly`) for poles, guide lines and coins. The player's position on the path: look for the nearest point **only in a window** around the last position (for example 8 back, 40 ahead). Searching the whole path makes progress jump when the path passes the same place twice.

Side of the path: project the position difference onto the road's right vector, `side = Dot(p - point, right)`; positive = on the right. When the vehicle's direction is reversed, the sign flips too.

## Turning and following a path

Feed-forward (turn assist): rotate by the path's own bend, then add the player's steering. A bend measured per metre of z is multiplied by the **speed along z** (`speed × cos yaw`), not the full speed. Without cos, an idle player drifts 0.75 m at speed 48; with cos 0.30 m. The skeleton already uses the right one.

Back to the line (**R** `FollowCurvature`), for the autopilot, traffic cars and parking demos:

`κ = κ_path - w²·side - 2w·direction·heading`, with `w = 4/recovery_distance`

- `side` in metres to the right, `heading` in radians to the right, `direction` +1 forward and -1 reverse. Forgetting to flip the sign in reverse makes the car move further away.
- It is computed per metre, not per second, so it behaves the same at any speed and needs no retuning.
- The factors `w²` and `2w` are critical damping: back as fast as possible without weaving. If the car weaves, the `heading` term is too small; if it is sluggish, `recovery_distance` is too large.
- The simulator example uses 0.85 and 1.7 (recovery distance about 4.3 m) and parks in 8 bays without touching anything.

Chasing a point (**R** `AimCurvature`): an arc from the rear axle through a point `(x, z)` in vehicle space has `κ = 2x/(x² + z²)`, wheel angle `atan(L·κ)`. Simpler than `FollowCurvature` and enough for steering help on a road; the aim distance grows with speed (5.5 m + 0.13 × km/h). Aiming too close = weaving, too far = cutting corners. A point behind the vehicle is handled separately: full lock towards it.

Steering limit (**R** `SteerLimit`): lateral acceleration `v²·κ` must not exceed what the tires can do, so `angle = atan(L·a/v²)`. As a result the time to shift sideways `√(2·distance/a)` is the same at any speed. This cured the complaints "wild" and "stiff" at once.

Motorbikes (**R** `BikeTurnRate`): `ω = min(v/R_smallest, a/v)`, meeting at `√(a·R)`. Lean (**R** `LeanDegrees`) `atan(v·ω/g)`, because in balance `g·sin φ = v·ω·cos φ`; the lean stays the same at any speed while limited by the tires.

Chasing a turn rate or another value through a force: `acceleration = (wanted - current)·k`, the travel time equals `Damp` at rate k, and the stability condition is `k·dt < 1`.

Following a target speed uses PI: `pedal = error·0.5 + integral`, with the integral **clamped** (-0.5..0.6). Without the clamp, the integral piles up while the car is held and then the car leaps.

## Braking and safe distance

- Stopping distance (**R** `StoppingDistance`): `v·t_reaction + v²/(2a)`. Twice the speed means four times the braking distance. 50 km/h with a = 8 m/s²: 12 m.
- Safe speed at distance `d` (**R** `SafeSpeed`): `√(v_end² + 2ad)`. One formula for stop lines, bends, the car ahead (`v_end` = its speed) and pedestrians. Take the **smallest value** of them all as the target; traffic becomes smooth without branching states.
- Plan with a smaller `a` than the brakes can do. The simulator example plans 3.1-3.6 and can do 6.2, so there is reserve when someone cuts in.
- Following the car ahead smoothly (**R** `FollowAcceleration`, IDM): `A·(1 - (v/v₀)⁴ - (s*/gap)²)`, `s* = s₀ + v·T + v·Δv/(2√(A·B))`. Stop lines and obstacles = a car ahead at speed 0. Unlike `SafeSpeed`, which gives a target speed, this gives an acceleration, so queues move in waves like real traffic.
- Cornering speed (**R** `CornerSpeed`): `√(R·a_lateral)`. Comfortable 2-3 m/s², the dry tire limit is about `0.9·g`.
- Amber light: carry on when `distance < v²/(2a)` because a comfortable stop is no longer possible.
- Two-way lights: leave an all-red gap of 2-3 seconds between phases. Pedestrians set off only when `red left > width/speed + 1.5`.
- Amber lasts at least `t_reaction + v/(2a)`. At 40 km/h and a = 3: 1.9 seconds on top of the reaction time.
- When braking power changes (rain, dirt), multiply `a` in **every** planning formula. The braking distance grows by `1/factor`: 0.7 brakes mean 1.43 times.
- Crossing a line: compare the previous and current step (`before < line && after >= line`), using the front bumper, not the car's centre. Ignore a move of more than 5 m in one step (that is a teleport on restart).

## Input

- Dead zone and curve (**R** `Curve`): `sign × InverseLerp(dead, full, |x|)^p`. Tilt steering: dead 1.5°, full 50°, p 1.34. A dead zone with `if (|x| < d) x = 0` makes a jump at its edge; `InverseLerp` does not.
- Phone tilt from gravity: `Atan2(-g.x, -g.y)`, then subtract the starting position taken at the "Centre" button. When the phone is almost flat, `(g.x, g.y)` shrinks and the angle goes wild: hold the last value when `x²+y² < 4 %` of the total.
- A rotating wheel on screen: add up `DeltaAngle(previous angle, current angle)` per drag, divide by 200. A finger may go around more than once and the wheel does not jump when touched.
- Detecting a hold: accumulate `dt`, do not count frames.

## Camera

`fieldOfView` in Unity is the **vertical** angle. The horizontal one (**R** `HorizontalFov`): `2·atan(tan(v/2)·width/height)`. It is not a plain multiplication.

| | Vertical | Horizontal |
|---|---|---|
| Cabin, landscape 20:9 phone | 69° | 114° |
| Follow camera, portrait 9:19.5 phone | 60° | 30° |

On a portrait phone turning feels cramped because the horizontal angle is only 30°. When the view must be equally wide on every phone, fix the horizontal one and compute the vertical (**R** `VerticalFov`).

Distance for an object to fit the screen (**R** `FramingDistance`): `size/(2·fill·tan(fov/2))`. For a bounding sphere use `r/sin(fov/2)` so its edge is not cut off.

Widening the field of view feels fast, but also shrinks the character by `tan(fov₁/2)/tan(fov₂/2)`: 60 to 75 leaves only 75 %. Move the camera forward if needed.

## Overlap on the road

An l × w box at angle θ is wrapped by a box parallel to the road: length `l·cos θ + w·sin θ`, width `w·cos θ + l·sin θ` (**R** `Footprint`). The wrapper is always larger than the original, so it is safe but may refuse a gap that would really fit. For narrow gaps such as parking, use the corners of the body.

A move is allowed when the overlap **does not grow**. Checking "must not overlap" locks two objects that already touch. Checking per step is safe when `speed × dt` is much smaller than the object's length: 85 km/h × 0.02 seconds = 0.47 m.

## Shadows, depth, fog

- **Jagged shadows**: the size of one shadow texel ≈ `2 × radius of the cascade's bounding sphere / cascade resolution`. In the simulator example (2048, two cascades, distance 60, angle 69°) the first cascade has only 1024 texels for about 50 m, so one texel ≈ 5 cm: visibly blocky on the door up close. Shortening the shadow distance is cheaper than raising the resolution; halving it makes shadows twice as fine.
- **Speckled close layers (z-fighting)**: the smallest distinguishable distance ≈ `z²/(near × 2²⁴)` at 24-bit depth. Near 1 mm, object at 7.6 m: 3.4 mm, so a lamp glued on at 4 mm already speckles. Move the camera's near plane, not the object.
- **Fog** `ExponentialSquared`: what remains is `exp(-(density·distance)²)`. 0.0019: 96 % at 100 m, 72 % at 300 m, 27 % at 600 m. To make objects vanish (2 %) at distance D: density = 2/D.

## Drawing less

Culling, detail levels, pools and lightmap sizes: functions in `Core/DrawMath.cs`, derivations in [performance.md](performance.md).

## Sound

- A 4-cylinder 4-stroke engine fires `rpm/30` times per second. A 72 Hz recording = 2160 rpm, so `pitch = rpm/2160`.
- Raising by n semitones: `pitch = 2^(n/12)`. Pentatonic for consecutive coins: n = 0, 2, 4, 7, 9, 12.
- Decibels to gain: `10^(dB/20)`; half as loud to the ear is roughly -10 dB, a gain of 0.32, not 0.5.
- A tone with changing frequency is computed from the **accumulated phase**: for `f0 + kt`, phase = `2π(f0·t + k·t²/2)`. Using `sin(2π·f(t)·t)` makes the pitch rise twice as fast.

## Randomness

- One `System.Random(seed)` per system, not the shared `UnityEngine.Random`. Adding one decoration must not shift the obstacles.
- Weighted choice: sum the weights, take `r × total`, subtract one by one. Wet lens: 35/40/25 %.
- Chance per second `p` at step dt: `1 - (1-p)^dt`, not `p` per frame.
- Natural decoration: reject anything too close to what is already there (distance = sum of the radii), place the big ones first.
- At least once in n tries: `1 - (1-p)ⁿ`. Four 50 % lights = a 94 % chance of meeting a red. This is the number players feel, not p.
- Two n-sided dice, win when ≥: `(n+1)/(2n)`; 6-sided = 58 %. Winning only when higher: 42 %.
- The expected value of a risky choice = Σ chance × outcome. The two choices should differ by about 20 %; see rules-and-screens.md.
- The same on every phone on the same day: **R** `StableHash` of the date, then `% count`.
- Even points in a circle: `r = R·√u`. Without the root everything piles up in the centre.

## Balancing numbers

Compute these every time a number changes, before playing:

| Relation | Gliding example |
|---|---|
| level length = average speed × duration | 8.5 km / 6.5 minutes = 22 m/s, between cruise 17 and hold 36 |
| boost distance = speed × duration must be < the distance between boost sources | 48 × 4 = 192 m < a portal every 230-340 m, so not invincible all the time |
| time to see an obstacle = visible distance / speed ≥ 1.5 seconds | at 48 m/s it must be visible from 72 m |
| time to dodge = shift width / lateral speed < time to see | |
| income per level × number of levels ≈ price of everything players should be able to buy | tested in the economy tests |
| supplies on the road = (length × use per metre - starting amount) / amount per pickup, rounded up + 1 | Road example fuel: (1.3 - 0.55)/0.2 = 3.75, so 5 jerrycans |
| once-in-a-lifetime spending - all one-time rewards = what must be earned by playing | 7,800 - 3,900 coins |
| longest route that may be offered = (session limit - time now - reserve) × speed × 0.8 | For a session that may not pass 7 minutes |
| level length × 3 means coin targets × 3 too | forgotten once |

## Checking formulas

Graphics values (texture density, reflections, blur, shadows, colour space, 30 against 120 fps) have their own auditor: [math-audit.md](math-audit.md).

Formulas that look right often have a wrong sign or unit. For every new formula:
1. **Units** on the left and right match. `v²/a` must be metres.
2. **Edge cases**: zero, straight, still, very large, and the opposite direction (left/right, forward/reverse).
3. **Two ways**: compare with a small-step simulation, not with the formula itself. All tests in `FormulasTests.cs` are examples.
4. **30, 60, 120 fps** give the same result (at most 3 % difference for full Unity physics).
5. When a number feels odd, recompute it with one line of Python before tuning. Tuning numbers on top of a wrong formula only moves the problem.
