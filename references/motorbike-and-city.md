# Motorbike games and open maps

Results from NARIK (online motorbike taxi simulator, Android landscape, Unity 6.3, URP): riding on a hilly map with branching roads, taking orders, picking up, dropping off, 3-7 minutes per play. Example code: `examples/motorbike/`. Button steering for cars, police and weather are in [road-driving.md](road-driving.md). Formulas marked **R** exist in the skeleton (`Core/Formulas.cs`, `Core/RoadGraph.cs`) with their tests.

Contents: [What the user asked for](#what-the-user-asked-for) · [Motorbike motion](#motorbike-motion) · [People on the bike](#people-on-the-bike) · [Two cameras](#two-cameras) · [Road network and GPS](#road-network-and-gps) · [Hilly ground](#hilly-ground) · [Traffic](#traffic-on-branching-roads) · [Sessions that fit](#sessions-that-always-fit-the-clock) · [Events](#fair-random-events) · [Money](#money-without-dead-ends) · [Bot](#bot-and-scenarios) · [Code map](#code-map)

## What the user asked for

- Unity, Android first, 3-7 minutes per play. A winding, hilly map, rainstorms, running out of fuel, flat tires, servicing, traffic jams.
- Realistic, with two views: **drone** and **the driver's eyes**, switchable while riding.
- **The bike can back up, with the feet.** When stopped or slow without gas, the feet come down to the ground. The first version had neither and both were asked for at once.
- Text on screen must not cover other text (it once did on the offer card).
- Shoes and helmet must be detailed: laces, seams, layered soles, a clear visor. The bike too: tire tread, disc, seat texture, metal, ribbed lamp glass with a reflector. Do this from the first version; Blender may be used.

## Motorbike motion

Kinematic: the position is computed by hand, the ground is read by two downward rays (front and rear, 1.24 m apart). It does not use `WheelCollider`; a fully physical bike falls over easily and is hard to tune.

**Turning** (**R** `BikeTurnRate`): `ω = min(v / R, a / v)`, R = smallest turning radius 2.1 m, a = lateral acceleration 6.6 m/s² × grip. They meet at `√(a·R)` = 13 km/h.

| Speed | 10 | 20 | 40 | 60 km/h |
|---|---|---|---|---|
| Turn rate | 76°/s | 68 | 34 | 23 |
| Radius | 2.1 m | 4.7 | 19 | 42 |
| Lean | 20° | 34° | 34° | 34° |

- **Lean** (**R** `LeanDegrees`): `atan(v·ω/g)`. Computed from the turn rate that really happens, not from the thumb; from the thumb, the bike leans while standing still.
- The turn rate chases its target at `7.5 - 0.13·v` per second, so the faster, the heavier it feels. Lean at 9 per second.
- Drive: `a = min(4.3, P/v) - 0.14 - drag·v²`, drag = `P/v_max³` so top speed comes out right without a limiter. Climbs `9.8·sin θ × 1.45`: exaggerated so they feel heavy.
- Long descents heat the brakes. Heat rises with `brake × speed × steepness`, and braking power can fall to 40 %. This makes descents a challenge, not a gift.
- Wet: grip 0.64. Off the asphalt 0.68. Flat tire 0.7, and it fights back above 20 km/h.

**Riding assist** (Relaxed mode): aim `0.75·v` metres ahead (3-11 m) along the GPS line, weight `0.82 × (1 - |steer|)`. After 0.6 seconds without steering, drift gently back to the left lane. Untouched, the bike stays on the road 97 % of the time, but it does **not** turn at junctions by itself.

**Being stuck must be escapable.** Below 1.2 m/s with the gas pressed, allow turning at 0.57 rad/s (feet down). Without this a bike against a fence is locked, because `v / R` = 0.

**Reversing**: stop first, then 1.15 m/s. Steering is flipped (`ω = -steer·v·0.47`), check the ground behind (height difference under 0.55 m), and passengers cannot be picked up while reversing.

**A "Back to road" button** appears after 3 seconds of gas without movement. Put the bike at the first **free** point along the lane, not the nearest point: the first version put it back in the same place and players got stuck again and again.

## People on the bike

- The basic sitting pose comes from Rocketbox, then the two segments of each arm and leg are computed (law of cosines): hands to grips **that turn along with the handlebars**, feet to the pegs. A recorded pose alone makes the hands let go in turns.
- Feet down: a ray to the ground beside the bike, soles flat along the road's slope, body lowered 4.5 cm. The weight is 0..1 by speed (full below 0.2 m/s, zero above 2.1) and shifts at 7 per second so it does not jump.
- Reversing: a 0.64 m step, each foot is planted for 62 % of its step and then lifted 12 cm, left and right half a step apart.
- In the driver's eyes, the head and visor are hidden with `ShadowsOnly` so their shadow remains.
- The head turns into a bend by up to 17° before the bike follows.
- Passengers use the same path with their own hand and foot targets.
- People the player sees up close every second (the driver) are not simplified. Passengers and townspeople may be.

## Two cameras

| | Drone | Driver's eyes |
|---|---|---|
| Position | 11.5 m + 0.17·v behind, raised 36° | seat + 0.69 m up, 0.15 m forward |
| Field of view | 50° + 0.28·v | 82° + 0.22·v |
| Lean | does not follow | 55 % of the bike's lean |
| Direction | catches up at 1.9 per second + 0.07·v, looks 0.24·v ahead | tilted down 17°, follows 55 % of climbs |
| Near plane | 0.3 m | 0.1 m |

- Switching cameras takes 0.38 seconds with `SmoothStep`. Cut directly only when the bike is moved.
- The drone casts a 0.35 m sphere from the bike to the camera so it does not enter buildings or hills.
- The driver's eyes deliberately do not take the full lean so the horizon does not tilt too much. The 55 % has not been judged by the user on a phone; offer "Reduce shaking" in settings.
- The HUD is laid out again at every camera switch. In the driver's eyes, the speedometer moves so it does not cover the handlebars.

## Road network and GPS

One set of data (**R** `RoadGraph`) is read by the road mesh, ground, buildings, traffic, GPS and minimap. The Hills map: 20 nodes, 31 segments, 8.58 km within 1 × 1 km, steepest climb 17 %.

- The map is written by hand as a list of nodes and via points, then smoothed with `Through` (**R**, centripetal Catmull-Rom). Points are evenly spaced at 2 m, so a position takes just one division.
- Three classes: main (9 m wide, 11 m/s), local (7 m, 9 m/s), alley (3.5 m, 5.5 m/s, no cars). Alleys as narrow shortcuts with speed bumps make for real route choices.
- `Nearest` uses a 24 m grid. Searching the whole map every step for dozens of vehicles is too expensive.
- Route = Dijkstra over **seconds** (length / speed, plus jams and 1.5 seconds per junction), not metres. Closed roads are skipped. If there is no other way, ignore the closure so the player is not stuck.
- The GPS line is shifted into the left lane, smoothed twice, and drawn 125 m ahead. Recompute after 1.1 seconds more than 17 m from the line; recomputing at once makes the line flicker at junctions.
- Announced turns happen only at nodes with three or more branches where the direction changes by more than 28°. An ordinary bend is not a turn.
- Pickup point: a circle as wide as the road (`2 × half width + 1.8`, at least 6.2 m), succeeding when the speed is below 1.1 m/s for 0.22 seconds. So players do not need to park precisely.

## Hilly ground

The height of the ground follows the road, not the other way round:
1. Average the heights of all road points weighted by `1/(d² + 30)²`, plus random ripples that only appear 14 m from the road.
2. Cut below the road body (12-42 cm lower), blending smoothly up to 8 m from the edge. Without this, grass pokes through the asphalt on climbs.
3. Level the plot of each building to the height of the road in front of it.
4. Buildings are placed facing the road and refused when their circle touches another road or building. Door, stopping point, name and type go into the same data, so orders pick places that really exist.
5. Puddles are placed at the lowest point of a segment, and the road there is lowered by 0.55 m.

A validation function runs every time the map is built: steepest climb 17.5 %, bend radius at least 8 m, distance to a fuel seller, and **every destination stays connected when any single segment is closed**. That last one is what makes landslides safe from dead ends. The 200 m target to a fuel seller has not been reached (the furthest is 338 m).

The ground uses its own shader (`Shaders/ExampleGround.shader`: one blend map + four colours) because URP's built-in Terrain shader shows up **white** with OpenGL ES on the emulator.

## Traffic on branching roads

- Keeping distance (**R** `FollowAcceleration`, IDM): one formula for the car ahead, stop lines, obstacles and the player. Take the smallest gap. The steady gap is `(1.5 + 1.15·v) / √(1 - (v/v₀)⁴)`: 9 m at 25 km/h. Cars 1.5 m/s², motorbikes 2.4, braking 2.6.
- Vehicles appear 62-190 m from the player and are removed beyond 215 m, 14-24 at a time. Motorbikes are in their own lane list so they can slip past on the left of cars.
- Lights: opposite directions are green together, 7 + 1.5 + 1 seconds all red, one cycle at most about 20 seconds. Short sessions cannot bear a 60-second light.
- Junctions without lights: whoever enters first holds the junction for roughly the time it takes to cross.

Every "wait your turn" must have a time limit; without one, traffic is certain to jam completely. What happened in NARIK:

| Deadlock | Way out |
|---|---|
| A car and the player both think the other is in front | after 1.6 seconds the car creeps at 1.7 m/s for 4 seconds; that slow touch does not count as a crash |
| Two directions taking turns on a half-closed road | ignore turns after 11 seconds |
| A junction held by a car that is not moving | ignore it after 9 seconds, ignore a full exit after 14 |
| A car still for 40 seconds, far away or behind the player | remove it |

The waiting counter must **fall slowly** when a car moves a little, not return to zero. A car that advances 10 cm and then stops would restart the count forever. Also store the reason for stopping (`why`, `by`) in every car; without it, finding the cause of a jam is guesswork.

## Sessions that always fit the clock

"3-7 minutes" is guaranteed by arithmetic, not hope:
- New orders stop being offered at second 225. Hard limit 379, plus 41 seconds of opening and results screens = 7 minutes.
- The longest route = `(379 - time - 60) × average speed × 0.8`. Below 170 m there are no more offers.
- Delivery limit = `(length / speed × 1.25 + 14) × customer patience`. The speed comes from the player's average, not a fixed number.
- Compute the spread with a small simulation before writing the game (`examples/motorbike/tools/sim_balance.py`, 20 thousand sessions per map). The result is 4:26 to 6:38. Real bot plays took 3:45-5:26, not counting the opening and results screens.

Session saves: the time and money of a shift are saved, the order being delivered is not. Better to save the order too, because phone players are often interrupted by calls.

## Fair random events

Scheduled at the start of a session by a pure function (`IncidentDirector`), not by dice every second:
- At most one big event (flat tire, landslide, accident, fallen tree) and two small ones. At least 35 seconds apart, not before second 20, no big one after second 180.
- Not the same big one as in the previous session. The chance is halved after two bad sessions. None in the first session.
- Every event has a sign, a choice and a consequence. Out of fuel: call a friend (pay) or push to the nearest seller.
- At most one flat tire per session, whatever the source.
- A road is closed only when there is no other road within 17 m; otherwise the landslide would block the neighbouring road too.

## Money without dead ends

- Necessities (fuel, servicing) can be bought on credit up to a small limit, paid back with 25 % of the next earnings. If it is still not affordable, there is a free emergency repair just good enough to ride.
- An instalment can be postponed 3 days with a 10 % penalty. Failing again means riding a borrowed bike, not game over.
- Simulate the whole career for weak, average and skilled players. NARIK: 11 % of weak players once failed an instalment, average players 0 %.

## Bot and scenarios

`Scripts/Game/Bot.cs` plays the real game in the Mac development build and takes pictures at intervals. Arguments that force a situation save hours: `-scale` (faster time), `-big FlatTire`, `-storm`, `-fuel 26`, `-empty`, `-bike maxi`, `-lefty`, `-day N`, `-money N`, `-keep` (continue from the save), `-handsoff` (hands off the controls). `tools/scenarios.sh` runs four at once within a minute.

- The bot logs `STUCK` with the reason of the car in front. Most traffic bugs were found there.
- Kill the game halfway and open it again: the only way to test an interrupted save.
- A bot does not test feel. Try manual mode, touch and reversing yourself on the emulator.
- Use a separate save for bot tests. The user's progress must not change.

## Code map

In `examples/motorbike/`:

| Need | File |
|---|---|
| The bike | `Scripts/Game/Bike.cs`, tests `Tests/BikeTests.cs` |
| Sitting, feet, backing steps | `Scripts/Game/RiderRig.cs` |
| Two cameras | `Scripts/Game/CameraRig.cs` |
| Road data, GPS | `Scripts/Game/MapData.cs`, `Nav.cs` (tidy, tested version: `Core/RoadGraph.cs` in the skeleton; there the **right** side is positive, in NARIK the left) |
| Building the map, ground, buildings | `Editor/MapBuilder.cs` |
| Traffic | `Scripts/Game/Traffic.cs` |
| Orders, events, fuel, tires | `Scripts/Game/Shift.cs`, `Scripts/Core/Balance.cs` |
| Storms, day and night | `Scripts/Game/Weather.cs` |
| Sound from code, no files | `Scripts/Game/Sfx.cs` |
| Rider gear, bike details | `Editor/RiderGearBaker.cs`, `Editor/AssetBaker.Motor.cs` |
| Balance simulation, asset catalogue and licenses | `tools/sim_balance.py`, `ASSETS.md`, `LICENSES.md` |
| PRD | `examples/prd/timed-sessions-and-economy.md` |
