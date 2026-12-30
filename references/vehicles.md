# Driving games and simulators

Results from a driving simulator (Android + Windows, Unity 6.3, URP). Example code: `examples/simulator/`. General formulas (braking, paths, camera) are in [math.md](math.md). For relaxed driving games (racing the clock, police, weather, easy mode, button steering) use [road-driving.md](road-driving.md); it also shows how traffic avoids passing through itself.

Contents: [What the user asked for](#what-the-user-asked-for) · [Structure](#structure) · [Engine to wheels](#engine-to-wheels) · [Steering and tires](#steering-and-tires) · [Standing still and hills](#standing-still-and-hills) · [Parking](#parking) · [Traffic](#traffic) · [Cabin and mirrors](#cabin-and-mirrors) · [Tests](#tests) · [Code map](#code-map)

## What the user asked for

- **Manual and automatic** cars, parking practice, free roads (city, village, dirt, junctions, traffic lights), dashboard and outside views, an instructor with a voice.
- Before starting there is an **introduction** like a driving course: what the brake, gas and clutch are for.
- **Two ways to steer on a phone**: tilting, and an on-screen wheel. Clutch on the left, brake and gas on the right, shifting gears must be comfortable.
- "As real as possible, physics included", for a client, Android and PC.
- A realistic look: panels and buttons rendered from 3D models, not flat boxes.

## Structure

- `DriverInput` (steer -1..1, gas, brake, clutch 0..1) is the only way in. Touch, sensors, keyboard, gamepad, autopilot and tests fill the same struct.
- `Powertrain` knows no GameObject; `VehicleRig` connects it to the `WheelCollider`s. Other code only goes through `IVehicle`.
- Three assist levels (Relaxed, Learner, Realistic) change the clutch and stalling, not the tire forces. Tests run on Realistic.
- `StepPhysics(dt)` is called from `FixedUpdate`, so tests can run it themselves with `Physics.simulationMode = Script` and `Physics.Simulate(0.01)`: a minute on a hill is over in a blink.

## Engine to wheels

`WheelCollider` only provides wheels and suspension. The rest is computed by hand, with 2.5 millisecond substeps.

| Part | Formula | Starting values, 1,200 cc hatchback |
|---|---|---|
| Wheel speed to engine | `rpm = v/(2πr) × 60 × ratio × final ratio` | r 0.29; ratios 3.50/1.90/1.30/0.97/0.78, reverse 3.40; final 4.10. Gear 5 at 100 km/h = 2,925 rpm |
| Wheel torque | `clutch torque × ratio × final ratio × 0.92` | peak 113 Nm at 4,200 rpm |
| Engine speed | `ω += (idle + gas - friction - load)·dt/I` | I = 0.18 kg·m²; friction `8 + 0.055ω` |
| Idle | `friction + 1.72·(ω_target - ω)`, clamped to 0-70 Nm | 800 rpm |
| Clutch | `clamp(6·(ω_engine - ω_shaft), ±capacity)`, capacity `185·engagement^2.35` | starts to bite at pedal 0.69-0.73 |
| Stalling | below 450 rpm for 0.04 s (Realistic) or 0.12 s (Learner) | |
| Automatic | converter: pump `35·(ω/ω_idle)²`, times `1 - speed ratio`, torque gain 1.72 falling to 1 at ratio 0.82 | the 5-8 km/h creep appears by itself |
| Air | `F = ½ρ·CdA·v²` = 0.414·v² | CdA 0.68 m² |
| Rolling | `Crr × load × r`, against the motion | asphalt 0.012, dirt 0.022, mud 0.049 |

- The 2.35 power in the clutch is what makes the bite point felt: most of the pedal travel passes only a little torque.
- Stalling is not written as a rule ("release fast = stall"). It appears because the engine is dragged below 450 rpm. That is why starting in gear 3 and braking in gear 2 stall correctly too, with no special code. The cause is recorded so the instructor can explain it.
- Clutch stiffness 6 with I 0.18: `6 × 0.0025 / 0.18 = 0.08`, safe. If you raise the stiffness, check the stability limit again (below 1).
- Near standstill `wheel.rpm` jitters. Blend: 82 % from the car's speed, 18 % from wheel speed clamped to ±48 rpm.

## Steering and tires

- **Ackermann** (**R** in the skeleton): the inner wheel turns sharper. Steering 34° with a 2.45 m wheelbase and 1.39 m track: inner 39.8°, outer 29.5°, rear axle radius 3.63 m, outer front wheel 4.97 m.
- The angle limit drops with speed: 34° below 12 km/h down to 10° at 96 km/h. Without it the car spins out on a touch screen. For on/off buttons use `SteerLimit` from road-driving.md.
- The cabin wheel turns ±540° when the road wheels turn ±34°.
- Grip per surface (multiplied into `stiffness`): asphalt 1, concrete 0.94, dirt 0.64, gravel 0.59, grass 0.55, mud 0.43. Read `hit.collider` per wheel, so two wheels on grass feel different.
- Simple ABS: when longitudinal slip passes 0.34 above 2 m/s, multiply the brake by `0.39/slip` (at least 0.32).
- Anti-roll bars: the left-right difference in suspension travel × 5,200 N front, 3,700 N rear. Without them the car rolls over easily.
- Indicators cancel themselves: the wheels turned more than 9° towards the indicator and then came back below 3°.

## Standing still and hills

`WheelCollider` creeps on a slope even with full brakes. When the speed is below 0.13 m/s and the parking brake is on, apply a force against `gravity along the road + 9 × velocity`, limited to `0.83 × load × grip`. The result shifts less than 1 cm in a minute, and still slides when it truly cannot hold.

Holding 1,000 kg on a 15° slope: `m·g·sin 15°` = 2,539 N, 736 Nm at the wheels, 56 Nm at the engine in gear 1. Compute this before tuning torque: when the need is larger than the engine's torque, hill practice is impossible.

## Parking

The plan is made of straight pieces and fixed-radius arcs at the **rear axle**, because that is the point that never moves sideways.

- A 4.15 m radius needs the wheels at 30.6°, so there is room left within 34° for correction. Do not plan at full lock.
- Parallel parking with two arcs: sideways shift `2R(1 - cos θ)`, forward-back `2R·sin θ`, so `θ = acos(1 - sideways/(2R))`.
- Reversing in at 90°: an arc `Rπ/2` long, starting R before the bay's centre line.
- Speed towards the end of a piece: `min(0.85, √(0.5·remaining) + 0.05)` m/s. The wheel is turned while standing still so each step is easy for the learner to see.
- The same plan is used by the guide line, the voice hints, the automatic demo and the tests. If the car can follow it in a test, so can the learner.
- A bay is passed by the car's four corners being inside it and the car being parallel, not by its centre point.

## Traffic

- Every car computes a safe speed for bends, lights, giving way and objects ahead, then uses the smallest.
- Indonesia **drives on the left**. At junctions, east-west and north-south have opposite signs; a dedicated test guards this because it is easy to get wrong.
- Never wait forever: after 9 seconds at the mouth of a junction, a car creeps forward. Without it one parked car jams the whole city.
- Test several minutes without collisions between cars (`StreetLifeFlowsWithoutCollisions`).

## Cabin and mirrors

- The driver's eyes in the simulator example: 69° vertical, looking ±107° sideways, ±22° up and down. Separate layers for the cabin (not visible in mirrors) and outer glass (not visible from the cabin).
- Mirrors are expensive: three small cameras (288×144 on phones) are drawn **in turn**, one per frame, without MSAA and HDR, distance 82 m.
- The head nods only 52 % and rolls 34 % of the car's body. The full amount makes people sick.
- The dashboard in the model must really move: needles, levers, pedals, wheel, wipers, lamps.

## Tests

The proof of correct physics is numbers, not feel. All pass in the simulator example:

| Scenario | Must |
|---|---|
| Gear 1, clutch released in 0.2 s without gas | stall |
| Same, released in 3 s | roll steadily at 5-7 km/h |
| Gear 3 from standstill; braking to a stop in gear 2 | stall |
| Neutral on a 15° slope | roll back |
| Bite point + 2,000 rpm on a slope | climb, rolling back less than 7.5 cm |
| Automatic, brake released | 5-8 km/h |
| Braking from 50 km/h on asphalt; on dirt | 10-14 m; at least 1.3 × asphalt |
| 0-100 km/h manual | 11-15 s |
| Handbrake for 60 s on a slope | shift < 1 cm |
| 30, 60, 120 fps | difference ≤ 3 % |
| Every parking bay followed by its guide | in without touching |
| The full guided route | finished without violations |

## Code map

In `examples/simulator/`:

| Need | File |
|---|---|
| Engine, clutch, automatic | `Vehicle/Powertrain.cs`, `Vehicle/VehicleSpec.cs` |
| Wheels, brakes, hills, moving cabin | `Vehicle/VehicleRig.cs` |
| Touch, tilt, keyboard, gamepad | `Controls/DriverControls.cs` |
| Parking guide and demo | `World/ParkingPlan.cs` |
| Other cars, lights, pedestrians | `World/TrafficAgent.cs`, `TrafficJunction.cs`, `CrosswalkWalker.cs` |
| Voice-guided route | `Session/RouteGuide.cs` |
| Mirrors and cameras | `Presentation/DriveCamera.cs` |
| Engine sound from formulas | `Presentation/EngineSound.cs` |
| Report: one strength, three improvements, one next step | `Session/DrivingReport.cs` |
| Tests | `Tests/Editor/VehiclePhysicsTests.cs`, `CourseTests.cs`, `Tests/PlayMode/JourneyTests.cs` |
