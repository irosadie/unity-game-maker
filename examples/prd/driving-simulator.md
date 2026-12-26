# PRD: Learn-to-Drive Car Simulator

| | |
|---|---|
| Status | Draft 2, 26 December 2026. The rules on assets and brands in [section 11](#11-graphics-and-sound) were updated |
| Platform | Android and PC (Windows) |
| Engine | Unity 6.3 LTS (6000.3), URP |
| First release language | Indonesian |
| Product name | Not decided (working name: *license-simulator*) |

**How to read.** Priorities: **P0** required in release 1.0, **P1** follows after 1.0, **P2** later ideas. The mark **[Assumption]** means a temporary decision I made because nothing was decided. They are all collected in [section 15](#15-open-decisions).

---

## 1. Summary

A driving simulator for people learning to drive a car, with right-hand drive, left-hand traffic and typical Indonesian roads. Users choose a manual or automatic car, are first introduced to what every control does, then practise parking or free driving with a virtual instructor who corrects and explains mistakes.

Three things decide whether this product succeeds:

1. **The clutch feels right.** The engine shudders at the bite point, stalls when the clutch is released too fast, and the car rolls back on a slope when you are late.
2. **Comfortable with two thumbs.** Steering, pressing the clutch and shifting gears on a phone screen must work without finger acrobatics.
3. **The instructor explains why.** Not just "Wrong!", but "The engine stalled because the clutch was released too fast. Hold it for a moment when the car starts to shudder."

### Goals

- New users understand what the car's controls do and can drive a manual off without stalling.
- Users can do bay and parallel parking relying on the mirrors.
- Users get used to reading junctions, red lights and the motorbikes around them.

### Non-goals

- Not a racing game: no car tuning or cinematic damage.
- Not a replacement for a driving course or an official exam. This must be stated on the opening screen and the store page.
- No multiplayer, iOS, macOS or VR in 1.0.

### Target users [Assumption]

| User | Need |
|---|---|
| **Beginners, 17 and up, never driven** | Understanding pedals and gears without shame or fear |
| **Taking a course or about to take the car licence test (SIM A)** | Repeating clutch, hills and parking at home |
| **Licensed but out of practice, or automatic only** | Regaining confidence, learning manual |

---

## 2. Release scope

| Feature | P0 (release 1.0) | P1 | P2 |
|---|---|---|---|
| Cars | 1 hatchback, 5-speed manual and automatic versions | 7-seat MPV | SUV, pickup |
| Controls intro | Complete, manual and automatic versions | | |
| Instructor | Indonesian voice and text | Choice of voice characters | Regional languages, English |
| Parking | 8 exercises | Basement and ramp | Parking lot editor |
| Free roads | City, village, highway, dirt road | Toll road, mountains | A real city |
| Junctions | With lights, without lights, roundabout | Rail crossing | |
| Camera | Dashboard, outside, top | Bonnet, replay | Photo mode |
| Android controls | Tilt, on-screen wheel, layout editing | Bluetooth gamepad | |
| PC controls | Keyboard and mouse, gamepad | USB wheel and force feedback | |
| Weather | Clear day | Night, rain | Fog |
| Licence test simulation | | Yes, see [section 8](#8-licence-test-simulation-p1) | |

The licence test simulation was not in the original request. I propose it because the project is called *license-simulator* and most of its material already exists in the parking exercises.

---

## 3. User flow

```mermaid
flowchart TD
    A[Open the app] --> B[Choose manual or automatic]
    B --> C[Choose how to steer: tilt or on-screen wheel]
    C --> D[Controls intro, can be skipped]
    D --> E[Preparation: mirrors, belt, start the engine]
    E --> F[First exercise: move and stop on an empty field]
    F --> G[Main menu]
    G --> H[Parking exercises]
    G --> I[Free roads]
    G --> J[Repeat the intro]
    H --> K[Report and practice advice]
    I --> K
    K --> G
```

| ID | Requirement | Priority |
|---|---|---|
| FLOW-1 | From first opening the app to a moving car in at most 5 minutes with the full intro, and 60 seconds when it is skipped | P0 |
| FLOW-2 | No account or internet needed to practise once content is downloaded | P0 |
| FLOW-3 | All modes are open from the start. The instructor only suggests an order, it does not lock anything | P0 |
| FLOW-4 | Transmission, steering method and assist level can be changed from the pause menu | P0 |

---

## 4. Intro before driving

The user sits in the driver's seat. The instructor introduces the controls one by one: the part being discussed lights up, the user tries it, then a cutaway animation shows what happens in the engine or at the wheels.

| Order | Control | What the instructor explains | What the user does | Manual | Automatic |
|---|---|---|---|:-:|:-:|
| 1 | Steering wheel | Turns the front wheels. At low speed it needs to be turned further | Turn fully left and right | ✓ | ✓ |
| 2 | Gas | Adds engine power. Press gently | Bring the engine to 2,000 rpm in neutral | ✓ | ✓ |
| 3 | Brake | Slows and stops the car. Press gradually | Press halfway, then fully | ✓ | ✓ |
| 4 | Clutch | Cuts and connects engine power to the wheels. Pressed when shifting and before stopping | Release slowly until the **bite point** is found | ✓ | |
| 5 | Manual gear lever | Low gears are strong but slow, high gears are for speed. R to reverse | Select 1, 2, neutral, R | ✓ | |
| 5 | Automatic lever | P park, R reverse, N neutral, D drive. Press the brake before leaving P | P to D, then to R | | ✓ |
| 6 | Handbrake | Holds the car when parked or on a slope | Pull and release | ✓ | ✓ |
| 7 | Mirrors | Left, centre, right, and the area you cannot see | Adjust all three | ✓ | ✓ |
| 8 | Indicators, lights, horn, wipers | Tell other road users | Switch on the left and right indicators | ✓ | ✓ |
| 9 | Dashboard | Speedometer, rev counter, warning lights | Point at the rev counter needle | ✓ | ✓ |

| ID | Requirement | Priority |
|---|---|---|
| INTRO-1 | Every step lasts at most 25 seconds and ends because the user performed the action, not by pressing "Next" | P0 |
| INTRO-2 | The clutch cutaway shows two plates approaching, rubbing, then joining, following the user's pedal position live | P0 |
| INTRO-3 | Every step and the whole intro can be skipped. Individual steps can be replayed from the menu | P0 |
| INTRO-4 | The intro uses the control layout the user chose, so it also trains finger positions | P0 |
| INTRO-5 | Preparation before driving: adjust mirrors, fasten the belt, handbrake on, gear in neutral or P, start the engine. In later sessions it can be condensed into one tap | P0 |

---

## 5. Controls

This is the riskiest part. A manual car needs a steering wheel, three pedals and a gear lever, while phone users have only two thumbs. The layouts below are first designs that **must be tested with users in Phase 0** before content is made.

### 5.1 Principles

- **One thumb never has to hold two things that are done at the same time in the real world.**
- The gear lever belongs to the right thumb. In a real car this is the left hand's job, but while shifting the gas is released anyway, so the right thumb is free.
- Pedals are analog. Depth is set by the distance slid from the touch point, not by pressure. The starting point follows the finger, so users need not look at the pedals.
- Sizes and spacing of controls are computed in millimetres from the screen density, not as a percentage of the screen.

### 5.2 Tilt mode (Android)

The phone is tilted like a steering wheel. Clutch on the left, brake and gas on the right.

```
┌──────────────────────────────────────────────────────────────┐
│ [Ind. ←]  [Left mirror] [Centre mirror] [Right mirror] [→ Ind.]│
│                                                              │
│                       (road view)              ┌───────────┐ │
│                                                │ 1   3   5 │ │
│                                                │ ├───┼───┤ │ │
│ ┌─────────┐                                    │ 2   4   R │ │
│ │         │                                    └───────────┘ │
│ │ CLUTCH  │   [Handbrake]    [Camera]      ┌───────┐ ┌─────┐ │
│ │         │                                │ BRAKE │ │ GAS │ │
│ │         │   [Centre steering]            │       │ │     │ │
│ └─────────┘                                └───────┘ └─────┘ │
└──────────────────────────────────────────────────────────────┘
  left thumb                                        right thumb
```

| ID | Requirement | Priority |
|---|---|---|
| TILT-1 | The way the phone is held at the start becomes straight ahead. A "Centre steering" button resets it at any time | P0 |
| TILT-2 | A non-linear curve: fine around the centre, with full steering at a 50° tilt (adjustable 30–70°) so parking stays possible | P0 |
| TILT-3 | The faster the car, the smaller the steering change for the same tilt | P0 |
| TILT-4 | A default dead zone of 1.5° and filtering of hand tremor. The filter adds at most 30 ms of delay | P0 |
| TILT-5 | Use sensor fusion. Without a gyroscope, use the accelerometer and say that steering will be less smooth | P0 |
| TILT-6 | Automatic screen rotation is locked while driving. An option keeps the horizon level | P0 |

### 5.3 On-screen wheel mode (Android)

The wheel at the bottom left, the clutch right next to it, brake and gas on the right.

```
┌──────────────────────────────────────────────────────────────┐
│ [Ind. ←]  [Left mirror] [Centre mirror] [Right mirror] [→ Ind.]│
│                                                              │
│                       (road view)              ┌───────────┐ │
│                                                │ 1   3   5 │ │
│    ╭───────╮   ┌───┐                           │ ├───┼───┤ │ │
│  ╭─┘       └─╮ │ C │                           │ 2   4   R │ │
│  │   WHEEL   │ │ L │                           └───────────┘ │
│  │     ●     │ │ U │  [Handbrake]          ┌───────┐ ┌─────┐ │
│  ╰─┐       ┌─╯ │ T │  [Camera]             │ BRAKE │ │ GAS │ │
│    ╰───────╯   └───┘                       └───────┘ └─────┘ │
└──────────────────────────────────────────────────────────────┘
  left thumb: wheel ⇄ clutch                        right thumb
```

The problem is that the left thumb holds the wheel **and** the clutch. How it is solved:

| ID | Requirement | Priority |
|---|---|---|
| WHEEL-1 | **The wheel does not snap back when released at low speed.** Below 10 km/h it stays where it is. Above that it returns slowly following the force from the wheels, like a real car | P0 |
| WHEEL-2 | **The clutch can hold.** Slide it sideways to lock it at its current position, for example half clutch while parking, then the thumb returns to the wheel. Tap to unlock | P0 |
| WHEEL-3 | The wheel can be turned more than one revolution by letting go and grabbing again. At low speed, 1° of finger movement gives about 3° of wheel rotation | P0 |
| WHEEL-4 | A "four-finger grip" option: the clutch moves to the top left for the index finger, so wheel and clutch can be used together | P0 |
| WHEEL-5 | A mirrored option for left-handed users | P1 |

### 5.4 Shifting gears

| ID | Requirement | Priority |
|---|---|---|
| GEAR-1 | **Two ways on the same lever:** tap the number directly, or drag the lever knob through the H pattern. The lever grows when touched | P0 |
| GEAR-2 | The lever is pulled to the nearest gear (magnetic), with a short vibration and a sound when it engages | P0 |
| GEAR-3 | A gear engages when the clutch is pressed at least 80%. If not, there is a grinding sound, the gear does not engage and the instructor explains | P0 |
| GEAR-4 | R only engages below 3 km/h and must be held for 0.3 seconds so it is not picked by mistake from gear 4 or 5 | P0 |
| GEAR-5 | The current gear is always shown large on screen | P0 |
| GEAR-6 | Automatic: a vertical P-R-N-D-L lever. Leaving P requires the brake. P and R are refused while the car is moving | P0 |
| GEAR-7 | Alternative gear up and down buttons | P1 |

### 5.5 Assist levels

| Level | Clutch | Stalling | Suited to |
|---|---|---|---|
| **Relaxed** | Automatic, the user only selects gears | No | Getting to know the road and steering first |
| **Learner** (default) | Pressed by the user. The bite point is marked on the pedal and its range is wider | Yes, with tolerance | Most users |
| **Realistic** | Pressed by the user, without a marker | Yes, by the physics | Test preparation and USB wheel users |

Assists change only the user's input and the tolerance range. The car's physics model is the same at every level, so no wrong habits are formed.

### 5.6 PC

| Action | Keyboard | Gamepad | USB wheel (P1) |
|---|---|---|---|
| Steer | A / D, or mouse movement | Left stick | Wheel |
| Gas / brake | W / S | RT / LT | Pedals |
| Clutch | Left Shift | LB (analog when mapped to a stick) | Clutch pedal |
| Gears | 1–5, R, N or the H pattern with the mouse | Hold A, then aim with the right stick | H shifter or paddles |
| Handbrake | Space | B | Button |
| Indicators | Q / E | D-pad left / right | Button |
| Start the engine | I | Hold Y | Button |
| Look left / right / behind | Arrow keys | Right stick | Button |
| Camera | C | View button | Button |

- **PC-1 (P0):** Keyboard keys are not analog, so pedals move gradually: gas and brake are full within 0.6 seconds, and the clutch returns within 1.2 seconds. The speed can be adjusted.
- **PC-2 (P0):** All keys can be remapped.
- **PC-3 (P1):** Force feedback for popular wheels, for example Logitech G29 and G923. Unity's Input System does not provide it directly, so it needs the maker's SDK or a plugin.

### 5.7 Comfort

| ID | Requirement | Priority |
|---|---|---|
| COMFORT-1 | A layout editor: move, resize and set the opacity of every control. Save up to 3 layouts | P0 |
| COMFORT-2 | Pedal touch area at least 14 × 20 mm, buttons at least 9 × 9 mm, and not in the front camera or gesture navigation areas | P0 |
| COMFORT-3 | At least 4 simultaneous touches without any being dropped | P0 |
| COMFORT-4 | From touch to on-screen response at most 100 ms on the reference device | P0 |
| COMFORT-5 | Vibration for the bite point, a gear engaging and an engine about to stall. Can be turned off | P0 |

---

## 6. Camera and dashboard

| ID | Requirement | Priority |
|---|---|---|
| CAMERA-1 | **Dashboard (default):** from the driver's eyes in the right-hand seat, with a wheel, lever and instruments that move along | P0 |
| CAMERA-2 | **Outside:** from behind, can be rotated with a finger or the mouse | P0 |
| CAMERA-3 | **Top:** for parking exercises, shows the wheel path and distance to obstacles. Not available in the test simulation | P0 |
| CAMERA-4 | Three mirrors that really work in dashboard mode. Tap a mirror to enlarge it | P0 |
| CAMERA-5 | Slide in the middle of the screen to look around. Release to return to the front | P0 |
| CAMERA-6 | Field of view adjustable 50–90°. Head bobbing can be turned off to prevent nausea | P0 |
| PANEL-1 | Live instruments: speed, engine speed, fuel, temperature, indicators, belt, handbrake and engine light | P0 |
| PANEL-2 | Because instruments are hard to read on a small screen, speed, gear and engine speed also appear as numbers on screen. Can be turned off | P0 |

---

## 7. Practice material

### 7.1 Basics (P0)

On an empty field, as a bridge from the intro to the other exercises.

1. Move off and stop smoothly.
2. Bite point: creep using only the clutch (manual).
3. Shift 1-2-3 and back down (manual).
4. Turn, and reverse in a straight line.
5. Stop and move off again on a slope.

### 7.2 Parking exercises (P0)

| No | Exercise | Difficulty |
|---|---|---|
| 1 | Forward into a perpendicular bay | Easy |
| 2 | Reverse into a perpendicular bay | Easy |
| 3 | Angled parking | Easy |
| 4 | Parallel parking with plenty of room | Medium |
| 5 | Reversing between two cars | Medium |
| 6 | Parallel parking in a space of 1.5 × the car's length | Hard |
| 7 | A home garage in a narrow alley | Hard |
| 8 | Parking on a slope | Hard |

| ID | Requirement | Priority |
|---|---|---|
| PARKING-1 | Every exercise has three stages: **example** (the instructor demonstrates), **guided** (the path and steering points are shown), **on your own** (no help) | P0 |
| PARKING-2 | Scoring uses the final position relative to the lines, the car's angle, the number of forward-backward moves, touches, and use of mirrors | P0 |
| PARKING-3 | Passed when all four wheels are inside the bay, the angle is at most 5°, and no obstacle is touched | P0 |
| PARKING-4 | Restart from the starting point without a loading screen, at most 1 second | P0 |
| PARKING-5 | The report shows the car's track from above and the points where mistakes happened | P0 |

### 7.3 Free roads (P0)

One continuous map of about 2 × 2 km. Users can choose a starting point in any zone.

| Zone | Contents | What is trained |
|---|---|---|
| **City** | 2–4 lane roads, red lights, zebra crossings, minibuses stopping suddenly, motorbikes weaving | Keeping distance, changing lanes, jams and half clutch |
| **Village** | Narrow unmarked roads, food stalls, pedestrians, chickens, junctions without lights | Passing oncoming cars, giving way, low speed |
| **Highway** | Two-way intercity road, trucks, bends, climbs | High gears, safe overtaking, holding speed |
| **Dirt road** | Potholes, bumps, gravel, slippery parts | Traction, speed, picking a line |

**Junctions:** crossroads and T-junctions with lights, a junction without lights, and one roundabout.

| ID | Requirement | Priority |
|---|---|---|
| ROAD-1 | Two options: **free** without a destination, or a **route** with 10–15 minutes of voice guidance | P0 |
| ROAD-2 | Traffic density can be chosen: quiet, normal, busy | P0 |
| ROAD-3 | Lights cycle through red, green and amber, some with a countdown | P0 |
| ROAD-4 | Other vehicles obey lights, give way, brake when blocked, and do not appear or vanish in the user's view | P0 |
| ROAD-5 | At least 40% of city traffic is motorbikes, weaving on the left and right | P0 |
| ROAD-6 | Pedestrians cross at zebra crossings and occasionally elsewhere | P0 |
| ROAD-7 | A collision ends the exercise calmly: the screen dims, the instructor explains the cause, then it restarts from 10 seconds earlier. No blood or victims | P0 |

### 7.4 Traffic rules that are scored

| Rule | Basis | Scoring |
|---|---|---|
| Speed limits: residential 30, city 50, intercity 80 km/h | Government Regulation 79/2013, article 23 (4) | Corrected when over by more than 5 km/h for 3 seconds |
| Turning left at a junction with lights is **not allowed straight away**, unless a sign or light permits it | Law 22/2009, article 112 (3) | Serious violation |
| Signalling before turning or making a U-turn | Law 22/2009, article 112 (1) | Indicator at least 3 seconds before the turn (a design number, not from the law) |
| Priority at junctions without lights and at roundabouts | Law 22/2009, article 113 | Serious violation when it forces another vehicle to brake |
| Seat belt for the driver | Law 22/2009, article 106 (6) | Reminded before driving |
| Stopping behind the line on red | Signs and markings | Serious violation when running it |

This law has been amended before. A traffic expert must check the latest text before the instructor's lines are recorded.

---

## 8. Licence test simulation (P1)

The material reported in June 2026, referring to Police Regulation 5/2021 and a video by the traffic police:

- Stop and move off again on a slope without rolling back.
- Bay parking with one reverse move, and parallel parking with two, without touching the poles.
- Reversing straight for 50 metres.

An older source from 2022 (Police Chief Regulation 9/2012) also lists a 9-pole slalom, a 50 metre narrow lane and a 15° slope. Its pass rules differ too. Therefore:

- **TEST-1:** Material, track sizes and pass rules are stored as data that can be updated without releasing the app again.
- **TEST-2:** Official sizes are confirmed with a licensing office or the traffic police's app before this feature is released.
- **TEST-3:** No police logos are used, and it is clearly labelled as an unofficial simulation.

---

## 9. Virtual instructor

The instructor sits in the left-hand seat and speaks in patient everyday language. The system is based on rules and voice recordings, not generative AI, so its answers are consistent, quick and work without internet.

| ID | Requirement | Priority |
|---|---|---|
| COACH-1 | Every correction contains **what happened, why, and how to fix it** | P0 |
| COACH-2 | Three priority levels: danger (interrupts other speech), correction, and praise or tips | P0 |
| COACH-3 | A danger warning is heard at most 300 ms after the condition is detected | P0 |
| COACH-4 | The same message is not repeated within 20 seconds, and has at least 3 variations | P0 |
| COACH-5 | After the same mistake happens 3 times, the instructor offers a dedicated exercise | P0 |
| COACH-6 | Everything spoken has on-screen text | P0 |
| COACH-7 | How talkative it is can be chosen: full, when needed, danger only | P0 |
| COACH-8 | The final report holds 1 thing done well, at most 3 things to improve, and 1 suggestion for the next exercise | P0 |

Sample rules:

| Detected | What the instructor says |
|---|---|
| Engine stalled, clutch released in under 0.5 seconds | "The engine stalled because the clutch was released too fast. Press it again, then release slowly until you feel the car shudder." |
| Engine stalled, gear 3 from standstill | "We're still in third gear. Use first gear to move off." |
| Engine stalled while braking | "Before the car stops, press the clutch so the engine doesn't stall with it." |
| Rolled back more than 30 cm on a slope | "The car is rolling back. Pull the handbrake first, find the bite point, then release the handbrake." |
| Engine above 3,500 rpm for 3 seconds | "The engine is roaring. Shift up to the next gear." |
| Handbrake still on while driving | "Feels heavy? The handbrake is still on." |
| Turned without signalling | "You didn't signal just now. Switch it on before turning so the motorbikes behind you know." |

---

## 10. Vehicle physics

### 10.1 What is simulated

| Part | Model | Priority |
|---|---|---|
| Engine | Torque curve, inertia, internal friction, idle control, rev limit, stalling, engine braking | P0 |
| Clutch | Plate friction. Torque passed on depends on pedal position, with slip and a bite point | P0 |
| Manual gearbox | 5 forward and 1 reverse, a ratio per gear, refusal when the clutch is not pressed enough | P0 |
| Automatic | Torque converter, automatic shifting, and creeping when the brake is released | P0 |
| Differential | Open, front-wheel drive | P0 |
| Tires | Longitudinal and lateral slip curves, depending on load and surface | P0 |
| Suspension | Springs, dampers and anti-roll bars. The body dives under braking and rolls in bends | P0 |
| Brakes | Front-rear split, ABS, handbrake on the rear wheels | P0 |
| Steering | Ackermann geometry, self-centring, power steering | P0 |
| Resistance | Air, rolling and road slope | P0 |
| Surfaces | Different friction and roughness for asphalt, concrete, gravel, dirt and mud | P0 |
| Wet conditions | Lower asphalt friction, puddles | P1 |

### 10.2 Starting values of the reference car

Reasonable values for a 1,200 cc hatchback and **not data of any particular brand**. They will be tuned through the tests below.

| Parameter | Starting value |
|---|---|
| Mass with driver | 1,000 kg, 60% on the front |
| Wheelbase | 2.45 m |
| Peak torque | 113 Nm at 4,200 rpm |
| Peak power | 65 kW at 6,000 rpm |
| Idle / stall speed | 800 rpm / below about 450 rpm |
| Gear ratios 1–5, R | 3.50 / 1.90 / 1.30 / 0.97 / 0.78, R 3.40 |
| Final ratio | 4.10 |
| Wheel radius | 0.29 m |
| Steering lock to lock | 3 turns (±540°) |
| Turning radius | 4.7 m |
| Friction coefficients | Dry asphalt 0.90; wet asphalt 0.60; packed dirt 0.60; gravel 0.55; mud 0.30 |

### 10.3 Physics pass test

All run automatically at the **Realistic** level whenever the car changes.

| ID | Scenario | Expected result |
|---|---|---|
| PHYS-1 | Gear 1, no gas, clutch fully released in under 0.3 seconds | The engine stalls |
| PHYS-2 | Gear 1, no gas, clutch released over 3 seconds on a flat road | The car moves, steady at 5–7 km/h |
| PHYS-3 | Gear 3 from standstill, no gas, clutch released over 1 second | The engine stalls |
| PHYS-4 | Braking to a stop in gear 2 without the clutch | The engine stalls |
| PHYS-5 | Neutral on a 15° slope without brakes | The car rolls back |
| PHYS-6 | Bite point and 2,000 rpm on a 15° slope, handbrake released | The car climbs without rolling back |
| PHYS-7 | Automatic in D, brake released on a flat road | Creeps, steady at 5–8 km/h |
| PHYS-8 | Full braking from 50 km/h on dry asphalt | Stops within 10–14 m |
| PHYS-9 | Full braking from 50 km/h on dirt | At least 30% longer than PHYS-8 |
| PHYS-10 | 0–100 km/h, manual | 11–15 seconds |
| PHYS-11 | Gear 5 at 100 km/h | 2,800–3,100 rpm |
| PHYS-12 | Parked on a 15° slope with the handbrake for 60 seconds | Shifts less than 1 cm |
| PHYS-13 | All scenarios above at 30, 60 and 120 fps | Results differ by at most 3% |

Besides the number tests, at least 3 instructors or experienced drivers judge the feel of the clutch, brakes and steering. Target average 4 out of 5.

### 10.4 Choice of physics technology

Unity's built-in `WheelCollider` covers only wheels and suspension. The engine, clutch, gearbox and torque converter must be written or bought.

| | Vehicle Physics Pro | NWH Vehicle Physics 2 | Write our own |
|---|---|---|---|
| The engine can stall | Yes | Yes | Built |
| Analog plate clutch | Yes, a dedicated model | Yes, based on torque capacity | Built |
| Automatic torque converter | Yes | Not in v14 | Built |
| Source code | Confirmed only in Enterprise | Complete | Our own |
| Cost when checked | €590 + €190 per year | $60, on sale for $30 | Team time |

**Recommendation: test Vehicle Physics Pro first.** Of the two packages it is the only one with a torque converter, the part that makes an automatic creep naturally. NWH is the fallback when source code is needed or it performs better on Android. The free edition of Vehicle Physics Pro is only for desktop and one vehicle, so testing on Android needs a paid license.

Whatever the choice, other code may only reach the car through our own interface (`IVehicle`), so the package can be swapped without taking apart the instructor, UI and exercises.

---

## 11. Graphics and sound

- **Visual style:** realistic, with priority on the cabin, road, signs, markings and vehicles. Distant buildings may be simple.
- **Indonesian character:** right-hand drive, left-hand traffic, standard signs and markings, food stalls, village gates, power poles, minibuses, carts and motorbikes.
- **Third-party assets:** ready-made models, textures and skies may be used, including models based on real cars, as long as the license allows commercial use inside an app. Every asset is recorded in a license list with its author, source and license type. Assets without a clear license are not used.
- **Brands:** real names and logos may appear only when a license or the trademark owner's permission covers it. A 3D model's license usually does not cover trademark and design rights, so logos are removed by default. Shop names and billboards stay fictional.
- **Sound (P0):** a layered engine following speed and load, gear grinding, tires per surface, wind, indicators, horn, and the ambience of each zone. Engine sound matters a great deal because it is the main cue for finding the bite point.
- **Car vibration (P0):** the wheel and cabin shudder slightly at the bite point and before the engine stalls.

---

## 12. Technical requirements

### 12.1 Target devices and performance

| | Android minimum | Android reference | PC minimum | PC reference |
|---|---|---|---|---|
| System | Android 10 (API 29) | Android 13 and up | Windows 10 64-bit | Windows 11 |
| Memory | 4 GB | 8 GB | 8 GB | 16 GB |
| Graphics class | Adreno 610 or comparable | Mid-range Adreno 7xx | GTX 1050 or comparable | RTX 3060 or comparable |
| Target fps | A steady 30 | 60 | 60 at 1080p | 60 and up at 1440p |
| Active traffic vehicles | 12 | 20 | 30 | 40 |
| Mirrors | In turn, low resolution | In turn | Full | Full |

| ID | Requirement | Priority |
|---|---|---|
| TECH-1 | 95% of frames meet the target fps for 20 minutes in the city zone, also after the phone has warmed up | P0 |
| TECH-2 | App memory at most 1.5 GB on minimum Android | P0 |
| TECH-3 | Initial Android download at most 200 MB, at most 1.5 GB installed. Other zones are downloaded through Play Asset Delivery | P0 |
| TECH-4 | Entering an exercise takes at most 15 seconds on minimum Android and 6 seconds on the reference PC | P0 |
| TECH-5 | Crash-free sessions at least 99.5% and ANR below 0.47% | P0 |
| TECH-6 | Quality adapts to the device automatically and drops in steps as temperature rises | P0 |
| TECH-7 | An incoming call or switching apps pauses the exercise at once without losing progress | P0 |

### 12.2 Google Play requirements

- Target SDK **API 36 (Android 16)**, in force for new apps since 31 August 2026.
- IL2CPP ARM64 build. All native plugins must support **16 KB memory pages**. There are community reports of rejections with 6000.3.0f1, so use the latest 6000.3 patch and check the AAB from the first build.
- The download limit of the base module differs between the sources I checked (200 MB and 500 MB). The 200 MB target in TECH-3 is safe for both.
- The data safety form, content rating and privacy policy are prepared before closed testing.

### 12.3 Architecture

One Unity project for both platforms. Platform differences are limited to input, graphics quality and store services.

| Module | Responsibility | Note |
|---|---|---|
| `Vehicle` | Car physics behind `IVehicle` | Knows nothing about UI or exercises |
| `Input` | Turns touch, sensors, keyboard and gamepad into one `DriverInput` | Unity Input System |
| `Assist` | Relaxed, Learner and Realistic levels | Sits between `Input` and `Vehicle` |
| `World` | Map, surfaces, traffic lights, zone loading | Addressables |
| `Traffic` | Vehicles, motorbikes and pedestrians | Light physics, not a full simulation |
| `Lessons` | Exercise stages, pass conditions, scoring | Data in ScriptableObjects |
| `Instructor` | Detection rules, speech queue, report | Reads events, does not change the car |
| `Telemetry` | A recording of position and input for the last 60 seconds | Used by the report and the 10-second restart |
| `Platform` | Storage, analytics, crash reports, store | One interface, an implementation per platform |

- **Physics step:** fixed and separate from fps. Starting target 100 Hz on PC, and 50 Hz with substeps for engine and clutch on Android.
- **Coordinate origin:** a 2 × 2 km map is still safe without shifting the origin.
- **Storage:** local, versioned and safe against failed writes. Cloud sync comes in P1.

### 12.4 Data and privacy

- No account, location, contacts, microphone or camera in 1.0.
- Analytics are anonymous, ask for consent and can be turned off.
- Phone motion data is processed on the device and never sent.
- Compliance with Law 27/2022 on Personal Data Protection is reviewed before release.

### 12.5 Accessibility

- Three text sizes and a contrast of at least 4.5:1.
- Information is not told apart by colour alone, parking path markers included.
- A mode entirely without phone motion, and separate volumes for instructor, engine and ambience.

### 12.6 Testing

- Automatic tests: physics (section 10.3), instructor rules and exercise scoring on every code change.
- Weekly automatic performance tests on at least 5 Android phones of different classes and chipsets.
- Automatic Android and Windows builds from CI, with internal, closed test and production tracks. Production rolls out in steps of 5%, 20%, 50%, 100%.

---

## 13. Measures of success

These targets are starting hypotheses, adjusted after the closed test.

| Measure | Target |
|---|---|
| Finishing the intro | 75% of new users |
| Driving a manual off without stalling within 5 tries | 70% of users after the bite point exercise |
| Drop in stalls per 10 minutes, session 1 to session 5 | 50% |
| Passing bay parking on their own | 50% of users who try |
| Returning on day 7 | 15% |
| Control comfort in a survey | 4 out of 5 |
| Store rating | 4.3 |

---

## 14. Stages and risks

### 14.1 Stages

Dates are left out because they depend on the number of people and the asset budget. A new phase starts after the previous one's condition is met.

| Phase | Result | Condition to continue |
|---|---|---|
| **0. Feel prototype** | Empty field, 1 manual and automatic car, tilt and on-screen wheel modes | PHYS-1 to PHYS-7 pass. Of 8 beginners, at least 6 can move off and shift to gear 2 within 10 minutes in each mode. Physics package chosen |
| **1. Vertical slice** | Complete intro, 1 parking exercise, 1 junction with lights, instructor, final visual quality | 30 fps on minimum Android. The other physics tests pass |
| **2. Alpha** | 8 parking exercises, 4 zones, traffic | All P0 playable from start to finish |
| **3. Closed beta** | Tuning, performance, testing on many devices | TECH-1 to TECH-7 met, no critical bugs |
| **4. Release 1.0** | Google Play and PC | Gradual rollout without a rise in crashes |
| **5. P1** | Licence test, USB wheel, night and rain, MPV | |

### 14.2 Risks

| Risk | Impact | Handling |
|---|---|---|
| Manual controls still feel complicated on a phone | Users quit in the first minute | Test in Phase 0 before making content. Provide the Relaxed level |
| Mirrors and traffic are too heavy for cheap phones | Stuttering | Limits per device class, mirrors in turn, measure from Phase 1 |
| The city map takes the most time and money | Release slips | Use modular assets. If needed, shrink the map, not the clutch quality |
| The physics package does not fit or is no longer maintained | A rewrite | Contain it behind `IVehicle` |
| Wrong habits carried into a real car | Safety and reputation | Review by experienced instructors, and a warning that this does not replace a course |
| Traffic or test rules change | Wrong material | Store as data and review every 6 months |
| A rights holder objects to the body design of a real car | The asset must be replaced or the release is delayed | Remove logos, get legal advice before a commercial release, and keep the car as an easily swapped asset |
| Users feel nauseous | They stop using it | Level horizon, field of view, bobbing can be turned off |

---

## 15. Open decisions

| No | Question | Temporary assumption | Needed before |
|---|---|---|---|
| 1 | How many people are on the team and what is the asset budget? | Unknown, so no schedule was made | Phase 0 |
| 2 | How will it make money: free with ads, one-time purchase, or sold to driving schools? | No ads while driving, model not chosen | Phase 1 |
| 3 | Is the PC version distributed through Steam, our own site, or both? | Steam | Phase 2 |
| 4 | Is the main audience general beginners or licence test candidates? | General beginners | Phase 1 |
| 5 | Does the licence test simulation need to be in 1.0? | P1 | Phase 1 |
| 6 | Is the instructor's voice recorded by an actor or a licensed synthetic voice? | Synthetic for the prototype, an actor for release | Phase 1 |
| 7 | Which driving instructor reviews the material? | None yet | Phase 1 |

---

## Final decisions

- The car must not show fragments, jagged edges or see-through parts from any angle, inside or outside. After the car model changes, run `PhotoBooth.Sweep` (results in `Logs/Sweep`; magenta inside the cabin that is not through a window means a hole), then look at it on the emulator too.

## 16. Sources

Checked 25 December 2026.

- Practical car licence test: [detikOto, 29 June 2026](https://oto.detik.com/mobil/d-8551619/rahasia-lulus-ujian-praktik-sim-a) and [detikOto, 29 October 2022](https://oto.detik.com/mobil/d-6375684/simak-materi-ujian-praktik-sim-a-latihan-dulu-biar-enggak-ngulang). Both are news, not regulation texts.
- Speed limits: [Government Regulation 79/2013, Ministry of Finance legal database](https://jdih.kemenkeu.go.id/fullText/2013/79TAHUN2013PP.htm)
- Junctions and seat belts: [Law 22/2009, Wikisource](https://id.wikisource.org/wiki/Undang-Undang_Republik_Indonesia_Nomor_22_Tahun_2009). Not an official copy.
- Android in Unity 6.3: [Unity documentation](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/introducing/requirements-and-compatibility) and [the 16 KB report on the forum](https://discussions.unity.com/t/unity-6000-3-0f1-google-play-rejects-aab-due-to-16-kb-memory-page-size-agp-8-5-already-in-use/1707589)
- Google Play: [target API](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en) and [size limits](https://support.google.com/googleplay/android-developer/answer/9859372?hl=en)
- Physics packages: [Vehicle Physics Pro, licensing](https://vehiclephysics.com/about/licensing/), [clutch](https://vehiclephysics.com/blocks/clutch/), [NWH Vehicle Physics 2](https://assetstore.unity.com/packages/tools/physics/nwh-vehicle-physics-2-166252), and [its manual](https://nwhcoding.com/VehiclePhysics/manual/VehicleController.html)
- The reference car's numbers, friction coefficients, control sizes and performance targets are starting design values, not quotations from a source.
